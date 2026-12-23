using System.ComponentModel.DataAnnotations;
using Dwelio.API.Constants;
using Dwelio.API.DTOs.Leases;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/leases")]
[Authorize(Roles = Roles.Owner + "," + Roles.Tenant)]
public class LeasesController(ILeaseService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<LeaseDto>> List(CancellationToken ct,
        [RegularExpression("Active|Ended")] string? status = null, int page = 1, int pageSize = 20) =>
        service.ListAsync(status, page, pageSize, ct);

    [HttpGet("{id:int}")]
    public Task<LeaseDto> Get(int id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost, Authorize(Roles = Roles.Owner)]
    public async Task<ActionResult<LeaseDto>> Create(CreateLeaseRequestDto request, CancellationToken ct)
    {
        var lease = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = lease.LeaseId }, lease);
    }

    [HttpPost("{id:int}/end"), Authorize(Roles = Roles.Owner)]
    public Task<LeaseDto> End(int id, EndLeaseRequestDto request, CancellationToken ct) =>
        service.EndAsync(id, request, ct);
}
