using Dwelio.API.Constants;
using Dwelio.API.DTOs.Invoices;
using Dwelio.API.DTOs.Payments;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwelio.API.Controllers;

[ApiController]
[Route("api/v1/invoices")]
[Authorize(Roles = Roles.Owner + "," + Roles.Tenant)]
public class InvoicesController(IInvoiceService service) : ControllerBase
{
    [HttpPost("generate"), Authorize(Roles = Roles.Owner)]
    public Task<GenerateInvoicesResultDto> Generate(GenerateInvoicesRequestDto request, CancellationToken ct) =>
        service.GenerateAsync(request, ct);

    [HttpGet]
    public Task<InvoicePageDto> List([FromQuery] InvoiceQuery query, CancellationToken ct) =>
        service.ListAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<InvoiceDto> Get(int id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpGet("{invoiceId:int}/payments")]
    public Task<PagedResult<PaymentDto>> ListPayments(int invoiceId, CancellationToken ct,
        int page = PaginationHelper.DefaultPage, int pageSize = PaginationHelper.DefaultPageSize) =>
        service.ListPaymentsAsync(invoiceId, page, pageSize, ct);

    [HttpPost("{invoiceId:int}/payments"), Authorize(Roles = Roles.Owner)]
    public async Task<ActionResult<PaymentDto>> RecordPayment(int invoiceId, RecordPaymentRequestDto request,
        CancellationToken ct)
    {
        var payment = await service.RecordPaymentAsync(invoiceId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = invoiceId }, payment);
    }
}
