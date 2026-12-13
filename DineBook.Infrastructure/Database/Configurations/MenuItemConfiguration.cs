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
            builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
            builder.Property(x => x.Category).HasMaxLength(50).IsRequired();
            builder.Property(x => x.ImageUrl).HasMaxLength(100).IsRequired();
            builder.Property(x => x.CreatedBy).IsRequired();
            builder.Property(x => x.UpdatedBy).IsRequired();

            // Price is a Money value object, stored as Price_Amount and Price_Currency
            builder.OwnsOne(x => x.Price, a => ValueObjectMappings.MapMoney(a));

            // Many dishes belong to one category. A category is never deleted while it has dishes.
            builder.HasOne(x => x.MenuCategory)
                .WithMany(c => c.MenuItems)
                .HasForeignKey(x => x.MenuCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Many dishes belong to one restaurant
            builder.HasOne(x => x.Restaurant)
                .WithMany(r => r.MenuItems)
                .HasForeignKey(x => x.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);

            // A dish is on one location's menu. Deleting a location is blocked while it has dishes.
            builder.HasOne(x => x.Location)
                .WithMany(l => l.MenuItems)
                .HasForeignKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Ignore(x => x.IsDeleted);
            builder.Ignore(x => x.DisplayCategory);

            builder.HasIndex(x => new { x.LocationId, x.IsAvailable });
        }
    }
}
