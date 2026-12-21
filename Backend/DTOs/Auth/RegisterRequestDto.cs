using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.Auth;

/// <summary>Request body for POST /api/v1/auth/register</summary>
public class RegisterRequestDto
{
    [Required(ErrorMessage = "FullName is required.")]
    [MaxLength(120, ErrorMessage = "FullName must not exceed 120 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email is not a valid email address.")]
    [MaxLength(150, ErrorMessage = "Email must not exceed 150 characters.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "PhoneNumber is required.")]
    [MaxLength(25, ErrorMessage = "PhoneNumber must not exceed 25 characters.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role is required.")]
    public string Role { get; set; } = string.Empty;
}
