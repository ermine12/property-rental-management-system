using Dwelio.API.Constants;
using Dwelio.API.DTOs.UnitTypes;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/unit-types")]
[Produces("application/json")]
public class UnitTypesController : ControllerBase
{
    private readonly IUnitTypeService _unitTypeService;

    public UnitTypesController(IUnitTypeService unitTypeService)
    {
        _unitTypeService = unitTypeService;
    }

    /// <summary>Retrieve all available unit types. Used by Member 2 for unit creation dropdowns.</summary>
    /// <response code="200">List of unit types returned.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<UnitTypeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await _unitTypeService.GetAllAsync(ct);
        return Ok(result);
    }

    /// <summary>Create a new unit type. Administrator only.</summary>
    /// <response code="201">Unit type created.</response>
    /// <response code="400">Validation error (empty name, too long).</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Not an Administrator.</response>
    /// <response code="409">TypeName already exists.</response>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(UnitTypeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUnitTypeRequestDto request, CancellationToken ct)
    {
        var result = await _unitTypeService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), new { id = result.UnitTypeId }, result);
    }

    /// <summary>Update an existing unit type. Administrator only.</summary>
    /// <param name="id">Unit type ID to update.</param>
    /// <response code="200">Updated unit type returned.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Not an Administrator.</response>
    /// <response code="404">Unit type not found.</response>
    /// <response code="409">TypeName already exists.</response>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(UnitTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUnitTypeRequestDto request, CancellationToken ct)
    {
        var result = await _unitTypeService.UpdateAsync(id, request, ct);
        return Ok(result);
    }

    /// <summary>Delete an existing unit type. Administrator only. Fails if any rental unit references it.</summary>
    /// <param name="id">Unit type ID to delete.</param>
    /// <response code="204">Deleted successfully.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Not an Administrator.</response>
    /// <response code="404">Unit type not found.</response>
    /// <response code="409">Unit type is in use by one or more rental units.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _unitTypeService.DeleteAsync(id, ct);
        return NoContent();
    }
}
