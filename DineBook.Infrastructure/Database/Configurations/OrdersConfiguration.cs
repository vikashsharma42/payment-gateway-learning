using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class OrdersConfiguration : IEntityTypeConfiguration<Orders>
    {
        public void Configure(EntityTypeBuilder<Orders> builder)
        {
            builder.ToTable(nameof(Orders));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // Order numbers are unique across all orders
            builder.HasIndex(x => x.OrderNo).IsUnique();

            // Customer-facing order id. Unique, and never the integer key.
            builder.Property(x => x.PublicId).IsRequired();
            builder.HasIndex(x => x.PublicId).IsUnique();

            // Orders of one booking (bill, checkout, customer and staff pages), and a restaurant's orders by time
            builder.HasIndex(x => x.ReservationId);
            builder.HasIndex(x => new { x.RestaurantId, x.CreatedDateTime });
            builder.Ignore(x => x.IsPaid);
        }
    }
}
