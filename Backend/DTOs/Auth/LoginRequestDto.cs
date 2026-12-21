using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.Auth;

/// <summary>Request body for POST /api/v1/auth/login</summary>
public class LoginRequestDto
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email is not a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}
