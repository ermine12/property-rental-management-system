using Dwelio.API.Constants;
using Dwelio.API.DTOs.Reports;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize(Roles = Roles.Owner)]
public class OwnerReportsController(IOwnerReportService service) : ControllerBase
{
    [HttpGet("occupancy")]
    public Task<PagedResult<PropertyOccupancyDto>> Occupancy(CancellationToken ct,
        int page = PaginationHelper.DefaultPage, int pageSize = PaginationHelper.DefaultPageSize) =>
        service.OccupancyAsync(page, pageSize, ct);

    [HttpGet("rent-collection")]
    public Task<RentCollectionReportDto> RentCollection([FromQuery] RentCollectionQuery period, CancellationToken ct) =>
        service.RentCollectionAsync(period, ct);

    [HttpGet("outstanding-balances")]
    public Task<PagedResult<OutstandingBalanceDto>> OutstandingBalances(CancellationToken ct,
        int page = PaginationHelper.DefaultPage, int pageSize = PaginationHelper.DefaultPageSize) =>
        service.OutstandingBalancesAsync(page, pageSize, ct);
}
