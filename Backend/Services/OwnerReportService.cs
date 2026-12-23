using Dwelio.API.Data;
using Dwelio.API.DTOs.Reports;
using Dwelio.API.Entities;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class OwnerReportService(AppDbContext db, ICurrentUserService user) : IOwnerReportService
{
    private IQueryable<Property> OwnedProperties =>
        db.Properties.AsNoTracking().Where(property => property.OwnerId == user.UserId);

    public Task<PagedResult<PropertyOccupancyDto>> OccupancyAsync(int page, int pageSize, CancellationToken ct) =>
        OwnedProperties.OrderBy(property => property.PropertyId)
            .Select(property => new PropertyOccupancyDto(property.PropertyId, property.PropertyName,
                property.RentalUnits.Count, property.RentalUnits.Count(unit => unit.Status == "Occupied"),
                property.RentalUnits.Count(unit => unit.Status == "Vacant")))
            .ToPagedResultAsync(page, pageSize, ct);

    public async Task<RentCollectionReportDto> RentCollectionAsync(RentCollectionQuery period, CancellationToken ct)
    {
        var rows = await OwnedProperties.OrderBy(property => property.PropertyId)
            .Select(property => new
            {
                property.PropertyId,
                property.PropertyName,
                Invoices = property.RentalUnits.SelectMany(unit => unit.Leases).SelectMany(lease => lease.Invoices)
                    .Where(invoice => invoice.BillingYear == period.Year && invoice.BillingMonth == period.Month)
            })
            .Select(property => new PropertyRentCollectionDto(property.PropertyId, property.PropertyName,
                property.Invoices.Sum(invoice => (decimal?)invoice.AmountDue) ?? 0m,
                property.Invoices.SelectMany(invoice => invoice.Payments).Sum(payment => (decimal?)payment.Amount) ?? 0m))
            .ToListAsync(ct);

        var totals = new RentCollectionAmountsDto(rows.Sum(row => row.Invoiced), rows.Sum(row => row.Collected));
        return new RentCollectionReportDto(period.Year, period.Month, rows, totals);
    }

    public Task<PagedResult<OutstandingBalanceDto>> OutstandingBalancesAsync(int page, int pageSize, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return db.Invoices.AsNoTracking()
            .Where(invoice => invoice.Lease.RentalUnit.Property.OwnerId == user.UserId && invoice.DueDate < today)
            .Select(invoice => new
            {
                Invoice = invoice,
                AmountPaid = invoice.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m
            })
            .Where(row => row.AmountPaid < row.Invoice.AmountDue)
            .OrderBy(row => row.Invoice.DueDate).ThenBy(row => row.Invoice.InvoiceId)
            .Select(row => new OutstandingBalanceDto(row.Invoice.InvoiceId, row.Invoice.LeaseId,
                row.Invoice.Lease.RentalUnit.PropertyId, row.Invoice.Lease.RentalUnit.Property.PropertyName,
                row.Invoice.Lease.UnitId, row.Invoice.Lease.RentalUnit.UnitNumber,
                row.Invoice.Lease.TenantId, row.Invoice.Lease.Tenant.FullName,
                row.Invoice.BillingYear, row.Invoice.BillingMonth, row.Invoice.DueDate, row.Invoice.AmountDue,
                row.AmountPaid, EF.Functions.DateDiffDay(row.Invoice.DueDate, today)))
            .ToPagedResultAsync(page, pageSize, ct);
    }
}
