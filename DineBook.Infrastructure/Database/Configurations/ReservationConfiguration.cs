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
            builder.Property(x => x.SpecialRequests).HasMaxLength(200).IsRequired();
            builder.Property(x => x.CreatedBy).IsRequired();
            builder.Property(x => x.UpdatedBy).IsRequired();
            builder.Property(x => x.ClientRequestId).HasMaxLength(64);

            // One account cannot save two bookings for the same attempt (see ReservationService.BookAsync)
            builder.HasIndex(x => new { x.ApplicationUserId, x.ClientRequestId })
                .IsUnique()
                .HasFilter("[ClientRequestId] IS NOT NULL")
                .HasDatabaseName("UX_Reservation_User_ClientRequest");

            // Timing limits fixed when the booking is made (see Reservation)
            builder.Property(x => x.ChangeCutoffHours).IsRequired().HasDefaultValue(2);
            builder.Property(x => x.DepositWindowMinutes).IsRequired().HasDefaultValue(30);
            builder.Property(x => x.MaxDepositRetries).IsRequired().HasDefaultValue(2);
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
            builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            builder.Property(x => x.DepositAmount).HasPrecision(18, 2).IsRequired();
            builder.Property(x => x.CancellationCharge).HasPrecision(18, 2).IsRequired();
            builder.Property(x => x.MinimumFoodOrder).HasPrecision(18, 2).IsRequired();

            // Many bookings belong to one restaurant
            builder.HasOne(x => x.Restaurant)
                .WithMany(r => r.Reservations)
                .HasForeignKey(x => x.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);

            // The guest is a customer account. Name, phone and email are read from it.
            builder.HasOne(x => x.Customer)
               .WithMany(c => c.Reservations)
               .HasForeignKey(x => x.ApplicationUserId)
               .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Table)
                .WithMany(t => t.Reservations)
                .HasForeignKey(x => x.TableId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Navigation(nameof(Reservation.FoodOrders)).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(nameof(Reservation.HeldTables)).UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(x => new { x.RestaurantId, x.StartsAt });

            // One customer's bookings (CustomerService, used by My dining)
            builder.HasIndex(x => x.ApplicationUserId);

            // Computed from other columns, not stored
            builder.Ignore(x => x.EndsAt);
            builder.Ignore(x => x.HeldTableIds);
            builder.Ignore(x => x.CustomerName);
            builder.Ignore(x => x.CustomerPhone);
            builder.Ignore(x => x.CustomerEmail);
        }
    }
}
