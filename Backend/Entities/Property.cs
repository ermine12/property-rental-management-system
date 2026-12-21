namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the Properties table (Table 4 in the Data Dictionary).
/// Owned by Member 2's business logic; entity defined here for the shared DbContext.
/// </summary>
public class Property
{
    public int PropertyId { get; set; }

    public int OwnerId { get; set; }

    public string PropertyName { get; set; } = string.Empty;

    /// <summary>City – used in vacant-unit search filter.</summary>
    public string City { get; set; } = string.Empty;

    public string SubCity { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    /// <summary>Cannot be deactivated while property has an Active lease.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public User Owner { get; set; } = null!;
    public ICollection<RentalUnit> RentalUnits { get; set; } = new List<RentalUnit>();
}
