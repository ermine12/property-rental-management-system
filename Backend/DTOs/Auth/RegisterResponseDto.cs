namespace Dwelio.API.DTOs.Auth;

/// <summary>Response body for successful POST /api/v1/auth/register (201 Created)</summary>
public class RegisterResponseDto
{
    public int    UserId   { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email    { get; set; } = string.Empty;
    public string Role     { get; set; } = string.Empty;
}
