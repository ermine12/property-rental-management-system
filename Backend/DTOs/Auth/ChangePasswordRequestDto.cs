using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.Auth;

/// <summary>Request body for PUT /api/v1/me/password</summary>
public class ChangePasswordRequestDto
{
    [Required(ErrorMessage = "CurrentPassword is required.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "NewPassword is required.")]
    [MinLength(8, ErrorMessage = "New password must be at least 8 characters.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "ConfirmPassword is required.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
