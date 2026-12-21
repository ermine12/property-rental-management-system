using Dwelio.API.DTOs.RentalUnits;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IRentalUnitService
{
    Task<PagedResult<RentalUnitDto>> ListAsync(int propertyId, int page, int pageSize, CancellationToken ct);
    Task<RentalUnitDto> GetAsync(int id, CancellationToken ct);
    Task<RentalUnitDto> CreateAsync(int propertyId, RentalUnitRequestDto request, CancellationToken ct);
}
