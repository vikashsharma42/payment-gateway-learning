using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.ToTable(nameof(ApplicationUser));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // ISO 3166-1 alpha-2 country code, for example IN
            builder.Property(x => x.CountryCode).HasConversion<string>().HasMaxLength(2).IsRequired();

            // Restaurant of this login. Null for admins. Named so EF uses the Restaurant navigation and does not add a second key (RestaurantId1).
            builder.HasOne(x => x.Restaurant)
                .WithMany()
                .HasForeignKey(x => x.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Roles of this login (one). Each role row references its login.
            builder.HasMany(x => x.Roles)
                .WithOne(r => r.ApplicationUser)
                .HasForeignKey(r => r.ApplicationUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Navigation(nameof(ApplicationUser.Roles))
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            // A customer's bookings. The booking's ApplicationUserId is the customer (defined once, here)
            builder.HasMany(x => x.Reservations)
                .WithOne(r => r.Customer)
                .HasForeignKey(r => r.ApplicationUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Navigation(nameof(ApplicationUser.Reservations))
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            // Emails are stored lower-case. One account per email within a restaurant, so the same
            // address can be used at two restaurants. Admins have no restaurant (NULL). SQL Server
            // treats NULLs as equal in a unique index, so admin emails stay unique across the platform.
            builder.HasIndex(x => new { x.RestaurantId, x.Email }).IsUnique();

            // Phone is unique per restaurant when present. Staff may have none.
            builder.HasIndex(x => new { x.RestaurantId, x.Phone })
                .IsUnique()
                .HasFilter("[Phone] IS NOT NULL");
        }
    }
}
