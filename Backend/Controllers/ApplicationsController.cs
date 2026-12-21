using Dwelio.API.Constants;
using Dwelio.API.DTOs.RentalApplications;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/applications")]
[Authorize(Roles = Roles.Owner + "," + Roles.Tenant)]
public class ApplicationsController(IRentalApplicationService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ApplicationDto>> List(CancellationToken ct, string? status = null, int? unitId = null,
        int page = 1, int pageSize = 20) => service.ListAsync(status, unitId, page, pageSize, ct);

    [HttpGet("{id:int}")]
    public Task<ApplicationDto> Get(int id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost, Authorize(Roles = Roles.Tenant)]
    public async Task<ActionResult<ApplicationDto>> Apply(ApplyRequestDto request, CancellationToken ct)
    {
        var application = await service.ApplyAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = application.ApplicationId }, application);
    }

    [HttpPost("{id:int}/approve"), Authorize(Roles = Roles.Owner)]
    public Task<ApplicationDto> Approve(int id, CancellationToken ct) =>
        service.DecideAsync(id, "Approved", null, ct);

    [HttpPost("{id:int}/reject"), Authorize(Roles = Roles.Owner)]
    public Task<ApplicationDto> Reject(int id, RejectRequestDto request, CancellationToken ct) =>
        service.DecideAsync(id, "Rejected", request.Reason.Trim(), ct);

    [HttpPost("{id:int}/cancel"), Authorize(Roles = Roles.Tenant)]
    public Task<ApplicationDto> Cancel(int id, CancellationToken ct) =>
        service.DecideAsync(id, "Cancelled", null, ct);
}
