using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Dwelio.API.DTOs.RentalUnits;

public record RentalUnitRequestDto(
    [Required, StringLength(30)] string UnitNumber,
    [Range(1, int.MaxValue)] int UnitTypeId,
    [property: JsonRequired] [Range(0, int.MaxValue)] int Bedrooms,
    [Range(typeof(decimal), "0.01", "9999999999.99")] decimal MonthlyRent) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (decimal.Round(MonthlyRent, 2) != MonthlyRent)
            yield return new("Use at most two decimal places.", [nameof(MonthlyRent)]);
    }
}

public record UnitStatusDto([Required, AllowedValues("Vacant", "Under Maintenance")] string Status);

public record RentalUnitDto(int UnitId, int PropertyId, string UnitNumber, int UnitTypeId,
    int Bedrooms, decimal MonthlyRent, string Status);
