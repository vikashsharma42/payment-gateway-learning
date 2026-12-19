using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class MenuModifierOptionConfiguration : IEntityTypeConfiguration<MenuModifierOption>
    {
        public void Configure(EntityTypeBuilder<MenuModifierOption> builder)
        {
            builder.ToTable(nameof(MenuModifierOption));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.OwnsOne(x => x.Price, a => ValueObjectMappings.MapMoney(a));
            builder.HasIndex(x => new { x.MenuModifierGroupId, x.Name }).IsUnique();
        }
    }
}
