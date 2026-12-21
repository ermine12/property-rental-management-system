using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.Users;

/// <summary>Request body for PATCH /api/v1/users/{id}/status</summary>
public class UpdateUserStatusRequestDto
{
    [Required(ErrorMessage = "IsActive is required.")]
    public bool IsActive { get; set; }
}
