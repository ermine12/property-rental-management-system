using Dwelio.API.DTOs.Leases;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface ILeaseService
{
    Task<PagedResult<LeaseDto>> ListAsync(string? status, int page, int pageSize, CancellationToken ct);
    Task<LeaseDto> GetAsync(int id, CancellationToken ct);
    Task<LeaseDto> CreateAsync(CreateLeaseRequestDto request, CancellationToken ct);
    Task<LeaseDto> EndAsync(int id, EndLeaseRequestDto request, CancellationToken ct);
}
