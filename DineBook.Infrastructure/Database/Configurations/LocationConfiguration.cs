using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class LocationConfiguration : IEntityTypeConfiguration<Location>
    {
        public void Configure(EntityTypeBuilder<Location> builder)
        {
            builder.ToTable(nameof(Location));

            // A location's web address is unique within its restaurant, not globally
            builder.HasIndex(x => new { x.RestaurantId, x.Slug }).IsUnique();

            builder.OwnsOne(x => x.Address, a => ValueObjectMappings.MapAddress(a));

            // Standard table sizes, for example "1,2,4,6,8,10". The parsed list is computed, not stored.
            builder.Property(x => x.TableCapacities).HasMaxLength(100).IsRequired();
            builder.Ignore(x => x.AllowedTableCapacities);

            // Many locations belong to one restaurant. Deleting a restaurant removes its locations.
            builder.HasOne(x => x.Restaurant)
                 .WithMany(r => r.Locations)
                 .HasForeignKey(x => x.RestaurantId)
                 .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(nameof(Location.Tables))
              .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
