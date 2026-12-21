using Dwelio.API.DTOs.RentalApplications;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IRentalApplicationService
{
    Task<PagedResult<ApplicationDto>> ListAsync(string? status, int? unitId, int page, int pageSize, CancellationToken ct);
    Task<ApplicationDto> GetAsync(int id, CancellationToken ct);
    Task<ApplicationDto> ApplyAsync(ApplyRequestDto request, CancellationToken ct);
    Task<ApplicationDto> DecideAsync(int id, string status, string? reason, CancellationToken ct);
}
