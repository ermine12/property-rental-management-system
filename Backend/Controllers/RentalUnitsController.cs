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
}
