using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class RentalApplicationConfiguration : IEntityTypeConfiguration<RentalApplication>
{
    public void Configure(EntityTypeBuilder<RentalApplication> builder)
    {
        builder.HasKey(a => a.ApplicationId);

        builder.Property(a => a.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Pending");
        builder.Property(a => a.RejectionReason).HasMaxLength(300).IsRequired(false);
        builder.Property(a => a.ApplicantNote).HasMaxLength(500).IsRequired(false);
        builder.Property(a => a.SubmittedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(a => a.ReviewedAt).IsRequired(false);

        // Composite unique key targeted by the Leases composite FK
        builder.HasIndex(a => new { a.ApplicationId, a.UnitId, a.TenantId })
            .IsUnique()
            .HasDatabaseName("UQ_Applications_AppUnitTenant");

        // Filtered unique index: one Pending application per (UnitId, TenantId)
        builder.HasIndex(a => new { a.UnitId, a.TenantId })
            .IsUnique()
            .HasFilter("[Status] = 'Pending'")
            .HasDatabaseName("UX_Applications_Pending");

        builder.HasOne(a => a.RentalUnit)
            .WithMany(u => u.RentalApplications)
            .HasForeignKey(a => a.UnitId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(a => a.Tenant)
            .WithMany(u => u.RentalApplications)
            .HasForeignKey(a => a.TenantId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Applications_Status",
                "[Status] IN ('Pending', 'Approved', 'Rejected', 'Leased', 'Cancelled')");
            t.HasCheckConstraint("CK_Applications_Rejection",
                "[Status] <> 'Rejected' OR LEN(TRIM([RejectionReason])) > 0");
        });
    }
}
