using Dwelio.API.DTOs.RentalUnits;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IRentalUnitService
{
    Task<PagedResult<RentalUnitDto>> ListAsync(int propertyId, int page, int pageSize, CancellationToken ct);
    Task<RentalUnitDto> GetAsync(int id, CancellationToken ct);
    Task<RentalUnitDto> CreateAsync(int propertyId, RentalUnitRequestDto request, CancellationToken ct);
    Task<RentalUnitDto> UpdateAsync(int id, RentalUnitRequestDto request, CancellationToken ct);
    Task SetStatusAsync(int id, string status, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
    Task<VacantUnitDto> VacancyAsync(int id, CancellationToken ct);
    Task<PagedResult<VacantUnitDto>> SearchAsync(VacancyQuery filter, CancellationToken ct);
}
