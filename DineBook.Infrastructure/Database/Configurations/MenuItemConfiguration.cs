using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
    {
        public void Configure(EntityTypeBuilder<MenuItem> builder)
        {
            builder.ToTable(nameof(MenuItem));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.OwnsOne(x => x.Price, a => ValueObjectMappings.MapMoney(a));
            builder.Property(x => x.FoodType).HasConversion<string>().HasMaxLength(20).IsRequired();
            builder.HasIndex(x => new { x.LocationId, x.IsAvailable });

            // A dish's category must be in the same location as the dish
            builder.HasOne(x => x.MenuCategory).WithMany(c => c.MenuItems)
                .HasForeignKey(x => new { x.MenuCategoryId, x.LocationId })
                .HasPrincipalKey(c => new { c.Id, c.LocationId })
                .IsRequired(false);
        }
    }
}
