using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.Reports;

public record PropertyOccupancyDto(int PropertyId, string PropertyName, int TotalUnits, int OccupiedUnits, int VacantUnits)
{
    public decimal OccupancyRate => TotalUnits == 0 ? 0m : Math.Round(100m * OccupiedUnits / TotalUnits, 2);
}

public class RentCollectionQuery
{
    [Range(2000, 9999)]
    public short Year { get; init; }

    [Range(1, 12)]
    public byte Month { get; init; }
}

public record RentCollectionAmountsDto(decimal Invoiced, decimal Collected)
{
    public decimal Outstanding => Invoiced - Collected;
}

public record PropertyRentCollectionDto(int PropertyId, string PropertyName, decimal Invoiced, decimal Collected)
    : RentCollectionAmountsDto(Invoiced, Collected);

public record RentCollectionReportDto(short Year, byte Month, IReadOnlyList<PropertyRentCollectionDto> Properties,
    RentCollectionAmountsDto Totals);

public record OutstandingBalanceDto(int InvoiceId, int LeaseId, int PropertyId, string PropertyName,
    int UnitId, string UnitNumber, int TenantId, string TenantName, short BillingYear, byte BillingMonth,
    DateOnly DueDate, decimal AmountDue, decimal AmountPaid, int DaysPastDue)
{
    public decimal Balance => AmountDue - AmountPaid;
}
