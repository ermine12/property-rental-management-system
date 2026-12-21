namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the MaintenanceRequests table (Table 10 in the Data Dictionary).
/// Links to LeaseId to resolve both unit and tenant (3NF).
/// Once Resolved, status cannot be changed back to Open.
/// </summary>
public class MaintenanceRequest
{
    public int RequestId { get; set; }

    public int LeaseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>"Low" | "Medium" | "High"</summary>
    public string Priority { get; set; } = string.Empty;

    /// <summary>"Open" | "In Progress" | "Resolved"</summary>
    public string Status { get; set; } = "Open";

    public string? OwnerNotes { get; set; }

    public DateTime SubmittedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Populated only when Status = "Resolved".</summary>
    public DateTime? ResolvedAt { get; set; }

    // Navigation
    public Lease Lease { get; set; } = null!;
}
