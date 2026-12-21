using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class UnitTypeConfiguration : IEntityTypeConfiguration<UnitType>
{
    public void Configure(EntityTypeBuilder<UnitType> builder)
    {
        builder.HasKey(u => u.UnitTypeId);

        builder.Property(u => u.TypeName)
            .IsRequired()
            .HasMaxLength(60);

        builder.HasIndex(u => u.TypeName)
            .IsUnique()
            .HasDatabaseName("UQ_UnitTypes_TypeName");

        builder.Property(u => u.Description)
            .HasMaxLength(250)
            .IsRequired(false);

        builder.Property(u => u.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_UnitTypes_TypeName", "LEN(TRIM([TypeName])) > 0");
        });
    }
}
