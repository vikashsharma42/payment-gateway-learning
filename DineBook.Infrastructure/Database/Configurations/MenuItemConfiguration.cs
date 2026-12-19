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
            builder.HasIndex(x => new { x.LocationId, x.IsAvailable });
        }
    }
}
