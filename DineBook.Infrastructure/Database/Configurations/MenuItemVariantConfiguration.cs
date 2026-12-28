using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class MenuItemVariantConfiguration : IEntityTypeConfiguration<MenuItemVariant>
    {
        public void Configure(EntityTypeBuilder<MenuItemVariant> builder)
        {
            builder.ToTable(nameof(MenuItemVariant));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.OwnsOne(x => x.Price, a => ValueObjectMappings.MapMoney(a));
            builder.HasIndex(x => new { x.MenuItemId, x.Name }).IsUnique();
        }
    }
}
