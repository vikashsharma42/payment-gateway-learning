using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
    {
        public void Configure(EntityTypeBuilder<Restaurant> builder)
        {
            builder.ToTable(nameof(Restaurant));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
            builder.Property(x => x.SystemAccessFee).HasPrecision(18, 2);

            builder.Property(x => x.Cuisines).HasMaxLength(300).IsRequired();
            builder.Property(x => x.Amenities).HasMaxLength(500).IsRequired();
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // Restaurant web address is unique
            builder.HasIndex(x => x.Slug).IsUnique();
        }
    }
}
