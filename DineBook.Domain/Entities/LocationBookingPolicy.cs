using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // A standard table size at a location, and the least food per food order a party at a table of that size must order
    public sealed record TableSizeOption(int Seats, decimal MinimumFoodOrder);

    // One deposit rule: for a reservation kind and a guest band, the booking base amount (the minimum booking value),
    // the advance percentage of that base, and the cancellation percentage of the advance.
    public sealed record DepositRuleOption(
        ReservationKind Kind,
        int MinGuests,
        int MaxGuests,
        decimal BaseAmount,
        decimal AdvancePercent,
        decimal CancellationPercent);

    // The amounts of one booking, calculated when the booking is made and saved on it
    public sealed record DepositQuote(decimal Advance, decimal CancellationCharge)
    {
        public static readonly DepositQuote None = new(0m, 0m);

        public bool RequiresAdvance => Advance > 0m;
    }

    // The booking rules of one location, built from its LocationSetting. A pure value: no database access.
    // Created only through Create, which checks that the values fit together. Every limit, amount and rule the app uses comes from here.
    public sealed class LocationBookingPolicy
    {
        private readonly List<TableSizeOption> _tableSizes;
        private readonly List<DepositRuleOption> _depositRules;

        private LocationBookingPolicy(
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            decimal privateDiningMinimumFoodOrder,
            List<TableSizeOption> tableSizes,
            List<DepositRuleOption> depositRules,
            int changeCutoffHours,
            int depositWindowMinutes,
            int maxDepositRetries)
        {
            ChangeCutoffHours = changeCutoffHours;
            DepositWindowMinutes = depositWindowMinutes;
            MaxDepositRetries = maxDepositRetries;
            MaxGuestsPerBooking = maxGuestsPerBooking;
            FamilyPartyMinGuests = familyPartyMinGuests;
            MaxPartyGuests = maxPartyGuests;
            PrivateDiningMinSeats = privateDiningMinSeats;
            PrivateDiningMaxSeats = privateDiningMaxSeats;
            MaxCombinedTables = maxCombinedTables;
            PrivateDiningMinimumFoodOrder = privateDiningMinimumFoodOrder;
            _tableSizes = tableSizes;
            _depositRules = depositRules;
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

        // Least food per food order at a private dining room
        public decimal PrivateDiningMinimumFoodOrder { get; }

        // Customers can change or cancel a booking until this many hours before it starts
        public int ChangeCutoffHours { get; }

        // A booking awaiting its deposit can be paid for this many minutes after it was made
        public int DepositWindowMinutes { get; }

        // A failed deposit can be tried again this many times
        public int MaxDepositRetries { get; }

        // Standard table sizes, each with its least food per food order
        public IReadOnlyList<TableSizeOption> TableSizes => _tableSizes.AsReadOnly();

        // Deposit rules per reservation kind and guest band
        public IReadOnlyList<DepositRuleOption> DepositRules => _depositRules.AsReadOnly();

        public static LocationBookingPolicy Create(
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            decimal privateDiningMinimumFoodOrder,
            IEnumerable<TableSizeOption> tableSizes,
            IEnumerable<DepositRuleOption> depositRules,
            int changeCutoffHours = 2,
            int depositWindowMinutes = 30,
            int maxDepositRetries = 2)
        {
            DomainValidation<int>.Ensure(maxGuestsPerBooking).IsGreaterThan(0, "The online party limit must be at least 1 guest.");
            DomainValidation<int>.Ensure(familyPartyMinGuests).IsGreaterThan(maxGuestsPerBooking, "The family party minimum must be above the online party limit.");
            DomainValidation<int>.Ensure(maxPartyGuests).IsGreaterThanOrEqualTo(familyPartyMinGuests, "The largest party must be at least the family party minimum.");
            DomainValidation<int>.Ensure(privateDiningMinSeats).IsGreaterThan(0, "A private dining room must seat at least 1 guest.");
            DomainValidation<int>.Ensure(privateDiningMaxSeats).IsGreaterThanOrEqualTo(privateDiningMinSeats, "The private dining maximum must be at least its minimum.");
            DomainValidation<int>.Ensure(maxCombinedTables).IsGreaterThan(0, "A party may combine at least 1 table.");
            DomainValidation<decimal>.Ensure(privateDiningMinimumFoodOrder).IsGreaterThanOrEqualTo(0m, "The private dining minimum food order cannot be negative.");
            DomainValidation<int>.Ensure(changeCutoffHours).IsGreaterThan(0, "The change cutoff must be at least 1 hour.");
            DomainValidation<int>.Ensure(depositWindowMinutes).IsGreaterThan(0, "The deposit window must be at least 1 minute.");
            DomainValidation<int>.Ensure(maxDepositRetries).IsGreaterThanOrEqualTo(0, "Deposit retries cannot be negative.");

            var sizes = tableSizes?.ToList() ?? new List<TableSizeOption>();
            DomainValidation<int>.Ensure(sizes.Count).IsGreaterThan(0, "Add at least one table size.");
            DomainValidation<bool>.Ensure(sizes.Select(s => s.Seats).Distinct().Count() == sizes.Count).IsTrue("Each table size can be listed only once.");

            foreach (var size in sizes)
            {
                DomainValidation<int>.Ensure(size.Seats).IsGreaterThan(0, "Table sizes must be at least 1 guest.");
                DomainValidation<decimal>.Ensure(size.MinimumFoodOrder).IsGreaterThanOrEqualTo(0m, "A minimum food order cannot be negative.");
            }

            var rules = depositRules?.ToList() ?? new List<DepositRuleOption>();
            foreach (var rule in rules)
            {
                DomainValidation<int>.Ensure(rule.MinGuests).IsGreaterThan(0, "A deposit rule starts at 1 guest or more.");
                DomainValidation<int>.Ensure(rule.MaxGuests).IsGreaterThanOrEqualTo(rule.MinGuests, "A deposit rule's most guests must be at least its fewest.");
                DomainValidation<decimal>.Ensure(rule.BaseAmount).IsGreaterThanOrEqualTo(0m, "The booking base amount cannot be negative.");
                DomainValidation<decimal>.Ensure(rule.AdvancePercent).IsBetween(0m, 100m, "The advance percentage must be between 0 and 100.");
                DomainValidation<decimal>.Ensure(rule.CancellationPercent).IsBetween(0m, 100m, "The cancellation percentage must be between 0 and 100.");

                // The band must sit inside the range of its own kind
                var fromKind = KindFor(rule.MinGuests, maxGuestsPerBooking, familyPartyMinGuests);
                var toKind = KindFor(rule.MaxGuests, maxGuestsPerBooking, familyPartyMinGuests);
                DomainValidation<bool>.Ensure(fromKind == rule.Kind && toKind == rule.Kind)
                    .IsTrue($"The {rule.Kind} deposit band {rule.MinGuests} to {rule.MaxGuests} guests is outside that party type.");
            }

            // Bands of one kind must not overlap, so each party size has one deposit
            foreach (var group in rules.GroupBy(r => r.Kind))
            {
                var ordered = group.OrderBy(r => r.MinGuests).ToList();
                for (var i = 1; i < ordered.Count; i++)
                    DomainValidation<bool>.Ensure(ordered[i].MinGuests > ordered[i - 1].MaxGuests)
                        .IsTrue($"The {group.Key} deposit bands overlap.");
            }

            return new LocationBookingPolicy(
                maxGuestsPerBooking,
                familyPartyMinGuests,
                maxPartyGuests,
                privateDiningMinSeats,
                privateDiningMaxSeats,
                maxCombinedTables,
                privateDiningMinimumFoodOrder,
                sizes.OrderBy(s => s.Seats).ToList(),
                rules.OrderBy(r => r.Kind).ThenBy(r => r.MinGuests).ToList(),
                changeCutoffHours,
                depositWindowMinutes,
                maxDepositRetries);
        }

        private static ReservationKind KindFor(int guests, int maxGuestsPerBooking, int familyPartyMinGuests) =>
            guests <= maxGuestsPerBooking ? ReservationKind.Standard
            : guests >= familyPartyMinGuests ? ReservationKind.FamilyParty
            : ReservationKind.LargeParty;

        public ReservationKind KindFor(int guests) => KindFor(guests, MaxGuestsPerBooking, FamilyPartyMinGuests);

        // The deposit and cancellation charge for a booking of this many guests. Zero when no rule covers the party.
        // Advance = BaseAmount x AdvancePercent / 100. Cancellation charge = Advance x CancellationPercent / 100. Rounded to paise.
        public DepositQuote DepositFor(int guests)
        {
            var kind = KindFor(guests);
            var rule = _depositRules.FirstOrDefault(r => r.Kind == kind && guests >= r.MinGuests && guests <= r.MaxGuests);
            if (rule is null)
                return DepositQuote.None;

            var advance = Math.Round(rule.BaseAmount * rule.AdvancePercent / 100m, 2, MidpointRounding.AwayFromZero);
            var charge = Math.Round(advance * rule.CancellationPercent / 100m, 2, MidpointRounding.AwayFromZero);
            return new DepositQuote(advance, charge);
        }

        public void EnsureGuests(int guests) =>
            DomainValidation<int>.Ensure(guests).IsBetween(1, MaxPartyGuests, $"Please choose between 1 and {MaxPartyGuests} guests for your party.");

        // Online bookings and online changes stop at the online limit
        public void EnsureOnlineGuests(int guests) =>
            DomainValidation<int>.Ensure(guests).IsBetween(1, MaxGuestsPerBooking, $"Please choose between 1 and {MaxGuestsPerBooking} guests for your party.");

        // The least food per food order for a booking at these tables. Each held table contributes its own minimum:
        // a private dining room its room amount, a standard table the amount of its size. Throws when a size has no amount.
        public decimal MinimumFoodOrderFor(IEnumerable<Table> tables, int guests)
        {
            var held = tables?.ToList() ?? new List<Table>();
            DomainValidation<int>.Ensure(held.Count).IsGreaterThan(0, "A booking needs at least one table.");

            var total = 0m;
            foreach (var table in held)
            {
                if (table.IsPrivateDining)
                {
                    // The private dining minimum is per guest, so a larger family party orders for its size
                    total += PrivateDiningMinimumFoodOrder * guests;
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
