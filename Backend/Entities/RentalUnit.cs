namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the RentalUnits table (Table 5 in the Data Dictionary).
/// Unit status transitions: Vacant ↔ Under Maintenance (Member 2),
/// Vacant → Occupied (Member 3 on lease create), Occupied → Vacant (Member 3 on lease end).
/// </summary>
public class RentalUnit
{
    public int UnitId { get; set; }

    public int PropertyId { get; set; }

    public int UnitTypeId { get; set; }

    /// <summary>Unique within the same property; door / unit code.</summary>
    public string UnitNumber { get; set; } = string.Empty;

    /// <summary>0 is permitted (studios / shops).</summary>
    public int Bedrooms { get; set; }

    /// <summary>Monthly rent in ETB; must be greater than zero.</summary>
    public decimal MonthlyRent { get; set; }

    /// <summary>"Vacant" | "Occupied" | "Under Maintenance"</summary>
    public string Status { get; set; } = "Vacant";

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public Property Property { get; set; } = null!;
    public UnitType UnitType { get; set; } = null!;
    public ICollection<RentalApplication> RentalApplications { get; set; } = new List<RentalApplication>();
    public ICollection<Lease> Leases { get; set; } = new List<Lease>();
}
