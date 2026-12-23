using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Dwelio.API.DTOs.Payments;
using Dwelio.API.Helpers;

namespace Dwelio.API.DTOs.Invoices;

public record GenerateInvoicesRequestDto([Range(2000, 9999)] short Year, [Range(1, 12)] byte Month);

public record GenerateInvoicesResultDto(int Created, int Skipped);

public class InvoiceQuery
{
    [Range(1, int.MaxValue)]
    public int? LeaseId { get; init; }

    [Range(2000, 9999)]
    public short? Year { get; init; }

    [Range(1, 12)]
    public byte? Month { get; init; }

    [RegularExpression("Unpaid|Partially Paid|Paid|Overdue")]
    public string? Status { get; init; }

    public int Page { get; init; } = PaginationHelper.DefaultPage;
    public int PageSize { get; init; } = PaginationHelper.DefaultPageSize;
}

public record InvoiceDto(int InvoiceId, int LeaseId, int UnitId, string UnitNumber,
    int PropertyId, string PropertyName, int TenantId, string TenantName, short BillingYear,
    byte BillingMonth, decimal AmountDue, DateOnly DueDate, decimal AmountPaid, decimal Balance,
    string Status, DateTime CreatedAt)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<PaymentDto>? Payments { get; init; }
}

public class InvoicePageDto : PagedResult<InvoiceDto>
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? TotalOutstanding { get; init; }
}
