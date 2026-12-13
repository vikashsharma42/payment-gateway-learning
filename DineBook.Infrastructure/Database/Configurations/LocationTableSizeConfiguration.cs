using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class LocationTableSizeConfiguration : IEntityTypeConfiguration<LocationTableSize>
    {
        public void Configure(EntityTypeBuilder<LocationTableSize> builder)
        {
            builder.ToTable(nameof(LocationTableSize));
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(x => x.Seats).IsRequired();
            builder.Property(x => x.MinimumFoodOrder).HasPrecision(18, 2).IsRequired();

            // A size is listed once per location
            builder.HasIndex(x => new { x.LocationSettingId, x.Seats }).IsUnique();
        }
    }
}
