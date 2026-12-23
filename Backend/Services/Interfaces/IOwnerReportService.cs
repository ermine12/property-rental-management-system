using Dwelio.API.DTOs.Reports;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IOwnerReportService
{
    Task<PagedResult<PropertyOccupancyDto>> OccupancyAsync(int page, int pageSize, CancellationToken ct);
    Task<RentCollectionReportDto> RentCollectionAsync(RentCollectionQuery period, CancellationToken ct);
    Task<PagedResult<OutstandingBalanceDto>> OutstandingBalancesAsync(int page, int pageSize, CancellationToken ct);
}
