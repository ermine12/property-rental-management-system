using Dwelio.API.Data;
using Dwelio.API.DTOs.RentalUnits;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class RentalUnitService(AppDbContext db, IPropertyService properties, ICurrentUserService user) : IRentalUnitService
{
    private static RentalUnitDto Map(RentalUnit u) =>
        new(u.UnitId, u.PropertyId, u.UnitNumber, u.UnitTypeId, u.Bedrooms, u.MonthlyRent, u.Status);

    private async Task<RentalUnit> OwnedAsync(int id, CancellationToken ct)
    {
        var unit = await db.RentalUnits.Include(u => u.Property).SingleOrDefaultAsync(u => u.UnitId == id, ct)
            ?? throw new NotFoundException("Unit", id);
        if (unit.Property.OwnerId != user.UserId) throw new ForbiddenException();
        return unit;
    }

    public async Task<PagedResult<RentalUnitDto>> ListAsync(int propertyId, int page, int pageSize, CancellationToken ct)
    {
        await properties.GetAsync(propertyId, ct);
        return await db.RentalUnits.AsNoTracking().Where(u => u.PropertyId == propertyId)
            .OrderBy(u => u.UnitId).Select(u => Map(u)).ToPagedResultAsync(page, pageSize, ct);
    }

    public async Task<RentalUnitDto> GetAsync(int id, CancellationToken ct) => Map(await OwnedAsync(id, ct));

    public async Task<RentalUnitDto> CreateAsync(int propertyId, RentalUnitRequestDto request, CancellationToken ct)
    {
        await properties.GetAsync(propertyId, ct);
        var unit = new RentalUnit { PropertyId = propertyId, CreatedAt = DateTime.UtcNow };
        db.RentalUnits.Add(unit);
        return await SaveAsync(unit, request, ct);
    }

    public async Task<RentalUnitDto> UpdateAsync(int id, RentalUnitRequestDto request, CancellationToken ct)
    {
        var unit = await OwnedAsync(id, ct);
        unit.UpdatedAt = DateTime.UtcNow;
        return await SaveAsync(unit, request, ct);
    }

    private async Task<RentalUnitDto> SaveAsync(RentalUnit unit, RentalUnitRequestDto request, CancellationToken ct)
    {
        if (!await db.UnitTypes.AnyAsync(t => t.UnitTypeId == request.UnitTypeId, ct))
            throw new NotFoundException("Unit type", request.UnitTypeId);
        unit.UnitNumber = request.UnitNumber.Trim();
        unit.UnitTypeId = request.UnitTypeId;
        unit.MonthlyRent = request.MonthlyRent;
        unit.Bedrooms = request.Bedrooms;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ConflictException("This unit number already exists on the property.");
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 })
        {
            throw new ConflictException("The property or unit type is no longer available.");
        }
        return Map(unit);
    }

    public async Task SetStatusAsync(int id, string status, CancellationToken ct)
    {
        await OwnedAsync(id, ct);
        var count = await db.RentalUnits.Where(u => u.UnitId == id && u.Status != "Occupied")
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, status)
                .SetProperty(u => u.UpdatedAt, DateTime.UtcNow), ct);
        if (count == 0) throw new ConflictException("Cannot change an occupied unit's status.");
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        await OwnedAsync(id, ct);
        try
        {
            var count = await db.RentalUnits.Where(u => u.UnitId == id && u.Status != "Occupied"
                && !u.Leases.Any() && !u.RentalApplications.Any()).ExecuteDeleteAsync(ct);
            if (count == 0) throw new ConflictException("Occupied units and units with history cannot be deleted.");
        }
        catch (SqlException e) when (e.Number == 547)
        {
            throw new ConflictException("This unit is referenced by another record.");
        }
    }

    private IQueryable<RentalUnit> Vacancies => db.RentalUnits.AsNoTracking()
        .Where(u => u.Status == "Vacant" && u.Property.IsActive);

    private static IQueryable<VacantUnitDto> Project(IQueryable<RentalUnit> units) => units.Select(u => new VacantUnitDto(u.UnitId, u.Property.PropertyName, u.Property.City,
            u.Property.SubCity, u.Property.Address, u.UnitTypeId, u.UnitType.TypeName, u.Bedrooms, u.MonthlyRent));

    public async Task<VacantUnitDto> VacancyAsync(int id, CancellationToken ct) =>
        await Project(Vacancies.Where(u => u.UnitId == id)).SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Vacant unit", id);

    public Task<PagedResult<VacantUnitDto>> SearchAsync(VacancyQuery filter, CancellationToken ct)
    {
        var query = Vacancies;
        if (!string.IsNullOrWhiteSpace(filter.Location))
        {
            var location = filter.Location.Trim();
            query = query.Where(u => u.Property.City.Contains(location) || u.Property.SubCity.Contains(location));
        }
        if (filter.UnitTypeId.HasValue) query = query.Where(u => u.UnitTypeId == filter.UnitTypeId);
        if (filter.MinRent.HasValue) query = query.Where(u => u.MonthlyRent >= filter.MinRent);
        if (filter.MaxRent.HasValue) query = query.Where(u => u.MonthlyRent <= filter.MaxRent);
        return Project(query.OrderBy(u => u.UnitId)).ToPagedResultAsync(filter.Page, filter.PageSize, ct);
    }
}
