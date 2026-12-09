using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // The booking settings of one location (one row in LocationSetting, one-to-one with Location).
    // Every limit is a typed column. Table sizes and deposit rules are child rows (LocationTableSize, LocationDepositRule).
    // Saved through Location.ApplyBookingPolicy, which only accepts a LocationBookingPolicy (already checked).
    public class LocationSetting : Entity
    {
        private readonly List<LocationTableSize> _tableSizes = [];
        private readonly List<LocationDepositRule> _depositRules = [];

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

        // Least food per food order at a private dining room
        public decimal PrivateDiningMinimumFoodOrder { get; private set; }

        public int ChangeCutoffHours { get; private set; }

        public int DepositWindowMinutes { get; private set; }

        public int MaxDepositRetries { get; private set; }

        public virtual Location Location { get; private set; }

        public virtual IReadOnlyCollection<LocationTableSize> TableSizes => _tableSizes.AsReadOnly();

        public virtual IReadOnlyCollection<LocationDepositRule> DepositRules => _depositRules.AsReadOnly();

        // Replaces every value. The table sizes and deposit rules are replaced as a whole.
        internal void Apply(LocationBookingPolicy policy)
        {
            MaxGuestsPerBooking = policy.MaxGuestsPerBooking;
            FamilyPartyMinGuests = policy.FamilyPartyMinGuests;
            MaxPartyGuests = policy.MaxPartyGuests;
            PrivateDiningMinSeats = policy.PrivateDiningMinSeats;
            PrivateDiningMaxSeats = policy.PrivateDiningMaxSeats;
            MaxCombinedTables = policy.MaxCombinedTables;
            PrivateDiningMinimumFoodOrder = policy.PrivateDiningMinimumFoodOrder;
            ChangeCutoffHours = policy.ChangeCutoffHours;
            DepositWindowMinutes = policy.DepositWindowMinutes;
            MaxDepositRetries = policy.MaxDepositRetries;

            _tableSizes.Clear();
            foreach (var size in policy.TableSizes)
                _tableSizes.Add(new LocationTableSize(size.Seats, size.MinimumFoodOrder));

            _depositRules.Clear();
            foreach (var rule in policy.DepositRules)
                _depositRules.Add(new LocationDepositRule(rule));
        }

        public LocationBookingPolicy ToPolicy() =>
            LocationBookingPolicy.Create(
                MaxGuestsPerBooking,
                FamilyPartyMinGuests,
                MaxPartyGuests,
                PrivateDiningMinSeats,
                PrivateDiningMaxSeats,
                MaxCombinedTables,
                PrivateDiningMinimumFoodOrder,
                _tableSizes.Select(t => new TableSizeOption(t.Seats, t.MinimumFoodOrder)),
                _depositRules.Select(r => new DepositRuleOption(r.Kind, r.MinGuests, r.MaxGuests, r.BaseAmount, r.AdvancePercent, r.CancellationPercent)),
                ChangeCutoffHours,
                DepositWindowMinutes,
                MaxDepositRetries);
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

    // The deposit rule of one reservation kind and guest band (LocationDepositRule). One row per band.
    // Advance = BaseAmount x AdvancePercent / 100. Cancellation charge = Advance x CancellationPercent / 100.
    public class LocationDepositRule : Entity
    {
        private LocationDepositRule()
        {
            // EF Core constructor
        }

        internal LocationDepositRule(DepositRuleOption rule)
        {
            DomainValidation<DepositRuleOption>.Ensure(rule).IsNotNull();
            Kind = rule.Kind;
            MinGuests = rule.MinGuests;
            MaxGuests = rule.MaxGuests;
            BaseAmount = rule.BaseAmount;
            AdvancePercent = rule.AdvancePercent;
            CancellationPercent = rule.CancellationPercent;
        }

        public long LocationSettingId { get; internal set; }

        public ReservationKind Kind { get; private set; }

        public int MinGuests { get; private set; }

        public int MaxGuests { get; private set; }

        // Minimum booking value the percentages are taken from
        public decimal BaseAmount { get; private set; }

        public decimal AdvancePercent { get; private set; }

        public decimal CancellationPercent { get; private set; }

        public virtual LocationSetting LocationSetting { get; private set; }
    }
}
