namespace Dwelio.API.DTOs.Reports;

/// <summary>Response DTO for GET /api/v1/reports/system-summary</summary>
public class SystemSummaryDto
{
    public UsersSummaryDto    Users      { get; set; } = new();
    public PropertiesSummaryDto Properties { get; set; } = new();
    public UnitsSummaryDto    Units      { get; set; } = new();
    public LeasesSummaryDto   Leases     { get; set; } = new();
}

public class UsersSummaryDto
{
    public int Administrators { get; set; }
    public int PropertyOwners { get; set; }
    public int Tenants        { get; set; }
    public int Total          { get; set; }
}

public class PropertiesSummaryDto
{
    public int Total { get; set; }
}

public class UnitsSummaryDto
{
    public int     Total          { get; set; }
    public int     Occupied       { get; set; }
    public decimal OccupancyRate  { get; set; }
}

public class LeasesSummaryDto
{
    public int Active { get; set; }
}
