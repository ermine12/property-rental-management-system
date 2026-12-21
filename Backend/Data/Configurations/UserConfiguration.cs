using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.UserId);

        builder.Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("UQ_Users_Email");

        builder.Property(u => u.PhoneNumber)
            .IsRequired()
            .HasMaxLength(25);

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(u => u.Role)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(u => u.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(u => u.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(u => u.UpdatedAt)
            .IsRequired(false);

        // CHECK constraints from the data dictionary
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Users_FullName", "LEN(TRIM([FullName])) > 0");
            t.HasCheckConstraint("CK_Users_PhoneNumber", "LEN(TRIM([PhoneNumber])) > 0");
            t.HasCheckConstraint("CK_Users_Role",
                "[Role] IN ('Administrator', 'Property Owner', 'Tenant')");
        });
    }
}
