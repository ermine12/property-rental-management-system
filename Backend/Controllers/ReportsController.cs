using Dwelio.API.Constants;
using Dwelio.API.DTOs.Reports;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize(Roles = Roles.Admin)]
[Produces("application/json")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// System summary dashboard (RMS-06). Returns user counts by role, total properties,
    /// total/occupied units, occupancy rate, and active lease count.
    /// </summary>
    /// <response code="200">System summary returned.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Not an Administrator.</response>
    [HttpGet("system-summary")]
    [ProducesResponseType(typeof(SystemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),   StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails),   StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSystemSummary(CancellationToken ct)
    {
        var result = await _reportService.GetSystemSummaryAsync(ct);
        return Ok(result);
    }
}
