using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable(nameof(Payment));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(30).IsRequired();
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            builder.Property(x => x.FailureReason).HasConversion<string>().HasMaxLength(20);

            // Amount is a Money value object, stored as Amount_Amount and Amount_Currency
            builder.OwnsOne(x => x.Amount, a => ValueObjectMappings.MapMoney(a));
            builder.Property(x => x.AdvanceApplied).HasPrecision(18, 2);
            builder.Property(x => x.RefundedAmount).HasPrecision(18, 2);
            builder.Property(x => x.TransactionId).HasMaxLength(100);
            builder.Property(x => x.GatewayEnvironment).HasMaxLength(20);

            // Fast webhook/status lookup, and duplicate Cashfree orders are rejected by the database
            builder.HasIndex(x => x.GatewayOrderId).IsUnique();

            // Same idempotency key always maps to the same order. Filtered: old rows have no key.
            builder.HasIndex(x => x.IdempotencyKey)
                .IsUnique()
                .HasFilter("[IdempotencyKey] IS NOT NULL");

            // Payments of one food order, and of one booking's deposit (bill, advance and refund queries)
            builder.HasIndex(x => x.OrderId);
            builder.HasIndex(x => x.ReservationId);

            // The payment reconciliation sweep and the reaper look for old pending payments
            builder.HasIndex(x => new { x.Status, x.CreatedDateTime });
        }
    }
}
