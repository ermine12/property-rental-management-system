using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class LeaseConfiguration : IEntityTypeConfiguration<Lease>
{
    public void Configure(EntityTypeBuilder<Lease> builder)
    {
        builder.HasKey(l => l.LeaseId);

        builder.Property(l => l.MonthlyRent).IsRequired().HasColumnType("DECIMAL(12,2)");
        builder.Property(l => l.SecurityDeposit).IsRequired().HasColumnType("DECIMAL(12,2)").HasDefaultValue(0m);
        builder.Property(l => l.Status).IsRequired().HasMaxLength(15).HasDefaultValue("Active");
        builder.Property(l => l.ActualEndDate).IsRequired(false);
        builder.Property(l => l.CreatedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");

        // ApplicationId is unique: one application → one lease
        builder.HasIndex(l => l.ApplicationId)
            .IsUnique()
            .HasDatabaseName("UQ_Leases_ApplicationId");

        // Filtered unique index: one Active lease per unit
        builder.HasIndex(l => l.UnitId)
            .IsUnique()
            .HasFilter("[Status] = 'Active'")
            .HasDatabaseName("UX_Leases_OneActivePerUnit");

        // Composite FK to RentalApplications
        builder.HasOne(l => l.Application)
            .WithOne(a => a.Lease)
            .HasForeignKey<Lease>(l => new { l.ApplicationId, l.UnitId, l.TenantId })
            .HasPrincipalKey<RentalApplication>(a => new { a.ApplicationId, a.UnitId, a.TenantId })
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(l => l.RentalUnit)
            .WithMany(u => u.Leases)
            .HasForeignKey(l => l.UnitId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(l => l.Tenant)
            .WithMany(u => u.Leases)
            .HasForeignKey(l => l.TenantId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Leases_MonthlyRent", "[MonthlyRent] > 0");
            t.HasCheckConstraint("CK_Leases_SecurityDeposit", "[SecurityDeposit] >= 0");
            t.HasCheckConstraint("CK_Leases_RentDueDay", "[RentDueDay] BETWEEN 1 AND 28");
            t.HasCheckConstraint("CK_Leases_EndDate", "[EndDate] > [StartDate]");
            t.HasCheckConstraint("CK_Leases_Status", "[Status] IN ('Active', 'Ended')");
            t.HasCheckConstraint("CK_Leases_Status_EndDate",
                "([Status] = 'Active' AND [ActualEndDate] IS NULL) OR " +
                "([Status] = 'Ended' AND [ActualEndDate] >= [StartDate])");
        });
    }
}
