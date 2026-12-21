using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(p => p.PaymentId);

        builder.Property(p => p.Amount).IsRequired().HasColumnType("DECIMAL(12,2)");
        builder.Property(p => p.PaymentMethod).IsRequired().HasMaxLength(20);
        builder.Property(p => p.ReferenceNumber).HasMaxLength(100).IsRequired(false);
        builder.Property(p => p.RecordedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(p => p.Invoice)
            .WithMany(i => i.Payments)
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(p => p.RecordedBy)
            .WithMany(u => u.Payments)
            .HasForeignKey(p => p.RecordedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
            t.HasCheckConstraint("CK_Payments_PaymentMethod",
                "[PaymentMethod] IN ('Cash', 'Bank Transfer', 'Mobile Money')");
        });
    }
}
