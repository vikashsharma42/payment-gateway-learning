using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class LocationDepositRuleConfiguration : IEntityTypeConfiguration<LocationDepositRule>
    {
        public void Configure(EntityTypeBuilder<LocationDepositRule> builder)
        {
            builder.ToTable(nameof(LocationDepositRule));
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            builder.Property(x => x.MinGuests).IsRequired();
            builder.Property(x => x.MaxGuests).IsRequired();
            builder.Property(x => x.BaseAmount).HasPrecision(18, 2).IsRequired();
            builder.Property(x => x.AdvancePercent).HasPrecision(5, 2).IsRequired();
            builder.Property(x => x.CancellationPercent).HasPrecision(5, 2).IsRequired();

            // One rule per kind and starting guest count at a location
            builder.HasIndex(x => new { x.LocationSettingId, x.Kind, x.MinGuests }).IsUnique();
        }
    }
}
