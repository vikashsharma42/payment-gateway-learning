using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class TableConfiguration : IEntityTypeConfiguration<Table>
    {
        public void Configure(EntityTypeBuilder<Table> builder)
        {
            builder.ToTable(nameof(Table));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            builder.Ignore(x => x.IsActive);
            // Labels are unique within one location
            builder.HasIndex(x => new { x.LocationId, x.Label }).IsUnique();
        }
    }
}
