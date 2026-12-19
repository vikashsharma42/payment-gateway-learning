using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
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
            builder.Property(x => x.CreatedBy).IsRequired();
            builder.Property(x => x.UpdatedBy).IsRequired();
            builder.HasOne(x => x.MenuItem).WithMany(m => m.Availabilities).HasForeignKey(x => x.MenuItemId);
            builder.Property(x => x.Day).HasConversion<string>().HasMaxLength(10).IsRequired();
            builder.ToTable(t => t.HasCheckConstraint("CK_MenuItemAvailability_Times", "StartTime < EndTime"));
            builder.HasIndex(x => new { x.MenuItemId, x.Day });
        }
    }
}
