namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the Users table in SQL Server.
/// All nine fields match the approved Logical Database Schema (Table 2).
/// PasswordHash is never returned in API responses.
/// </summary>
public class User
{
    public int UserId { get; set; }

    /// <summary>Full name – NOT NULL, non-blank.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Unique login email.</summary>
    public string Email { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>Bcrypt / PBKDF2 hash via PasswordHasher&lt;User&gt;. Never store plain text.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>One of: "Administrator", "Property Owner", "Tenant".</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>1 = Active, 0 = Inactive. Inactive users cannot log in.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public ICollection<Property> Properties { get; set; } = new List<Property>();
    public ICollection<RentalApplication> RentalApplications { get; set; } = new List<RentalApplication>();
    public ICollection<Lease> Leases { get; set; } = new List<Lease>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
