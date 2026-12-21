namespace Dwelio.API.DTOs.UnitTypes;

/// <summary>Response DTO for unit type data.</summary>
public class UnitTypeDto
{
    public int      UnitTypeId  { get; set; }
    public string   TypeName    { get; set; } = string.Empty;
    public string?  Description { get; set; }
    public DateTime CreatedAt   { get; set; }
}
