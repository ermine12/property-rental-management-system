using System.ComponentModel.DataAnnotations;
using Dwelio.API.Constants;
using Dwelio.API.DTOs.Maintenance;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/maintenance-requests")]
[Authorize(Roles = Roles.Owner + "," + Roles.Tenant)]
public class MaintenanceRequestsController(IMaintenanceRequestService service) : ControllerBase
{
    [HttpPost, Authorize(Roles = Roles.Tenant)]
    public async Task<ActionResult<MaintenanceRequestDto>> Create(CreateMaintenanceRequestDto request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.RequestId }, created);
    }

    [HttpGet]
    public Task<PagedResult<MaintenanceRequestDto>> List(CancellationToken ct,
        [RegularExpression(UpdateMaintenanceStatusDto.AllowedStatuses)] string? status = null,
        int page = PaginationHelper.DefaultPage, int pageSize = PaginationHelper.DefaultPageSize) =>
        service.ListAsync(status, page, pageSize, ct);

    [HttpGet("{id:int}")]
    public Task<MaintenanceRequestDto> Get(int id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPatch("{id:int}/status"), Authorize(Roles = Roles.Owner)]
    public Task<MaintenanceRequestDto> UpdateStatus(int id, UpdateMaintenanceStatusDto request, CancellationToken ct) =>
        service.UpdateStatusAsync(id, request, ct);
}
