using Dwelio.API.DTOs.Properties;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IPropertyService
{
    Task<PagedResult<PropertyDto>> ListAsync(int page, int pageSize, CancellationToken ct);
    Task<PropertyDto> GetAsync(int id, CancellationToken ct);
    Task<PropertyDto> SaveAsync(int? id, PropertyRequestDto request, CancellationToken ct);
    Task SetActiveAsync(int id, bool active, CancellationToken ct);
}
