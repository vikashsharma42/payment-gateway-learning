using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;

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

            builder.Property(e => e.Cuisine)
            .HasColumnName("Cuisine")
            .HasMaxLength(255)
            .HasConversion(
                v => string.Join(',', v.Select(x => x.ToString())),
                v => ParseStored<Cuisine>(v))
            .Metadata.SetValueComparer(ListComparer<Cuisine>());
            builder.Property(e => e.Amenity)
            .HasColumnName("Amenity")
            .HasMaxLength(255)
            .HasConversion(
                v => string.Join(',', v.Select(x => x.ToString())),
                v => ParseStored<Amenity>(v))
            .Metadata.SetValueComparer(ListComparer<Amenity>());
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // Restaurant web address is unique
            builder.HasIndex(x => x.Slug).IsUnique();
        }

        // Compares list values by their elements, so EF notices when a cuisine or amenity is added or removed
        private static ValueComparer<IList<T>> ListComparer<T>() => new(
            (a, b) => a.SequenceEqual(b),
            v => v.Aggregate(0, (hash, x) => HashCode.Combine(hash, x.GetHashCode())),
            v => v.ToList());

        // A stored value that is no longer a known enum name is skipped, so one bad value does not stop the restaurant loading
        private static List<T> ParseStored<T>(string stored) where T : struct, Enum =>
            stored.Split(',', StringSplitOptions.RemoveEmptyEntries)
                  .Select(x => Enum.TryParse<T>(x.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) ? (T?)parsed : null)
                  .Where(x => x.HasValue)
                  .Select(x => x.Value)
                  .ToList();
    }
}
