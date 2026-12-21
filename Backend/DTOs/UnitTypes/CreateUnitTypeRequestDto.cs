using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.UnitTypes;

/// <summary>Request body for POST /api/v1/unit-types</summary>
public class CreateUnitTypeRequestDto
{
    [Required(ErrorMessage = "TypeName is required.")]
    [MaxLength(60, ErrorMessage = "TypeName must not exceed 60 characters.")]
    public string TypeName { get; set; } = string.Empty;

    [MaxLength(250, ErrorMessage = "Description must not exceed 250 characters.")]
    public string? Description { get; set; }
}
