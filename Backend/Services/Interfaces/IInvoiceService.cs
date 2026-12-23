using Dwelio.API.DTOs.Invoices;
using Dwelio.API.DTOs.Payments;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IInvoiceService
{
    Task<GenerateInvoicesResultDto> GenerateAsync(GenerateInvoicesRequestDto request, CancellationToken ct);
    Task<InvoicePageDto> ListAsync(InvoiceQuery query, CancellationToken ct);
    Task<InvoiceDto> GetAsync(int id, CancellationToken ct);
    Task<PagedResult<PaymentDto>> ListPaymentsAsync(int id, int page, int pageSize, CancellationToken ct);
    Task<PaymentDto> RecordPaymentAsync(int id, RecordPaymentRequestDto request, CancellationToken ct);
}
