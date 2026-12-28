using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class MenuConfiguration : IEntityTypeConfiguration<Menu>
    {
        public void Configure(EntityTypeBuilder<Menu> builder)
        {
            builder.ToTable(nameof(Menu));
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            // Lets a category point at its menu and its location together, so both always match
            builder.HasAlternateKey(x => new { x.Id, x.LocationId });

            builder.HasIndex(x => new { x.LocationId, x.Name }).IsUnique();
        }
    }
}
