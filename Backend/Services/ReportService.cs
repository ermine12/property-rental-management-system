using Dwelio.API.Constants;
using Dwelio.API.Data;
using Dwelio.API.DTOs.Reports;
using Dwelio.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db) => _db = db;

    public async Task<SystemSummaryDto> GetSystemSummaryAsync(CancellationToken ct = default)
    {
        // User counts – single query with grouping
        var userCounts = await _db.Users
            .GroupBy(u => u.Role)
            .Select(g => new { Role = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int admins = userCounts.FirstOrDefault(r => r.Role == Roles.Admin)?.Count  ?? 0;
        int owners = userCounts.FirstOrDefault(r => r.Role == Roles.Owner)?.Count  ?? 0;
        int tenants = userCounts.FirstOrDefault(r => r.Role == Roles.Tenant)?.Count ?? 0;
        int totalUsers = admins + owners + tenants;

        // Property count
        int totalProperties = await _db.Properties.CountAsync(ct);

        // Unit counts
        int totalUnits    = await _db.RentalUnits.CountAsync(ct);
        int occupiedUnits = await _db.RentalUnits
            .CountAsync(u => u.Status == "Occupied", ct);

        decimal occupancyRate = totalUnits > 0
            ? Math.Round((decimal)occupiedUnits / totalUnits * 100, 2)
            : 0m;

        // Active leases
        int activeLeases = await _db.Leases
            .CountAsync(l => l.Status == "Active", ct);

        return new SystemSummaryDto
        {
            Users = new UsersSummaryDto
            {
                Administrators = admins,
                PropertyOwners = owners,
                Tenants        = tenants,
                Total          = totalUsers
            },
            Properties = new PropertiesSummaryDto
            {
                Total = totalProperties
            },
            Units = new UnitsSummaryDto
            {
                Total         = totalUnits,
                Occupied      = occupiedUnits,
                OccupancyRate = occupancyRate
            },
            Leases = new LeasesSummaryDto
            {
                Active = activeLeases
            }
        };
    }
}
