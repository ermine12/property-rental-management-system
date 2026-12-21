using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class RentalUnitConfiguration : IEntityTypeConfiguration<RentalUnit>
{
    public void Configure(EntityTypeBuilder<RentalUnit> builder)
    {
        builder.HasKey(u => u.UnitId);

        builder.Property(u => u.UnitNumber).IsRequired().HasMaxLength(30);
        builder.Property(u => u.MonthlyRent).IsRequired().HasColumnType("DECIMAL(12,2)");
        builder.Property(u => u.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Vacant");
        builder.Property(u => u.CreatedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(u => u.UpdatedAt).IsRequired(false);

        // Composite unique index: unit number unique within property
        builder.HasIndex(u => new { u.PropertyId, u.UnitNumber })
            .IsUnique()
            .HasDatabaseName("UQ_RentalUnits_Prop_UnitNo");

        builder.HasOne(u => u.Property)
            .WithMany(p => p.RentalUnits)
            .HasForeignKey(u => u.PropertyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(u => u.UnitType)
            .WithMany(t => t.RentalUnits)
            .HasForeignKey(u => u.UnitTypeId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_RentalUnits_MonthlyRent", "[MonthlyRent] > 0");
            t.HasCheckConstraint("CK_RentalUnits_Bedrooms", "[Bedrooms] >= 0");
            t.HasCheckConstraint("CK_RentalUnits_Status",
                "[Status] IN ('Vacant', 'Occupied', 'Under Maintenance')");
        });
    }
}
