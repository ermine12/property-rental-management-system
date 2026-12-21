using Dwelio.API.Data;
using Dwelio.API.DTOs.Properties;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class PropertyService(AppDbContext db, ICurrentUserService user) : IPropertyService
{
    private static PropertyDto Map(Property p) =>
        new(p.PropertyId, p.PropertyName, p.City, p.SubCity, p.Address, p.IsActive);

    public Task<PagedResult<PropertyDto>> ListAsync(int page, int pageSize, CancellationToken ct) =>
        db.Properties.AsNoTracking().Where(p => p.OwnerId == user.UserId)
            .OrderBy(p => p.PropertyId).Select(p => Map(p)).ToPagedResultAsync(page, pageSize, ct);

    private async Task<Property> OwnedAsync(int id, CancellationToken ct)
    {
        var property = await db.Properties.FindAsync([id], ct) ?? throw new NotFoundException("Property", id);
        if (property.OwnerId != user.UserId) throw new ForbiddenException("This property belongs to another owner.");
        return property;
    }

    public async Task<PropertyDto> GetAsync(int id, CancellationToken ct) => Map(await OwnedAsync(id, ct));

    public async Task<PropertyDto> SaveAsync(int? id, PropertyRequestDto request, CancellationToken ct)
    {
        var property = id.HasValue ? await OwnedAsync(id.Value, ct)
            : new Property { OwnerId = user.UserId, CreatedAt = DateTime.UtcNow };
        property.PropertyName = request.PropertyName.Trim();
        property.City = request.City.Trim();
        property.SubCity = request.SubCity.Trim();
        property.Address = request.Address.Trim();
        if (id == null) db.Properties.Add(property);
        else property.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Map(property);
    }

    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        await OwnedAsync(id, ct);
        var changed = await db.Properties.Where(p => p.PropertyId == id && p.OwnerId == user.UserId)
            .Where(p => active || !p.RentalUnits.Any(u => u.Leases.Any(l => l.Status == "Active")))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, active)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow), ct);
        if (changed == 0) throw new ConflictException("A property with an active lease cannot be deactivated.");
    }
}
