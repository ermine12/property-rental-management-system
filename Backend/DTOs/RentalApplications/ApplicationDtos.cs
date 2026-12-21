using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.RentalApplications;

public record ApplyRequestDto([Range(1, int.MaxValue)] int UnitId, DateOnly DesiredMoveInDate,
    [StringLength(500)] string? Note) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (DesiredMoveInDate < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3)))
            yield return new("Move-in date must be today or later.", [nameof(DesiredMoveInDate)]);
    }
}

public record RejectRequestDto([Required, StringLength(300)] string Reason);

public record ApplicationDto(int ApplicationId, int UnitId, string UnitNumber, string PropertyName,
    int TenantId, string ApplicantName, string PhoneNumber, DateOnly DesiredMoveInDate,
    string? Note, string Status, string? RejectionReason, DateTime SubmittedAt, DateTime? ReviewedAt);
