using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class ReservationTableConfiguration : IEntityTypeConfiguration<ReservationTable>
    {
        public void Configure(EntityTypeBuilder<ReservationTable> builder)
        {
            builder.ToTable(nameof(ReservationTable));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            // A table is held once by a booking
            builder.HasIndex(x => new { x.ReservationId, x.TableId }).IsUnique();

            // Overlap checks look bookings up by table
            builder.HasIndex(x => x.TableId);
        }
    }
}
