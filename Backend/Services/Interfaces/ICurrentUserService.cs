namespace Dwelio.API.Services.Interfaces;

/// <summary>
/// Provides the authenticated user's identity extracted from the validated JWT.
/// Never trust UserId or Role from the request body for authentication decisions.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>The UserId from the JWT NameIdentifier claim.</summary>
    int UserId { get; }

    /// <summary>The Role from the JWT role claim.</summary>
    string Role { get; }
}
