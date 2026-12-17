using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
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
                v => v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                      .Select(x => Enum.Parse<Cuisine>(x.Trim()))
                      .ToList());
            builder.Property(e => e.Amenity)
            .HasColumnName("Amenity")
            .HasMaxLength(255)
            .HasConversion(
                v => string.Join(',', v.Select(x => x.ToString())),
                v => v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                      .Select(x => Enum.Parse<Amenity>(x.Trim()))
                      .ToList());
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            // Restaurant web address is unique
            builder.HasIndex(x => x.Slug).IsUnique();
        }
    }
}
