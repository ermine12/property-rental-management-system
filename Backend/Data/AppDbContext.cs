using Dwelio.API.Data.Configurations;
using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Data;

/// <summary>
/// Single shared DbContext for all nine tables.
/// Members 2 and 3 add their services against this context – do NOT create additional DbContexts.
/// All entity configurations live in Data/Configurations/ via IEntityTypeConfiguration&lt;T&gt;.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ── All nine tables ──────────────────────────────────────────────
    public DbSet<User>               Users               => Set<User>();
    public DbSet<UnitType>           UnitTypes           => Set<UnitType>();
    public DbSet<Property>           Properties          => Set<Property>();
    public DbSet<RentalUnit>         RentalUnits         => Set<RentalUnit>();
    public DbSet<RentalApplication>  RentalApplications  => Set<RentalApplication>();
    public DbSet<Lease>              Leases              => Set<Lease>();
    public DbSet<Invoice>            Invoices            => Set<Invoice>();
    public DbSet<Payment>            Payments            => Set<Payment>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all IEntityTypeConfiguration<T> classes in this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
