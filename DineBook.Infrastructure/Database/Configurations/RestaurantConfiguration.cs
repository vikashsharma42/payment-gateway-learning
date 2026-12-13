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
            builder.Property(x => x.Phone).HasMaxLength(15).IsRequired();
            builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
            builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
            builder.Property(x => x.OwnerName).IsRequired();
            builder.Property(x => x.CreatedBy).IsRequired();
            builder.Property(x => x.UpdatedBy).IsRequired();
            builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
            builder.Property(x => x.SystemAccessFee).HasPrecision(18, 2);
            builder.Property(x => x.OwnerName).HasMaxLength(150);
            builder.Property(x => x.Cuisines).HasMaxLength(300).IsRequired();
            builder.Property(x => x.Amenities).HasMaxLength(500).IsRequired();
            builder.Property(x => x.PaymentMethods).HasMaxLength(200).IsRequired();
            builder.Property(x => x.CashfreeSandboxAppId).HasMaxLength(100).IsRequired();
            builder.Property(x => x.CashfreeSandboxSecretKeyEncrypted).HasMaxLength(500).IsRequired();
            builder.Property(x => x.CashfreeProductionAppId).HasMaxLength(100).IsRequired();
            builder.Property(x => x.CashfreeProductionSecretKeyEncrypted).HasMaxLength(500).IsRequired();
            builder.Property(x => x.CashfreeEnvironment).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // Restaurant web address is unique
            builder.HasIndex(x => x.Slug).IsUnique();

            // The relations themselves are defined on the dependent side (Location, Table, MenuCategory, MenuItem, Reservation, Orders)
            builder.Navigation(nameof(Restaurant.Locations)).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(nameof(Restaurant.Tables)).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(nameof(Restaurant.MenuItems)).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(nameof(Restaurant.MenuCategories)).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(nameof(Restaurant.Reservations)).UsePropertyAccessMode(PropertyAccessMode.Field);

            // Computed from Status and the location list, not stored
            builder.Ignore(x => x.IsActive);
            builder.Ignore(x => x.ActiveLocations);
        }
    }
}
