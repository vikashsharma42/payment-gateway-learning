using DineBook.Domain.Entities;
using DineBook.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class OrderItemsConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable(nameof(OrderItem));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.OwnsOne(x => x.UnitPrice, a => ValueObjectMappings.MapMoney(a));

            builder.OwnsMany<OrderItemOption>("_selectedOptions", o =>
            {
                o.ToTable("OrderItemSelectedOption");
                o.WithOwner().HasForeignKey("OrderItemId");
                o.Property<long>("Id");
                o.HasKey("Id");
                o.Property(x => x.Name).HasMaxLength(50).IsRequired();
                o.OwnsOne(x => x.Price, a => ValueObjectMappings.MapMoney(a));
            });
        }
    }
}
