using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class MenuItemAvailabilityConfiguration : IEntityTypeConfiguration<MenuItemAvailability>
    {
        public void Configure(EntityTypeBuilder<MenuItemAvailability> builder)
        {
            builder.ToTable(nameof(MenuItemAvailability));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.Day).HasConversion<string>().HasMaxLength(10).IsRequired();
            builder.ToTable(t => t.HasCheckConstraint("CK_MenuItemAvailability_Times", "StartTime < EndTime"));
            builder.HasIndex(x => new { x.MenuItemId, x.Day });
        }
    }
}
