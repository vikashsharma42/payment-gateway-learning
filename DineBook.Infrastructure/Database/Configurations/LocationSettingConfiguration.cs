using System;
using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class LocationSettingConfiguration : IEntityTypeConfiguration<LocationSetting>
    {
        public void Configure(EntityTypeBuilder<LocationSetting> builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.ToTable(nameof(LocationSetting));
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(x => x.MaxGuestsPerBooking).IsRequired();
            builder.Property(x => x.FamilyPartyMinGuests).IsRequired();
            builder.Property(x => x.MaxPartyGuests).IsRequired();
            builder.Property(x => x.PrivateDiningMinSeats).IsRequired();
            builder.Property(x => x.PrivateDiningMaxSeats).IsRequired();
            builder.Property(x => x.MaxCombinedTables).IsRequired();
            builder.Property(x => x.PrivateDiningMinimumFoodOrder).HasPrecision(18, 2).IsRequired();
            builder.Property(x => x.ChangeCutoffHours).IsRequired().HasDefaultValue(2);
            builder.Property(x => x.DepositWindowMinutes).IsRequired().HasDefaultValue(30);
            builder.Property(x => x.MaxDepositRetries).IsRequired().HasDefaultValue(2);

            // One settings row per location
            builder.HasOne(x => x.Location)
                .WithMany(l => l.LocationSettings)
                .HasForeignKey<LocationSetting>(x => x.LocationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => x.LocationId).IsUnique();

            builder.HasMany(x => x.TableSizes)
                .WithOne(t => t.LocationSetting)
                .HasForeignKey(t => t.LocationSettingId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.DepositRules)
                .WithOne(r => r.LocationSetting)
                .HasForeignKey(r => r.LocationSettingId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(nameof(LocationSetting.TableSizes))
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.Navigation(nameof(LocationSetting.DepositRules))
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
