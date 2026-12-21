namespace Dwelio.API.Entities;

/// <summary>
/// Maps to the Payments table (Table 9 in the Data Dictionary).
/// Multiple partial payments per invoice are allowed.
/// Service logic ensures total payments never exceed InvoiceId.AmountDue.
/// </summary>
public class Payment
{
    public int PaymentId { get; set; }

    public int InvoiceId { get; set; }

    /// <summary>Property owner who entered this payment record.</summary>
    public int RecordedByUserId { get; set; }

    public DateOnly PaymentDate { get; set; }

    /// <summary>Amount in ETB; must be greater than zero.</summary>
    public decimal Amount { get; set; }

    /// <summary>"Cash" | "Bank Transfer" | "Mobile Money"</summary>
    public string PaymentMethod { get; set; } = string.Empty;

    public string? ReferenceNumber { get; set; }

    public DateTime RecordedAt { get; set; }

    // Navigation
    public Invoice Invoice { get; set; } = null!;
    public User RecordedBy { get; set; } = null!;
}
