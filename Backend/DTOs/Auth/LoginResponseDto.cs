namespace Dwelio.API.DTOs.Auth;

/// <summary>Response body for successful POST /api/v1/auth/login (200 OK)</summary>
public class LoginResponseDto
{
    public string        AccessToken { get; set; } = string.Empty;
    public DateTime      ExpiresAt   { get; set; }
    public AuthUserDto   User        { get; set; } = null!;
}

public class AuthUserDto
{
    public int    UserId   { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Role     { get; set; } = string.Empty;
}
