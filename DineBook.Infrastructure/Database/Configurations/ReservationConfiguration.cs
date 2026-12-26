using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
    {
        public void Configure(EntityTypeBuilder<Reservation> builder)
        {
            builder.ToTable(nameof(Reservation));
            builder.Property<byte[]>("RowVersion").IsRowVersion();

            // One account cannot save two bookings for the same attempt (see ReservationService.BookAsync)
            builder.HasIndex(x => new { x.ApplicationUserId, x.ClientRequestId })
                .IsUnique()
                .HasFilter("[ClientRequestId] IS NOT NULL")
                .HasDatabaseName("UX_Reservation_User_ClientRequest");

            // Timing limits fixed when the booking is made (see Reservation)
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
            builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            builder.Property(x => x.DepositAmount).HasPrecision(18, 2).IsRequired();
            builder.Property(x => x.CancellationCharge).HasPrecision(18, 2).IsRequired();
            builder.Property(x => x.MinimumFoodOrder).HasPrecision(18, 2).IsRequired();
            builder.HasIndex(x => new { x.RestaurantId, x.StartsAt });

            // HeldTables is backed by _reservationTables. EF cannot find that field by convention, so without this it
            // reads the read-only getter and Include fails with "Collection is read-only".
            builder.Navigation(nameof(Reservation.HeldTables))
                .HasField("_reservationTables")
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            // One customer's bookings (CustomerService, used by My dining)
            builder.HasIndex(x => x.ApplicationUserId);

            // Computed from other columns, not stored
            builder.Ignore(x => x.EndsAt);
            builder.Ignore(x => x.HeldTableIds);
        }
    }
}