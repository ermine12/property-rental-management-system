namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the UnitTypes table (Table 3 in the Data Dictionary).
/// Administrator manages this. TypeName must be unique.
/// </summary>
public class UnitType
{
    public int UnitTypeId { get; set; }

    /// <summary>Unique category name, e.g. "Apartment", "House", "Shop".</summary>
    public string TypeName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigation
    public ICollection<RentalUnit> RentalUnits { get; set; } = new List<RentalUnit>();
}
