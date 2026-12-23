using System.Data;
using Dwelio.API.Constants;
using Dwelio.API.Data;
using Dwelio.API.DTOs.Maintenance;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class MaintenanceRequestService(AppDbContext db, ICurrentUserService user) : IMaintenanceRequestService
{
    private const string Open = "Open";
    private const string Resolved = "Resolved";

    private IQueryable<MaintenanceRequest> Visible => user.Role == Roles.Owner
        ? db.MaintenanceRequests.Where(request => request.Lease.RentalUnit.Property.OwnerId == user.UserId)
        : db.MaintenanceRequests.Where(request => request.Lease.TenantId == user.UserId);

    private static IQueryable<MaintenanceRequestDto> Project(IQueryable<MaintenanceRequest> query) =>
        query.AsNoTracking().Select(request => new MaintenanceRequestDto(
            request.RequestId, request.LeaseId, request.Lease.UnitId, request.Lease.RentalUnit.UnitNumber,
            request.Lease.RentalUnit.PropertyId, request.Lease.RentalUnit.Property.PropertyName,
            request.Lease.TenantId, request.Lease.Tenant.FullName, request.Title, request.Description,
            request.Priority, request.Status, request.OwnerNotes, DateTime.SpecifyKind(request.SubmittedAt, DateTimeKind.Utc),
            request.UpdatedAt.HasValue ? DateTime.SpecifyKind(request.UpdatedAt.Value, DateTimeKind.Utc) : null,
            request.ResolvedAt.HasValue ? DateTime.SpecifyKind(request.ResolvedAt.Value, DateTimeKind.Utc) : null));

    public Task<PagedResult<MaintenanceRequestDto>> ListAsync(string? status, int page, int pageSize, CancellationToken ct)
    {
        var query = Visible;
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(request => request.Status == status);
        return Project(query.OrderByDescending(request => request.SubmittedAt).ThenByDescending(request => request.RequestId))
            .ToPagedResultAsync(page, pageSize, ct);
    }

    public async Task<MaintenanceRequestDto> GetAsync(int id, CancellationToken ct)
    {
        var request = await Project(Visible.Where(request => request.RequestId == id)).SingleOrDefaultAsync(ct);
        if (request is not null) return request;
        if (await db.MaintenanceRequests.AnyAsync(request => request.RequestId == id, ct)) throw new ForbiddenException();
        throw new NotFoundException("Maintenance request", id);
    }

    public async Task<MaintenanceRequestDto> CreateAsync(CreateMaintenanceRequestDto request, CancellationToken ct)
    {
        int? submittedId = null;
        var id = await db.Database.CreateExecutionStrategy().ExecuteAsync<int>(async token =>
        {
            // Hold the lease check through the insert so ending a lease cannot invalidate it halfway through.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            if (submittedId.HasValue &&
                await db.MaintenanceRequests.AnyAsync(row => row.RequestId == submittedId.Value, token))
            {
                await transaction.CommitAsync(token);
                return submittedId.Value;
            }

            var maintenance = new MaintenanceRequest
            {
                LeaseId = await ActiveLeaseIdAsync(request.LeaseId, token),
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                Priority = request.Priority,
                SubmittedAt = DateTime.UtcNow
            };

            db.MaintenanceRequests.Add(maintenance);
            try
            {
                await db.SaveChangesAsync(token);
                submittedId = maintenance.RequestId;
                await transaction.CommitAsync(token);
                return maintenance.RequestId;
            }
            finally
            {
                db.Entry(maintenance).State = EntityState.Detached;
            }
        }, ct);

        return await GetAsync(id, ct);
    }

    public async Task<MaintenanceRequestDto> UpdateStatusAsync(int id, UpdateMaintenanceStatusDto request, CancellationToken ct)
    {
        var query = Visible.Where(row => row.RequestId == id);
        if (request.Status == Open) query = query.Where(row => row.Status != Resolved);

        var now = DateTime.UtcNow;
        var isResolved = request.Status == Resolved;
        var changeNotes = request.HasOwnerNotes;
        var notes = string.IsNullOrWhiteSpace(request.OwnerNotes) ? null : request.OwnerNotes.Trim();
        var changed = await query.ExecuteUpdateAsync(setters => setters
            .SetProperty(row => row.Status, request.Status)
            .SetProperty(row => row.OwnerNotes, row => changeNotes ? notes : row.OwnerNotes)
            .SetProperty(row => row.UpdatedAt, now)
            .SetProperty(row => row.ResolvedAt, row => isResolved ? row.ResolvedAt ?? now : (DateTime?)null), ct);
        var result = await GetAsync(id, ct);
        if (changed == 0) throw new ConflictException("A resolved maintenance request cannot be changed back to Open.");
        return result;
    }

    private async Task<int> ActiveLeaseIdAsync(int? requestedId, CancellationToken ct)
    {
        var leases = db.Leases.AsNoTracking();
        if (requestedId.HasValue)
        {
            var lease = await leases.Where(lease => lease.LeaseId == requestedId.Value)
                .Select(lease => new { lease.TenantId, lease.Status }).SingleOrDefaultAsync(ct)
                ?? throw new NotFoundException("Lease", requestedId.Value);
            if (lease.TenantId != user.UserId) throw new ForbiddenException();
            if (lease.Status != "Active") throw new ConflictException("An active lease is required to submit a maintenance request.");
            return requestedId.Value;
        }

        var active = await leases.Where(lease => lease.TenantId == user.UserId && lease.Status == "Active")
            .OrderBy(lease => lease.LeaseId).Select(lease => lease.LeaseId).Take(2).ToListAsync(ct);
        return active.Count switch
        {
            0 => throw new ConflictException("An active lease is required to submit a maintenance request."),
            1 => active[0],
            _ => throw new ConflictException("Choose which active lease the maintenance request is for.")
        };
    }
}
