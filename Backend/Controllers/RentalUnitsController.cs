using Dwelio.API.Constants;
using Dwelio.API.DTOs.RentalUnits;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/units")]
[Authorize(Roles = Roles.Owner)]
public class RentalUnitsController(IRentalUnitService service) : ControllerBase
{
    [HttpGet("~/api/v1/properties/{propertyId:int}/units")]
    public Task<PagedResult<RentalUnitDto>> List(int propertyId, CancellationToken ct, int page = 1, int pageSize = 20) =>
        service.ListAsync(propertyId, page, pageSize, ct);

    [HttpGet("{id:int}")]
    public Task<RentalUnitDto> Get(int id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost("~/api/v1/properties/{propertyId:int}/units")]
    public async Task<ActionResult<RentalUnitDto>> Create(int propertyId, RentalUnitRequestDto request, CancellationToken ct)
    {
        var unit = await service.CreateAsync(propertyId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = unit.UnitId }, unit);
    }

    [HttpPut("{id:int}")]
    public Task<RentalUnitDto> Update(int id, RentalUnitRequestDto request, CancellationToken ct) =>
        service.UpdateAsync(id, request, ct);

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, UnitStatusDto request, CancellationToken ct)
    {
        await service.SetStatusAsync(id, request.Status, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
