using System.Data;
using Dwelio.API.Constants;
using Dwelio.API.Data;
using Dwelio.API.DTOs.Leases;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class LeaseService(AppDbContext db, ICurrentUserService user) : ILeaseService
{
    private IQueryable<Lease> Visible => user.Role == Roles.Owner
        ? db.Leases.Where(lease => lease.RentalUnit.Property.OwnerId == user.UserId)
        : db.Leases.Where(lease => lease.TenantId == user.UserId);

    private static IQueryable<LeaseDto> Project(IQueryable<Lease> query) =>
        query.AsNoTracking().Select(lease => new LeaseDto(
            lease.LeaseId, lease.ApplicationId, lease.UnitId, lease.RentalUnit.UnitNumber,
            lease.RentalUnit.PropertyId, lease.RentalUnit.Property.PropertyName, lease.TenantId,
            lease.Tenant.FullName, lease.RentalUnit.Property.Owner.FullName, lease.RentalUnit.Property.Owner.PhoneNumber,
            lease.StartDate, lease.EndDate, lease.MonthlyRent, lease.SecurityDeposit, lease.RentDueDay,
            lease.Status, lease.ActualEndDate, DateTime.SpecifyKind(lease.CreatedAt, DateTimeKind.Utc)));

    public Task<PagedResult<LeaseDto>> ListAsync(string? status, int page, int pageSize, CancellationToken ct)
    {
        var query = Visible;
        if (status is not null) query = query.Where(lease => lease.Status == status);
        return Project(query.OrderByDescending(lease => lease.LeaseId)).ToPagedResultAsync(page, pageSize, ct);
    }

    public async Task<LeaseDto> GetAsync(int id, CancellationToken ct)
    {
        var lease = await Project(Visible.Where(lease => lease.LeaseId == id)).SingleOrDefaultAsync(ct);
        if (lease is not null) return lease;
        if (await db.Leases.AnyAsync(lease => lease.LeaseId == id, ct)) throw new ForbiddenException();
        throw new NotFoundException("Lease", id);
    }

    public async Task<LeaseDto> CreateAsync(CreateLeaseRequestDto request, CancellationToken ct)
    {
        var id = await InTransactionAsync(async () =>
        {
            var application = await db.RentalApplications.Where(a => a.ApplicationId == request.ApplicationId)
                .Select(a => new { a.UnitId, a.TenantId, a.Status, a.RentalUnit.Property.OwnerId })
                .SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Application", request.ApplicationId);
            if (application.OwnerId != user.UserId) throw new ForbiddenException();
            if (application.Status != "Approved") throw new ConflictException("Only an approved application can become a lease.");

            var now = DateTime.UtcNow;
            var occupied = await db.RentalUnits
                .Where(unit => unit.UnitId == application.UnitId && unit.Status == "Vacant" && unit.Property.IsActive)
                .ExecuteUpdateAsync(setters => setters.SetProperty(unit => unit.Status, "Occupied")
                    .SetProperty(unit => unit.UpdatedAt, now), ct);
            if (occupied == 0) throw new ConflictException("The unit is unavailable.");

            var lease = new Lease
            {
                ApplicationId = request.ApplicationId,
                UnitId = application.UnitId,
                TenantId = application.TenantId,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                MonthlyRent = request.MonthlyRent,
                SecurityDeposit = request.SecurityDeposit,
                RentDueDay = request.RentDueDay,
                CreatedAt = now
            };

            db.Leases.Add(lease);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("This application already has a lease or the unit already has an active lease.");
            }
            finally
            {
                // If SQL Server retries the transaction, rebuild the insert from current data.
                db.Entry(lease).State = EntityState.Detached;
            }

            await db.RentalApplications.Where(a => a.ApplicationId == request.ApplicationId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Status, "Leased"), ct);
            await db.RentalApplications.Where(a => a.UnitId == application.UnitId && a.Status == "Pending")
                .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Status, "Rejected")
                    .SetProperty(a => a.RejectionReason, "The unit has been leased to another applicant.")
                    .SetProperty(a => a.ReviewedAt, now), ct);
            return lease.LeaseId;
        }, ct);

        return await GetAsync(id, ct);
    }

    public async Task<LeaseDto> EndAsync(int id, EndLeaseRequestDto request, CancellationToken ct)
    {
        await InTransactionAsync(async () =>
        {
            var lease = await db.Leases.Where(l => l.LeaseId == id)
                .Select(l => new { l.UnitId, l.StartDate, l.Status, l.RentalUnit.Property.OwnerId })
                .SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Lease", id);
            if (lease.OwnerId != user.UserId) throw new ForbiddenException();
            if (lease.Status != "Active") throw new ConflictException("Only an active lease can be ended.");
            if (request.ActualEndDate < lease.StartDate)
                throw new ConflictException("The actual end date must be on or after the lease start date.");

            await db.Leases.Where(l => l.LeaseId == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(l => l.Status, "Ended")
                    .SetProperty(l => l.ActualEndDate, request.ActualEndDate), ct);
            var now = DateTime.UtcNow;
            var vacated = await db.RentalUnits.Where(unit => unit.UnitId == lease.UnitId && unit.Status == "Occupied")
                .ExecuteUpdateAsync(setters => setters.SetProperty(unit => unit.Status, "Vacant")
                    .SetProperty(unit => unit.UpdatedAt, now), ct);
            if (vacated == 0) throw new ConflictException("The lease's unit is no longer marked occupied.");

            return id;
        }, ct);

        return await GetAsync(id, ct);
    }

    private Task<int> InTransactionAsync(Func<Task<int>> change, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync<int>(async token =>
        {
            // Keep availability and status checks valid until the full workflow is committed.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            var id = await change();
            await transaction.CommitAsync(token);
            return id;
        }, ct);
}
