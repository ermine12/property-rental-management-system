using Dwelio.API.Constants;
using Dwelio.API.DTOs.Properties;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/properties")]
[Authorize(Roles = Roles.Owner)]
public class PropertiesController(IPropertyService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<PropertyDto>> List(CancellationToken ct, int page = 1, int pageSize = 20) =>
        service.ListAsync(page, pageSize, ct);

    [HttpGet("{id:int}")]
    public Task<PropertyDto> Get(int id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<PropertyDto>> Create(PropertyRequestDto request, CancellationToken ct)
    {
        var property = await service.SaveAsync(null, request, ct);
        return CreatedAtAction(nameof(Get), new { id = property.PropertyId }, property);
    }

    [HttpPut("{id:int}")]
    public Task<PropertyDto> Update(int id, PropertyRequestDto request, CancellationToken ct) =>
        service.SaveAsync(id, request, ct);

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetActive(int id, PropertyStatusDto request, CancellationToken ct)
    {
        await service.SetActiveAsync(id, request.IsActive!.Value, ct);
        return NoContent();
    }
}
