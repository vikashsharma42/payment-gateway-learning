using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class MenuCategoryConfiguration : IEntityTypeConfiguration<MenuCategory>
    {
        public void Configure(EntityTypeBuilder<MenuCategory> builder)
        {
            builder.ToTable(nameof(MenuCategory));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.CreatedBy).IsRequired();
            builder.Property(x => x.UpdatedBy).IsRequired();

            // Many categories belong to one restaurant. Deleting a restaurant removes its categories.
            builder.HasOne(x => x.Restaurant)
                .WithMany(r => r.MenuCategories)
                .HasForeignKey(x => x.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);

            // A category is on one location's menu. Deleting a location is blocked while it has menu categories.
            builder.HasOne(x => x.Location)
                .WithMany(l => l.MenuCategories)
                .HasForeignKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Names are unique within one location's menu
            builder.HasIndex(x => new { x.LocationId, x.Name }).IsUnique();

            builder.Navigation(nameof(MenuCategory.MenuItems)).UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
