namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the Invoices table (Table 8 in the Data Dictionary).
/// Unique constraint (LeaseId, BillingYear, BillingMonth) prevents duplicate monthly invoices.
/// Overdue status is derived on read – never stored.
/// </summary>
public class Invoice
{
    public int InvoiceId { get; set; }

    public int LeaseId { get; set; }

    /// <summary>Four-digit Gregorian year; >= 2000.</summary>
    public short BillingYear { get; set; }

    /// <summary>1–12.</summary>
    public byte BillingMonth { get; set; }

    /// <summary>Copied from Leases.MonthlyRent at generation time.</summary>
    public decimal AmountDue { get; set; }

    /// <summary>Built from BillingYear, BillingMonth, Leases.RentDueDay.</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>"Unpaid" | "Partially Paid" | "Paid"  (Overdue derived on read)</summary>
    public string Status { get; set; } = "Unpaid";

    public DateTime CreatedAt { get; set; }

    // Optimistic concurrency token to prevent double-payment race condition
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation
    public Lease Lease { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
