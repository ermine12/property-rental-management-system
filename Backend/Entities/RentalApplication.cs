namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the RentalApplications table (Table 6 in the Data Dictionary).
/// Filtered unique index UX_Applications_Pending enforces one Pending application
/// per (UnitId, TenantId) combination at the database level.
/// (ApplicationId, UnitId, TenantId) is a composite unique key targeted by Leases FK.
/// </summary>
public class RentalApplication
{
    public int ApplicationId { get; set; }

    public int UnitId { get; set; }

    public int TenantId { get; set; }

    /// <summary>Requested move-in date; must be today or later on submission.</summary>
    public DateOnly DesiredMoveInDate { get; set; }

    public string? ApplicantNote { get; set; }

    /// <summary>"Pending" | "Approved" | "Rejected" | "Leased" | "Cancelled"</summary>
    public string Status { get; set; } = "Pending";

    /// <summary>Required when Status = "Rejected".</summary>
    public string? RejectionReason { get; set; }

    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }

    // Navigation
    public RentalUnit RentalUnit { get; set; } = null!;
    public User Tenant { get; set; } = null!;
    public Lease? Lease { get; set; }
}
