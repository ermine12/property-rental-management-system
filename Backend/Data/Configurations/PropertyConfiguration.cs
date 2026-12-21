using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.HasKey(p => p.PropertyId);

        builder.Property(p => p.PropertyName).IsRequired().HasMaxLength(120);
        builder.Property(p => p.City).IsRequired().HasMaxLength(80);
        builder.Property(p => p.SubCity).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Address).IsRequired().HasMaxLength(250);
        builder.Property(p => p.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(p => p.CreatedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(p => p.UpdatedAt).IsRequired(false);

        builder.HasOne(p => p.Owner)
            .WithMany(u => u.Properties)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Properties_PropertyName", "LEN(TRIM([PropertyName])) > 0");
            t.HasCheckConstraint("CK_Properties_City", "LEN(TRIM([City])) > 0");
            t.HasCheckConstraint("CK_Properties_SubCity", "LEN(TRIM([SubCity])) > 0");
            t.HasCheckConstraint("CK_Properties_Address", "LEN(TRIM([Address])) > 0");
        });
    }
}
