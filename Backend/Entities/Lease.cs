namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the Leases table (Table 7 in the Data Dictionary).
/// Filtered unique index UX_Leases_OneActivePerUnit ensures one Active lease per unit.
/// Composite FK (ApplicationId, UnitId, TenantId) → RentalApplications ensures
/// the lease always repeats the exact unit and tenant of its approved application.
/// </summary>
public class Lease
{
    public int LeaseId { get; set; }

    /// <summary>Unique – one application yields at most one lease.</summary>
    public int ApplicationId { get; set; }

    public int UnitId { get; set; }

    public int TenantId { get; set; }

    public DateOnly StartDate { get; set; }

    /// <summary>Must be later than StartDate.</summary>
    public DateOnly EndDate { get; set; }

    /// <summary>Snapshot of agreed monthly rent in ETB.</summary>
    public decimal MonthlyRent { get; set; }

    public decimal SecurityDeposit { get; set; }

    /// <summary>Day of month rent is due; capped at 28.</summary>
    public byte RentDueDay { get; set; }

    /// <summary>"Active" | "Ended"</summary>
    public string Status { get; set; } = "Active";

    /// <summary>Null while Active; required once Ended.</summary>
    public DateOnly? ActualEndDate { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigation
    public RentalApplication Application { get; set; } = null!;
    public RentalUnit RentalUnit { get; set; } = null!;
    public User Tenant { get; set; } = null!;
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public ICollection<MaintenanceRequest> MaintenanceRequests { get; set; } = new List<MaintenanceRequest>();
}
