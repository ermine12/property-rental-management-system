using Dwelio.API.DTOs.Auth;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService        _authService;
    private readonly ICurrentUserService _currentUser;

    public AuthController(IAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    /// <summary>Register a new Tenant or Property Owner account.</summary>
    /// <response code="201">Account created successfully.</response>
    /// <response code="400">Validation error (missing field, short password, invalid role).</response>
    /// <response code="409">Email is already registered.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RegisterResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails),      StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails),      StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request, CancellationToken ct)
    {
        var result = await _authService.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(Register), new { id = result.UserId }, result);
    }

    /// <summary>Authenticate and receive a JWT access token.</summary>
    /// <response code="200">Login successful, token returned.</response>
    /// <response code="401">Invalid email or password.</response>
    /// <response code="403">Account is deactivated.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),   StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails),   StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(request, ct);
        return Ok(result);
    }

    /// <summary>
    /// Logout the current user. This is a stateless JWT API – the token remains
    /// cryptographically valid until expiry. The React client must delete the stored token.
    /// </summary>
    /// <response code="204">Logout acknowledged; client must delete its token.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        // Stateless JWT: no server-side session to invalidate.
        // Client is responsible for deleting the access token from local storage.
        return NoContent();
    }
}
