using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // The booking limits of one location, built from its LocationSetting rows. A pure value: no database access.
    // Created only through Create, which checks that the limits fit together.
    public sealed class LocationBookingPolicy
    {
        private readonly List<int> _tableSizes;

        private LocationBookingPolicy(
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            List<int> tableSizes)
        {
            MaxGuestsPerBooking = maxGuestsPerBooking;
            FamilyPartyMinGuests = familyPartyMinGuests;
            MaxPartyGuests = maxPartyGuests;
            PrivateDiningMinSeats = privateDiningMinSeats;
            PrivateDiningMaxSeats = privateDiningMaxSeats;
            MaxCombinedTables = maxCombinedTables;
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

        // Seat counts a standard table at this location may have
        public IReadOnlyList<int> TableSizes => _tableSizes.AsReadOnly();

        public static LocationBookingPolicy Create(
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            IEnumerable<int> tableSizes)
        {
            DomainValidation<int>.Ensure(maxGuestsPerBooking).IsGreaterThan(0, "The online party limit must be at least 1 guest.");
            DomainValidation<int>.Ensure(familyPartyMinGuests).IsGreaterThan(maxGuestsPerBooking, "The family party minimum must be above the online party limit.");
            DomainValidation<int>.Ensure(maxPartyGuests).IsGreaterThanOrEqualTo(familyPartyMinGuests, "The largest party must be at least the family party minimum.");
            DomainValidation<int>.Ensure(privateDiningMinSeats).IsGreaterThan(0, "A private dining room must seat at least 1 guest.");
            DomainValidation<int>.Ensure(privateDiningMaxSeats).IsGreaterThanOrEqualTo(privateDiningMinSeats, "The private dining maximum must be at least its minimum.");
            DomainValidation<int>.Ensure(maxCombinedTables).IsGreaterThan(0, "A party may combine at least 1 table.");

            var sizes = tableSizes?.ToList() ?? new List<int>();
            DomainValidation<int>.Ensure(sizes.Count).IsGreaterThan(0, "Add at least one table size.");
            DomainValidation<bool>.Ensure(sizes.Distinct().Count() == sizes.Count).IsTrue("Each table size can be listed only once.");

            foreach (var size in sizes)
                DomainValidation<int>.Ensure(size).IsGreaterThan(0, "Table sizes must be at least 1 guest.");

            return new LocationBookingPolicy(
                maxGuestsPerBooking,
                familyPartyMinGuests,
                maxPartyGuests,
                privateDiningMinSeats,
                privateDiningMaxSeats,
                maxCombinedTables,
                sizes.OrderBy(s => s).ToList());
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

        // A private dining room takes its own seat range. A standard table takes one of the listed sizes.
        public bool AllowsTable(bool isPrivateDining, int seats) =>
            isPrivateDining
                ? seats >= PrivateDiningMinSeats && seats <= PrivateDiningMaxSeats
                : _tableSizes.Contains(seats);

        public string TableRule =>
            $"Tables at this location seat {string.Join(", ", _tableSizes)}. A private dining room seats {PrivateDiningMinSeats} to {PrivateDiningMaxSeats}.";
    }
}
