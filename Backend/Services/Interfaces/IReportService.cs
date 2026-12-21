using Dwelio.API.DTOs.Reports;

namespace Dwelio.API.Services.Interfaces;

public interface IReportService
{
    Task<SystemSummaryDto> GetSystemSummaryAsync(CancellationToken ct = default);
}
