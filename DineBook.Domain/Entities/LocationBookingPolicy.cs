using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Validation;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // A standard table size at a location, and the least food a party at a table of that size must order (per food order)
    public sealed record TableSizeOption(int Seats, decimal MinimumFoodOrder);

    // The booking rules of one location, built from its LocationSetting. A pure value: no database access.
    // Created only through Create, which checks that the values fit together. Every limit, amount and rule the app uses comes from here.
    public sealed class LocationBookingPolicy
    {
        private readonly List<TableSizeOption> _tableSizes;

        private LocationBookingPolicy(
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            decimal advanceAmount,
            decimal cancellationCharge,
            decimal privateDiningMinimumFoodOrder,
            List<TableSizeOption> tableSizes)
        {
            MaxGuestsPerBooking = maxGuestsPerBooking;
            FamilyPartyMinGuests = familyPartyMinGuests;
            MaxPartyGuests = maxPartyGuests;
            PrivateDiningMinSeats = privateDiningMinSeats;
            PrivateDiningMaxSeats = privateDiningMaxSeats;
            MaxCombinedTables = maxCombinedTables;
            AdvanceAmount = advanceAmount;
            CancellationCharge = cancellationCharge;
            PrivateDiningMinimumFoodOrder = privateDiningMinimumFoodOrder;
            _tableSizes = tableSizes;
        }

        // Parties up to this many guests book straight away online
        public int MaxGuestsPerBooking { get; }

        // Parties from this many guests are family parties. Parties between the two limits are large parties.
        public int FamilyPartyMinGuests { get; }

        // The largest party the location takes
        public int MaxPartyGuests { get; }

        public int PrivateDiningMinSeats { get; }

        public int PrivateDiningMaxSeats { get; }

        // The most standard tables a large or family party may combine at this location
        public int MaxCombinedTables { get; }

        // Booking deposit in rupees. Zero means no deposit. Independent of the food minimums.
        public decimal AdvanceAmount { get; }

        // Kept from the deposit when a booking is cancelled. Independent of the food minimums.
        public decimal CancellationCharge { get; }

        // Least food per food order at a private dining room
        public decimal PrivateDiningMinimumFoodOrder { get; }

        // Standard table sizes, each with its least food per food order
        public IReadOnlyList<TableSizeOption> TableSizes => _tableSizes.AsReadOnly();

        public bool RequiresAdvance => AdvanceAmount > 0m;

        public static LocationBookingPolicy Create(
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            decimal advanceAmount,
            decimal cancellationCharge,
            decimal privateDiningMinimumFoodOrder,
            IEnumerable<TableSizeOption> tableSizes)
        {
            DomainValidation<int>.Ensure(maxGuestsPerBooking).IsGreaterThan(0, "The online party limit must be at least 1 guest.");
            DomainValidation<int>.Ensure(familyPartyMinGuests).IsGreaterThan(maxGuestsPerBooking, "The family party minimum must be above the online party limit.");
            DomainValidation<int>.Ensure(maxPartyGuests).IsGreaterThanOrEqualTo(familyPartyMinGuests, "The largest party must be at least the family party minimum.");
            DomainValidation<int>.Ensure(privateDiningMinSeats).IsGreaterThan(0, "A private dining room must seat at least 1 guest.");
            DomainValidation<int>.Ensure(privateDiningMaxSeats).IsGreaterThanOrEqualTo(privateDiningMinSeats, "The private dining maximum must be at least its minimum.");
            DomainValidation<int>.Ensure(maxCombinedTables).IsGreaterThan(0, "A party may combine at least 1 table.");
            DomainValidation<decimal>.Ensure(advanceAmount).IsGreaterThanOrEqualTo(0m, "The booking deposit cannot be negative.");
            DomainValidation<decimal>.Ensure(cancellationCharge).IsGreaterThanOrEqualTo(0m, "The cancellation charge cannot be negative.");
            DomainValidation<decimal>.Ensure(cancellationCharge).IsLessThanOrEqualTo(advanceAmount, "The cancellation charge cannot be more than the booking deposit.");
            DomainValidation<decimal>.Ensure(privateDiningMinimumFoodOrder).IsGreaterThanOrEqualTo(0m, "The private dining minimum food order cannot be negative.");

            var sizes = tableSizes?.ToList() ?? new List<TableSizeOption>();
            DomainValidation<int>.Ensure(sizes.Count).IsGreaterThan(0, "Add at least one table size.");
            DomainValidation<bool>.Ensure(sizes.Select(s => s.Seats).Distinct().Count() == sizes.Count).IsTrue("Each table size can be listed only once.");

            foreach (var size in sizes)
            {
                DomainValidation<int>.Ensure(size.Seats).IsGreaterThan(0, "Table sizes must be at least 1 guest.");
                DomainValidation<decimal>.Ensure(size.MinimumFoodOrder).IsGreaterThanOrEqualTo(0m, "A minimum food order cannot be negative.");
            }

            return new LocationBookingPolicy(
                maxGuestsPerBooking,
                familyPartyMinGuests,
                maxPartyGuests,
                privateDiningMinSeats,
                privateDiningMaxSeats,
                maxCombinedTables,
                advanceAmount,
                cancellationCharge,
                privateDiningMinimumFoodOrder,
                sizes.OrderBy(s => s.Seats).ToList());
        }

        public ReservationKind KindFor(int guests) =>
            guests <= MaxGuestsPerBooking ? ReservationKind.Standard
            : guests >= FamilyPartyMinGuests ? ReservationKind.FamilyParty
            : ReservationKind.LargeParty;

        public void EnsureGuests(int guests) =>
            DomainValidation<int>.Ensure(guests).IsBetween(1, MaxPartyGuests, $"Please choose between 1 and {MaxPartyGuests} guests for your party.");

        // Online bookings and online changes stop at the online limit
        public void EnsureOnlineGuests(int guests) =>
            DomainValidation<int>.Ensure(guests).IsBetween(1, MaxGuestsPerBooking, $"Please choose between 1 and {MaxGuestsPerBooking} guests for your party.");

        // The least food per food order for a booking at these tables. Each held table contributes its own minimum:
        // a private dining room its room amount, a standard table the amount of its size. Throws when a size has no amount.
        public decimal MinimumFoodOrderFor(IEnumerable<Table> tables)
        {
            var held = tables?.ToList() ?? new List<Table>();
            DomainValidation<int>.Ensure(held.Count).IsGreaterThan(0, "A booking needs at least one table.");

            var total = 0m;
            foreach (var table in held)
            {
                if (table.IsPrivateDining)
                {
                    total += PrivateDiningMinimumFoodOrder;
                    continue;
                }

                var size = _tableSizes.FirstOrDefault(s => s.Seats == table.Capacity)
                    ?? throw new DomainException($"This location has no minimum food order for a {table.Capacity}-seat table. The restaurant must set it.");
                total += size.MinimumFoodOrder;
            }

            return total;
        }

        // A private dining room takes its own seat range. A standard table takes one of the listed sizes.
        public bool AllowsTable(bool isPrivateDining, int seats) =>
            isPrivateDining
                ? seats >= PrivateDiningMinSeats && seats <= PrivateDiningMaxSeats
                : _tableSizes.Any(s => s.Seats == seats);

        public string TableRule =>
            $"Tables at this location seat {string.Join(", ", _tableSizes.Select(s => s.Seats))}. A private dining room seats {PrivateDiningMinSeats} to {PrivateDiningMaxSeats}.";
    }
}
