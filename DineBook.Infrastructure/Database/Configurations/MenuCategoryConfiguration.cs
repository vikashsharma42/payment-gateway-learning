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
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // A category name is unique within its menu, so each menu can have its own Starters
            builder.HasIndex(x => new { x.MenuId, x.Name }).IsUnique().HasFilter("[MenuId] IS NOT NULL");

            // The menu and the category must belong to the same location
            builder.HasAlternateKey(x => new { x.Id, x.LocationId });
            builder.HasOne(x => x.Menu).WithMany(m => m.Categories)
                .HasForeignKey(x => new { x.MenuId, x.LocationId })
                .HasPrincipalKey(m => new { m.Id, m.LocationId })
                .IsRequired(false);
        }
    }
}
