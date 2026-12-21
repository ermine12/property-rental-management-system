using System.Data;
using Dwelio.API.Constants;
using Dwelio.API.Data;
using Dwelio.API.DTOs.RentalApplications;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class RentalApplicationService(AppDbContext db, ICurrentUserService user) : IRentalApplicationService
{
    private IQueryable<RentalApplication> Visible => user.Role == Roles.Owner
        ? db.RentalApplications.Where(a => a.RentalUnit.Property.OwnerId == user.UserId)
        : db.RentalApplications.Where(a => a.TenantId == user.UserId);

    private static IQueryable<ApplicationDto> Project(IQueryable<RentalApplication> query) =>
        query.AsNoTracking().Select(a => new ApplicationDto(a.ApplicationId, a.UnitId,
            a.RentalUnit.UnitNumber, a.RentalUnit.Property.PropertyName, a.TenantId,
            a.Tenant.FullName, a.Tenant.PhoneNumber, a.DesiredMoveInDate, a.ApplicantNote,
            a.Status, a.RejectionReason, DateTime.SpecifyKind(a.SubmittedAt, DateTimeKind.Utc),
            a.ReviewedAt.HasValue ? DateTime.SpecifyKind(a.ReviewedAt.Value, DateTimeKind.Utc) : null));

    public Task<PagedResult<ApplicationDto>> ListAsync(string? status, int? unitId, int page, int pageSize, CancellationToken ct)
    {
        var query = Visible;
        if (unitId.HasValue) query = query.Where(a => a.UnitId == unitId);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(a => a.Status == status);
        return Project(query.OrderByDescending(a => a.ApplicationId)).ToPagedResultAsync(page, pageSize, ct);
    }

    public async Task<ApplicationDto> GetAsync(int id, CancellationToken ct)
    {
        var result = await Project(Visible.Where(a => a.ApplicationId == id)).SingleOrDefaultAsync(ct);
        if (result != null) return result;
        if (await db.RentalApplications.AnyAsync(a => a.ApplicationId == id, ct)) throw new ForbiddenException();
        throw new NotFoundException("Application", id);
    }

    public async Task<ApplicationDto> ApplyAsync(ApplyRequestDto request, CancellationToken ct)
    {
        // Keep the unit and property available until the pending application is inserted.
        var id = await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
            var unit = await db.RentalUnits.Where(u => u.UnitId == request.UnitId)
                .Select(u => new { u.Status, u.Property.IsActive }).SingleOrDefaultAsync(ct)
                ?? throw new NotFoundException("Unit", request.UnitId);
            if (!unit.IsActive || unit.Status != "Vacant") throw new ConflictException("Unit is unavailable.");

            var application = new RentalApplication
            {
                UnitId = request.UnitId, TenantId = user.UserId, SubmittedAt = DateTime.UtcNow,
                DesiredMoveInDate = request.DesiredMoveInDate, ApplicantNote = request.Note?.Trim()
            };
            db.RentalApplications.Add(application);
            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return application.ApplicationId;
            }
            catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("You already have a pending application for this unit.");
            }
            finally
            {
                db.Entry(application).State = EntityState.Detached;
            }
        });
        return await GetAsync(id, ct);
    }

    public async Task<ApplicationDto> DecideAsync(int id, string status, string? reason, CancellationToken ct)
    {
        var pending = Visible.Where(a => a.ApplicationId == id && a.Status == "Pending");
        if (status == "Approved")
            pending = pending.Where(a => a.RentalUnit.Status == "Vacant" && a.RentalUnit.Property.IsActive);

        DateTime? reviewed = status == "Cancelled" ? null : DateTime.UtcNow;
        var count = await pending.ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, status)
            .SetProperty(a => a.RejectionReason, reason).SetProperty(a => a.ReviewedAt, reviewed), ct);
        var result = await GetAsync(id, ct);
        if (count == 0) throw new ConflictException("Application is no longer pending or the unit is unavailable.");
        return result;
    }
}
