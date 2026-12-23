using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Dwelio.API.DTOs.Leases;

public record CreateLeaseRequestDto(
    [Range(1, int.MaxValue)] int ApplicationId,
    [property: JsonRequired] DateOnly StartDate,
    [property: JsonRequired] DateOnly EndDate,
    [Range(typeof(decimal), "0.01", "9999999999.99")] decimal MonthlyRent,
    [property: JsonRequired]
    [Range(typeof(decimal), "0", "9999999999.99")] decimal SecurityDeposit,
    [Range(1, 28)] byte RentDueDay) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EndDate <= StartDate)
            yield return new("End date must be later than start date.", [nameof(EndDate)]);
        if (MonthlyRent != decimal.Round(MonthlyRent, 2))
            yield return new("Monthly rent can have at most two decimal places.", [nameof(MonthlyRent)]);
        if (SecurityDeposit != decimal.Round(SecurityDeposit, 2))
            yield return new("Security deposit can have at most two decimal places.", [nameof(SecurityDeposit)]);
    }
}

public record EndLeaseRequestDto([property: JsonRequired] DateOnly ActualEndDate);

public record LeaseDto(int LeaseId, int ApplicationId, int UnitId, string UnitNumber,
    int PropertyId, string PropertyName, int TenantId, string TenantName, string OwnerName,
    string OwnerPhoneNumber, DateOnly StartDate, DateOnly EndDate, decimal MonthlyRent,
    decimal SecurityDeposit, byte RentDueDay, string Status, DateOnly? ActualEndDate, DateTime CreatedAt);
