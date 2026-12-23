using Dwelio.API.DTOs.Maintenance;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IMaintenanceRequestService
{
    Task<MaintenanceRequestDto> CreateAsync(CreateMaintenanceRequestDto request, CancellationToken ct);
    Task<PagedResult<MaintenanceRequestDto>> ListAsync(string? status, int page, int pageSize, CancellationToken ct);
    Task<MaintenanceRequestDto> GetAsync(int id, CancellationToken ct);
    Task<MaintenanceRequestDto> UpdateStatusAsync(int id, UpdateMaintenanceStatusDto request, CancellationToken ct);
}
