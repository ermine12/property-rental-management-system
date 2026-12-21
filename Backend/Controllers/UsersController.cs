using Dwelio.API.Constants;
using Dwelio.API.DTOs.Users;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = Roles.Admin)]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IUserService        _userService;
    private readonly ICurrentUserService _currentUser;

    public UsersController(IUserService userService, ICurrentUserService currentUser)
    {
        _userService = userService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// List all registered users. Supports filtering by name/email search, role, active status, and pagination.
    /// </summary>
    /// <param name="search">Search by FullName or Email (optional).</param>
    /// <param name="role">Filter by role: Administrator, Property Owner, Tenant (optional).</param>
    /// <param name="isActive">Filter by active status (optional).</param>
    /// <param name="page">Page number (default: 1).</param>
    /// <param name="pageSize">Page size (default: 20, max: 100).</param>
    /// <response code="200">Paginated user list returned.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Not an Administrator.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UserProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),              StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails),              StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] bool?   isActive,
        [FromQuery] int     page     = PaginationHelper.DefaultPage,
        [FromQuery] int     pageSize = PaginationHelper.DefaultPageSize,
        CancellationToken   ct       = default)
    {
        var result = await _userService.GetUsersAsync(search, role, isActive, page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>Activate or deactivate a user account.</summary>
    /// <param name="id">The user's ID.</param>
    /// <response code="200">Updated user profile returned.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="403">Admin attempting to deactivate their own account.</response>
    /// <response code="404">User not found.</response>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        int                           id,
        [FromBody] UpdateUserStatusRequestDto request,
        CancellationToken             ct = default)
    {
        var result = await _userService.UpdateUserStatusAsync(id, _currentUser.UserId, request.IsActive, ct);
        return Ok(result);
    }
}
