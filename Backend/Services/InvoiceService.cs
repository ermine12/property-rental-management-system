using System.Data;
using Dwelio.API.Constants;
using Dwelio.API.Data;
using Dwelio.API.DTOs.Invoices;
using Dwelio.API.DTOs.Payments;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class InvoiceService(AppDbContext db, ICurrentUserService user) : IInvoiceService
{
    private const string Unpaid = "Unpaid";
    private const string PartiallyPaid = "Partially Paid";
    private const string Paid = "Paid";
    private const string Overdue = "Overdue";

    private IQueryable<Invoice> Visible => user.Role == Roles.Owner
        ? db.Invoices.Where(invoice => invoice.Lease.RentalUnit.Property.OwnerId == user.UserId)
        : db.Invoices.Where(invoice => invoice.Lease.TenantId == user.UserId);

    public Task<GenerateInvoicesResultDto> GenerateAsync(GenerateInvoicesRequestDto request, CancellationToken ct)
    {
        var first = new DateOnly(request.Year, request.Month, 1);
        var last = new DateOnly(request.Year, request.Month, DateTime.DaysInMonth(request.Year, request.Month));

        return InTransactionAsync(async token =>
        {
            var leases = await db.Leases.AsNoTracking()
                .Where(lease => lease.RentalUnit.Property.OwnerId == user.UserId &&
                    lease.Status == "Active" && lease.StartDate <= last && lease.EndDate >= first)
                .OrderBy(lease => lease.LeaseId)
                .Select(lease => new
                {
                    lease.LeaseId,
                    lease.MonthlyRent,
                    lease.RentDueDay,
                    AlreadyInvoiced = lease.Invoices.Any(invoice =>
                        invoice.BillingYear == request.Year && invoice.BillingMonth == request.Month)
                }).ToListAsync(token);

            var now = DateTime.UtcNow;
            var invoices = leases.Where(lease => !lease.AlreadyInvoiced).Select(lease => new Invoice
            {
                LeaseId = lease.LeaseId,
                BillingYear = request.Year,
                BillingMonth = request.Month,
                AmountDue = lease.MonthlyRent,
                DueDate = new DateOnly(request.Year, request.Month, lease.RentDueDay),
                CreatedAt = now
            }).ToArray();

            db.Invoices.AddRange(invoices);
            try
            {
                await db.SaveChangesAsync(token);
            }
            finally
            {
                foreach (var invoice in invoices) db.Entry(invoice).State = EntityState.Detached;
            }

            return new GenerateInvoicesResultDto(invoices.Length, leases.Count - invoices.Length);
        }, ct);
    }

    public async Task<InvoicePageDto> ListAsync(InvoiceQuery filter, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = Visible;
        if (filter.LeaseId.HasValue) query = query.Where(invoice => invoice.LeaseId == filter.LeaseId);
        if (filter.Year.HasValue) query = query.Where(invoice => invoice.BillingYear == filter.Year);
        if (filter.Month.HasValue) query = query.Where(invoice => invoice.BillingMonth == filter.Month);


        var page = await Project(query.OrderByDescending(invoice => invoice.BillingYear)
                .ThenByDescending(invoice => invoice.BillingMonth).ThenByDescending(invoice => invoice.InvoiceId), today, filter.Status)
            .ToPagedResultAsync(filter.Page, filter.PageSize, ct);

        decimal? totalOutstanding = null;
        if (user.Role == Roles.Tenant)
        {
            var charges = Visible.Select(invoice => invoice.AmountDue);
            var credits = db.Payments.Where(payment => payment.Invoice.Lease.TenantId == user.UserId)
                .Select(payment => -payment.Amount);
            totalOutstanding = await charges.Concat(credits).SumAsync(ct);
        }

        return new InvoicePageDto
        {
            Items = page.Items, Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
            TotalOutstanding = totalOutstanding
        };
    }

    public async Task<InvoiceDto> GetAsync(int id, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var invoice = await Project(Visible.Where(invoice => invoice.InvoiceId == id), today).SingleOrDefaultAsync(ct);
        if (invoice is null) throw await InaccessibleInvoiceAsync(id, ct);

        var payments = await ProjectPayments(id).ToListAsync(ct);
        var amountPaid = payments.Sum(payment => payment.Amount);
        var balance = invoice.AmountDue - amountPaid;
        var status = PaymentStatus(invoice.AmountDue, amountPaid);
        return invoice with
        {
            Payments = payments, AmountPaid = amountPaid, Balance = balance,
            Status = status != Paid && invoice.DueDate < today ? Overdue : status
        };
    }

    public async Task<PagedResult<PaymentDto>> ListPaymentsAsync(int id, int page, int pageSize, CancellationToken ct)
    {
        if (!await Visible.AnyAsync(invoice => invoice.InvoiceId == id, ct))
            throw await InaccessibleInvoiceAsync(id, ct);
        return await ProjectPayments(id).ToPagedResultAsync(page, pageSize, ct);
    }

    public async Task<PaymentDto> RecordPaymentAsync(int id, RecordPaymentRequestDto request, CancellationToken ct)
    {
        PaymentDto? recorded = null;
        try
        {
            return await InTransactionAsync(async token =>
            {
                // A retry after an uncertain commit must recognize a payment it already saved.
                if (recorded is not null && await db.Payments.AnyAsync(p => p.PaymentId == recorded.PaymentId, token))
                    return recorded;

                var invoice = await Visible.AsNoTracking().SingleOrDefaultAsync(invoice => invoice.InvoiceId == id, token);
                if (invoice is null) throw await InaccessibleInvoiceAsync(id, token);

                var amountPaid = await db.Payments.Where(payment => payment.InvoiceId == id)
                    .SumAsync(payment => payment.Amount, token);
                var balance = invoice.AmountDue - amountPaid;
                if (request.Amount > balance)
                {
                    throw new ConflictException(FormattableString.Invariant(
                        $"Payment exceeds the remaining balance of {balance:F2} ETB."));
                }

                var payment = new Payment
                {
                    InvoiceId = id,
                    RecordedByUserId = user.UserId,
                    PaymentDate = request.PaymentDate,
                    Amount = request.Amount,
                    PaymentMethod = request.PaymentMethod,
                    ReferenceNumber = request.ReferenceNumber?.Trim(),
                    RecordedAt = DateTime.UtcNow
                };
                db.Invoices.Attach(invoice);
                invoice.Status = PaymentStatus(invoice.AmountDue, amountPaid + request.Amount);
                // Check and advance RowVersion even when another partial payment leaves the status unchanged.
                db.Entry(invoice).Property(i => i.Status).IsModified = true;
                db.Payments.Add(payment);

                try
                {
                    await db.SaveChangesAsync(token);
                    recorded = new PaymentDto(payment.PaymentId, id, payment.PaymentDate, payment.Amount,
                        payment.PaymentMethod, payment.ReferenceNumber, payment.RecordedAt);
                    return recorded;
                }
                finally
                {
                    db.Entry(payment).State = EntityState.Detached;
                    db.Entry(invoice).State = EntityState.Detached;
                }
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The invoice changed. Refresh its balance before recording the payment.");
        }
    }

    private async Task<Exception> InaccessibleInvoiceAsync(int id, CancellationToken ct) =>
        await db.Invoices.AnyAsync(invoice => invoice.InvoiceId == id, ct)
            ? new ForbiddenException()
            : new NotFoundException("Invoice", id);

    private static IQueryable<InvoiceDto> Project(IQueryable<Invoice> query, DateOnly today, string? status = null)
    {
        var summaries = query.AsNoTracking().Select(invoice => new
        {
            Invoice = invoice,
            AmountPaid = invoice.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m
        }).Select(row => new
        {
            row.Invoice,
            row.AmountPaid,
            Status = row.AmountPaid >= row.Invoice.AmountDue ? Paid
                : row.Invoice.DueDate < today ? Overdue
                : row.AmountPaid > 0m ? PartiallyPaid : Unpaid
        });
        if (!string.IsNullOrWhiteSpace(status)) summaries = summaries.Where(row => row.Status == status);

        return summaries.Select(row => new InvoiceDto(row.Invoice.InvoiceId, row.Invoice.LeaseId,
            row.Invoice.Lease.UnitId, row.Invoice.Lease.RentalUnit.UnitNumber,
            row.Invoice.Lease.RentalUnit.PropertyId, row.Invoice.Lease.RentalUnit.Property.PropertyName,
            row.Invoice.Lease.TenantId, row.Invoice.Lease.Tenant.FullName, row.Invoice.BillingYear,
            row.Invoice.BillingMonth, row.Invoice.AmountDue, row.Invoice.DueDate, row.AmountPaid,
            row.Invoice.AmountDue - row.AmountPaid, row.Status,
            DateTime.SpecifyKind(row.Invoice.CreatedAt, DateTimeKind.Utc)));
    }

    private IQueryable<PaymentDto> ProjectPayments(int id) =>
        db.Payments.AsNoTracking().Where(payment => payment.InvoiceId == id)
            .OrderByDescending(payment => payment.PaymentDate).ThenByDescending(payment => payment.PaymentId)
            .Select(payment => new PaymentDto(payment.PaymentId, payment.InvoiceId, payment.PaymentDate,
                payment.Amount, payment.PaymentMethod, payment.ReferenceNumber,
                DateTime.SpecifyKind(payment.RecordedAt, DateTimeKind.Utc)));

    private static string PaymentStatus(decimal amountDue, decimal amountPaid) =>
        amountPaid >= amountDue ? Paid : amountPaid > 0m ? PartiallyPaid : Unpaid;

    private Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> change, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync<T>(async token =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            var result = await change(token);
            await transaction.CommitAsync(token);
            return result;
        }, ct);
}
