using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class MenuModifierGroupConfiguration : IEntityTypeConfiguration<MenuModifierGroup>
    {
        public void Configure(EntityTypeBuilder<MenuModifierGroup> builder)
        {
            builder.ToTable(nameof(MenuModifierGroup));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.ToTable(t => t.HasCheckConstraint("CK_MenuModifierGroup_Selection", "MinSelect >= 0 AND MaxSelect >= MinSelect AND MaxSelect >= 1"));
            builder.HasIndex(x => new { x.MenuItemId, x.Name }).IsUnique();
        }
    }
}
