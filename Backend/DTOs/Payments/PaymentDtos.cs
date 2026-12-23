using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Dwelio.API.DTOs.Payments;

public record RecordPaymentRequestDto(
    [property: JsonRequired] DateOnly PaymentDate,
    [Range(typeof(decimal), "0.01", "9999999999.99")] decimal Amount,
    [Required, RegularExpression("Cash|Bank Transfer|Mobile Money")] string PaymentMethod,
    [StringLength(100)] string? ReferenceNumber) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Amount != decimal.Round(Amount, 2))
            yield return new("Payment amount can have at most two decimal places.", [nameof(Amount)]);
    }
}

public record PaymentDto(int PaymentId, int InvoiceId, DateOnly PaymentDate, decimal Amount,
    string PaymentMethod, string? ReferenceNumber, DateTime RecordedAt);
