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

public record VacantUnitDto(int UnitId, string PropertyName, string City, string SubCity,
    string Address, int UnitTypeId, string UnitType, int Bedrooms, decimal MonthlyRent);

public class VacancyQuery : IValidatableObject
{
    public string? Location { get; set; }
    [Range(1, int.MaxValue)] public int? UnitTypeId { get; set; }
    public decimal? MinRent { get; set; }
    public decimal? MaxRent { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (MinRent < 0 || MaxRent < 0 || MinRent > MaxRent)
            yield return new("Invalid rent range.", [nameof(MinRent), nameof(MaxRent)]);
    }
}
