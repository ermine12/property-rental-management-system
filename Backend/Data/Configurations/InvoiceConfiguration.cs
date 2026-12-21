using Dwelio.API.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dwelio.API.Data.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.HasKey(i => i.InvoiceId);

        builder.Property(i => i.AmountDue).IsRequired().HasColumnType("DECIMAL(12,2)");
        builder.Property(i => i.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Unpaid");
        builder.Property(i => i.CreatedAt).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");

        // Optimistic concurrency
        builder.Property(i => i.RowVersion).IsRowVersion();

        // Composite unique: one invoice per (Lease, BillingYear, BillingMonth)
        builder.HasIndex(i => new { i.LeaseId, i.BillingYear, i.BillingMonth })
            .IsUnique()
            .HasDatabaseName("UQ_Invoices_Lease_Period");

        builder.HasOne(i => i.Lease)
            .WithMany(l => l.Invoices)
            .HasForeignKey(i => i.LeaseId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Invoices_AmountDue", "[AmountDue] > 0");
            t.HasCheckConstraint("CK_Invoices_BillingYear", "[BillingYear] >= 2000");
            t.HasCheckConstraint("CK_Invoices_BillingMonth", "[BillingMonth] BETWEEN 1 AND 12");
            t.HasCheckConstraint("CK_Invoices_Status",
                "[Status] IN ('Unpaid', 'Partially Paid', 'Paid')");
            t.HasCheckConstraint("CK_Invoices_DueDate_Period",
                "YEAR([DueDate]) = [BillingYear] AND MONTH([DueDate]) = [BillingMonth]");
        });
    }
}
