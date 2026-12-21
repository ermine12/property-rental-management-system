using Dwelio.API.DTOs.UnitTypes;

namespace Dwelio.API.Services.Interfaces;

public interface IUnitTypeService
{
    Task<IEnumerable<UnitTypeDto>> GetAllAsync(CancellationToken ct = default);
    Task<UnitTypeDto>              CreateAsync(CreateUnitTypeRequestDto request, CancellationToken ct = default);
    Task<UnitTypeDto>              UpdateAsync(int id, UpdateUnitTypeRequestDto request, CancellationToken ct = default);
    Task                           DeleteAsync(int id, CancellationToken ct = default);
}
