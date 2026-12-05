using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class LocationSettingConfiguration : IEntityTypeConfiguration<LocationSetting>
    {
        public void Configure(EntityTypeBuilder<LocationSetting> builder)
        {
            builder.ToTable(nameof(LocationSetting));

            builder.Property(x => x.Name).HasMaxLength(50).IsRequired();
            builder.Property(x => x.SettingValue).IsRequired();

            // Table sizes repeat per location, so one-row-per-name is enforced for every other setting only
            builder.HasIndex(x => new { x.LocationId, x.Name })
                .IsUnique()
                .HasFilter("[Name] <> N'TableSize'");

            builder.HasOne(x => x.Location)
                .WithMany(l => l.Settings)
                .HasForeignKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
