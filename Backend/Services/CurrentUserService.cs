using System.Security.Claims;
using Dwelio.API.Services.Interfaces;

namespace Dwelio.API.Services;

/// <summary>
/// Reads the authenticated user's identity from the validated JWT claims.
/// Registered as Scoped so it has access to the current HTTP context.
/// </summary>
public class CurrentUserService : ICurrentUserService
{
    public int    UserId { get; }
    public string Role   { get; }

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;

        var userIdClaim = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        UserId = userIdClaim is not null ? int.Parse(userIdClaim) : 0;

        Role = user?.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
    }
}
