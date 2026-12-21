using Dwelio.API.Constants;
using Dwelio.API.DTOs.RentalUnits;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/vacant-units")]
[AllowAnonymous]
public class VacantUnitsController(IRentalUnitService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<VacantUnitDto>> Search([FromQuery] VacancyQuery filter, CancellationToken ct) =>
        service.SearchAsync(filter, ct);

    [HttpGet("{id:int}")]
    public Task<VacantUnitDto> Get(int id, CancellationToken ct) => service.VacancyAsync(id, ct);
}
