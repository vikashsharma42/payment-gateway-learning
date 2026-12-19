using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Helpers
{
    public sealed record TableSizeOption(int Seats, decimal MinimumFoodOrder);

    public sealed record DepositRuleOption(
        ReservationKind Kind,
        int MinGuests,
        int MaxGuests,
        decimal BaseAmount,
        decimal AdvancePercent,
        decimal CancellationPercent);

    public sealed record DepositQuote(decimal Advance, decimal CancellationCharge)
    {
        public static readonly DepositQuote None = new(0m, 0m);

        public bool RequiresAdvance => Advance > 0m;
    }

    public sealed class LocationBookingPolicy
    {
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

                var fromKind = KindFor(rule.MinGuests, maxGuestsPerBooking, familyPartyMinGuests);
                var toKind = KindFor(rule.MaxGuests, maxGuestsPerBooking, familyPartyMinGuests);
                DomainValidation<bool>.Ensure(fromKind == rule.Kind && toKind == rule.Kind)
                    .IsTrue($"The {rule.Kind} deposit band {rule.MinGuests} to {rule.MaxGuests} guests is outside that party type.");
            }

            foreach (var group in rules.GroupBy(r => r.Kind))
            {
                var ordered = group.OrderBy(r => r.MinGuests).ToList();
                for (var i = 1; i < ordered.Count; i++)
                {
                    DomainValidation<bool>.Ensure(ordered[i].MinGuests > ordered[i - 1].MaxGuests)
                        .IsTrue($"The {group.Key} deposit bands overlap.");
                }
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

        public int MaxGuestsPerBooking { get; }

        public int FamilyPartyMinGuests { get; }

        public int MaxPartyGuests { get; }

        public int PrivateDiningMinSeats { get; }

        public int PrivateDiningMaxSeats { get; }

        public int MaxCombinedTables { get; }

        public decimal PrivateDiningMinimumFoodOrder { get; }

        public int ChangeCutoffHours { get; }

        public int DepositWindowMinutes { get; }

        public int MaxDepositRetries { get; }

        public IReadOnlyList<TableSizeOption> TableSizes => _tableSizes.AsReadOnly();

        public IReadOnlyList<DepositRuleOption> DepositRules => _depositRules.AsReadOnly();

        public string TableRule =>
            $"Tables at this location seat {string.Join(", ", _tableSizes.Select(s => s.Seats))}. A private dining room seats {PrivateDiningMinSeats} to {PrivateDiningMaxSeats}.";

        private readonly List<TableSizeOption> _tableSizes;

        private readonly List<DepositRuleOption> _depositRules;

        public ReservationKind KindFor(int guests) => KindFor(guests, MaxGuestsPerBooking, FamilyPartyMinGuests);

        public DepositQuote DepositFor(int guests)
        {
            var kind = KindFor(guests);
            var rule = _depositRules.FirstOrDefault(r => r.Kind == kind && guests >= r.MinGuests && guests <= r.MaxGuests);
            if (rule is null)
            {
                return DepositQuote.None;
            }

            var advance = Math.Round(rule.BaseAmount * rule.AdvancePercent / 100m, 2, MidpointRounding.AwayFromZero);
            var charge = Math.Round(advance * rule.CancellationPercent / 100m, 2, MidpointRounding.AwayFromZero);
            return new DepositQuote(advance, charge);
        }

        public void EnsureGuests(int guests) =>
            DomainValidation<int>.Ensure(guests).IsBetween(1, MaxPartyGuests, $"Please choose between 1 and {MaxPartyGuests} guests for your party.");

        public decimal MinimumFoodOrderFor(IEnumerable<Table> tables, int guests)
        {
            var held = tables?.ToList() ?? new List<Table>();
            DomainValidation<int>.Ensure(held.Count).IsGreaterThan(0, "A booking needs at least one table.");

            var total = 0m;
            foreach (var table in held)
            {
                if (table.IsPrivateDining)
                {
                    total += PrivateDiningMinimumFoodOrder * guests;
                    continue;
                }

                var size = _tableSizes.FirstOrDefault(s => s.Seats == table.Capacity)
                    ?? throw new DomainException($"This location has no minimum food order for a {table.Capacity}-seat table. The restaurant must set it.");
                total += size.MinimumFoodOrder;
            }

            return total;
        }

        public bool AllowsTable(bool isPrivateDining, int seats) =>
            isPrivateDining
                ? seats >= PrivateDiningMinSeats && seats <= PrivateDiningMaxSeats
                : _tableSizes.Any(s => s.Seats == seats);

        public void EnsureOnlineGuests(int guests) =>
            DomainValidation<int>.Ensure(guests).IsBetween(1, MaxGuestsPerBooking, $"Please choose between 1 and {MaxGuestsPerBooking} guests for your party.");

        private static ReservationKind KindFor(int guests, int maxGuestsPerBooking, int familyPartyMinGuests) =>
            guests <= maxGuestsPerBooking ? ReservationKind.Standard
            : guests >= familyPartyMinGuests ? ReservationKind.FamilyParty
            : ReservationKind.LargeParty;
    }
}