using Dwelio.API.DTOs.Auth;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/me")]
[Authorize]
[Produces("application/json")]
public class MeController : ControllerBase
{
    private readonly IAuthService        _authService;
    private readonly ICurrentUserService _currentUser;

    public MeController(IAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    /// <summary>Get the authenticated user's own profile.</summary>
    /// <response code="200">Profile returned.</response>
    /// <response code="401">Not authenticated.</response>
    [HttpGet]
    [ProducesResponseType(typeof(UserProfileDto2), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),  StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var profile = await _authService.GetCurrentUserAsync(_currentUser.UserId, ct);
        return Ok(profile);
    }

    /// <summary>Change the authenticated user's password.</summary>
    /// <response code="204">Password changed successfully.</response>
    /// <response code="400">Validation error (wrong current password, mismatch, too short).</response>
    /// <response code="401">Not authenticated.</response>
    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken ct)
    {
        await _authService.ChangePasswordAsync(_currentUser.UserId, request, ct);
        return NoContent();
    }
}
