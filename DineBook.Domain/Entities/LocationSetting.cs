using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class LocationSetting : Entity, IAuditableEntity
    {
        private LocationSetting()
        {
        }

        internal LocationSetting(LocationBookingPolicy policy)
        {
            DomainValidation<LocationBookingPolicy>.Ensure(policy).IsNotNull();

            Apply(policy);
        }

        public long LocationId { get; private set; }

        public int MaxGuestsPerBooking { get; private set; }

        public int FamilyPartyMinGuests { get; private set; }

        public int MaxPartyGuests { get; private set; }

        public int PrivateDiningMinSeats { get; private set; }

        public int PrivateDiningMaxSeats { get; private set; }

        public int MaxCombinedTables { get; private set; }

        public decimal PrivateDiningMinimumFoodOrder { get; private set; }

        public int ChangeCutoffHours { get; private set; }

        public int DepositWindowMinutes { get; private set; }

        public int MaxDepositRetries { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Location Location { get; private set; }

        private readonly List<LocationTableSize> _tableSizes = [];
        public virtual IReadOnlyCollection<LocationTableSize> TableSizes => _tableSizes.AsReadOnly();

        private readonly List<LocationDepositRule> _depositRules = [];
        public virtual IReadOnlyCollection<LocationDepositRule> DepositRules => _depositRules.AsReadOnly();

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
            {
                _tableSizes.Add(new LocationTableSize(size.Seats, size.MinimumFoodOrder));
            }

            _depositRules.Clear();
            foreach (var rule in policy.DepositRules)
            {
                _depositRules.Add(new LocationDepositRule(rule));
            }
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

    public class LocationTableSize : Entity, IAuditableEntity
    {
        private LocationTableSize()
        {
        }

        internal LocationTableSize(int seats, decimal minimumFoodOrder)
        {
            DomainValidation<int>.Ensure(seats).IsGreaterThan(0, "Table sizes must be at least 1 guest.");
            DomainValidation<decimal>.Ensure(minimumFoodOrder).IsGreaterThanOrEqualTo(0m, "A minimum food order cannot be negative.");

            Seats = seats;
            MinimumFoodOrder = minimumFoodOrder;
        }

        public long LocationSettingId { get; private set; }

        public int Seats { get; private set; }

        public decimal MinimumFoodOrder { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual LocationSetting LocationSetting { get; private set; }
    }

    public class LocationDepositRule : Entity, IAuditableEntity
    {
        private LocationDepositRule()
        {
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

        public long LocationSettingId { get; private set; }

        public ReservationKind Kind { get; private set; }

        public int MinGuests { get; private set; }

        public int MaxGuests { get; private set; }

        public decimal BaseAmount { get; private set; }

        public decimal AdvancePercent { get; private set; }

        public decimal CancellationPercent { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Location Location { get; private set; }

        public virtual LocationSetting LocationSetting { get; private set; }
    }
}
