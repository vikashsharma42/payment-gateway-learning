using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // The booking settings of one location (one row in LocationSetting, one-to-one with Location).
    // Every limit, the booking advance and the cancellation charge are typed columns. Table sizes are child rows (LocationTableSize).
    // Saved through Location.ApplyBookingPolicy, which only accepts a LocationBookingPolicy (already checked).
    public class LocationSetting : Entity
    {
        private readonly List<LocationTableSize> _tableSizes = [];

        private LocationSetting()
        {
            // EF Core constructor
        }

        internal LocationSetting(LocationBookingPolicy policy)
        {
            DomainValidation<LocationBookingPolicy>.Ensure(policy).IsNotNull();
            Apply(policy);
        }

        public long LocationId { get; internal set; }

        public int MaxGuestsPerBooking { get; private set; }

        public int FamilyPartyMinGuests { get; private set; }

        public int MaxPartyGuests { get; private set; }

        public int PrivateDiningMinSeats { get; private set; }

        public int PrivateDiningMaxSeats { get; private set; }

        public int MaxCombinedTables { get; private set; }

        // Booking deposit in rupees. Zero means the location takes bookings without a deposit.
        public decimal AdvanceAmount { get; private set; }

        // Kept from the deposit when a booking is cancelled. The rest is refunded.
        public decimal CancellationCharge { get; private set; }

        // Least food per food order at a private dining room
        public decimal PrivateDiningMinimumFoodOrder { get; private set; }

        public virtual Location Location { get; private set; }

        public virtual IReadOnlyCollection<LocationTableSize> TableSizes => _tableSizes.AsReadOnly();

        // Replaces every value. The table sizes are replaced as a whole.
        internal void Apply(LocationBookingPolicy policy)
        {
            MaxGuestsPerBooking = policy.MaxGuestsPerBooking;
            FamilyPartyMinGuests = policy.FamilyPartyMinGuests;
            MaxPartyGuests = policy.MaxPartyGuests;
            PrivateDiningMinSeats = policy.PrivateDiningMinSeats;
            PrivateDiningMaxSeats = policy.PrivateDiningMaxSeats;
            MaxCombinedTables = policy.MaxCombinedTables;
            AdvanceAmount = policy.AdvanceAmount;
            CancellationCharge = policy.CancellationCharge;
            PrivateDiningMinimumFoodOrder = policy.PrivateDiningMinimumFoodOrder;

            _tableSizes.Clear();
            foreach (var size in policy.TableSizes)
                _tableSizes.Add(new LocationTableSize(size.Seats, size.MinimumFoodOrder));
        }

        public LocationBookingPolicy ToPolicy() =>
            LocationBookingPolicy.Create(
                MaxGuestsPerBooking,
                FamilyPartyMinGuests,
                MaxPartyGuests,
                PrivateDiningMinSeats,
                PrivateDiningMaxSeats,
                MaxCombinedTables,
                AdvanceAmount,
                CancellationCharge,
                PrivateDiningMinimumFoodOrder,
                _tableSizes.Select(t => new TableSizeOption(t.Seats, t.MinimumFoodOrder)));
    }

    // One seat count a standard table at a location may have (LocationTableSize). One row per size.
    public class LocationTableSize : Entity
    {
        private LocationTableSize()
        {
            // EF Core constructor
        }

        internal LocationTableSize(int seats, decimal minimumFoodOrder)
        {
            DomainValidation<int>.Ensure(seats).IsGreaterThan(0, "Table sizes must be at least 1 guest.");
            DomainValidation<decimal>.Ensure(minimumFoodOrder).IsGreaterThanOrEqualTo(0m, "A minimum food order cannot be negative.");
            Seats = seats;
            MinimumFoodOrder = minimumFoodOrder;
        }

        public long LocationSettingId { get; internal set; }

        public int Seats { get; private set; }

        // Least food per food order at a table of this size
        public decimal MinimumFoodOrder { get; private set; }

        public virtual LocationSetting LocationSetting { get; private set; }
    }
}
