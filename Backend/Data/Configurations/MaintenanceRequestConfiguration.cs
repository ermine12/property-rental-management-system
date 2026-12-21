using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class MaintenanceRequestConfiguration : IEntityTypeConfiguration<MaintenanceRequest>
{
    public void Configure(EntityTypeBuilder<MaintenanceRequest> builder)
    {
        builder.HasKey(m => m.RequestId);

        builder.Property(m => m.Title).IsRequired().HasMaxLength(150);
        builder.Property(m => m.Description).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.Priority).IsRequired().HasMaxLength(10);
        builder.Property(m => m.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Open");
        builder.Property(m => m.OwnerNotes).HasMaxLength(500).IsRequired(false);
        builder.Property(m => m.SubmittedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(m => m.UpdatedAt).IsRequired(false);
        builder.Property(m => m.ResolvedAt).IsRequired(false);

        builder.HasOne(m => m.Lease)
            .WithMany(l => l.MaintenanceRequests)
            .HasForeignKey(m => m.LeaseId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Maintenance_Title", "LEN(TRIM([Title])) > 0");
            t.HasCheckConstraint("CK_Maintenance_Description", "LEN(TRIM([Description])) > 0");
            t.HasCheckConstraint("CK_Maintenance_Priority",
                "[Priority] IN ('Low', 'Medium', 'High')");
            t.HasCheckConstraint("CK_Maintenance_Status",
                "[Status] IN ('Open', 'In Progress', 'Resolved')");
            t.HasCheckConstraint("CK_Maintenance_ResolvedAt",
                "([Status] = 'Resolved' AND [ResolvedAt] IS NOT NULL) OR " +
                "([Status] <> 'Resolved' AND [ResolvedAt] IS NULL)");
        });
    }
}
