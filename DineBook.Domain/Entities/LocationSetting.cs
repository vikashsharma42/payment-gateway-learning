using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Helpers;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;

using DineBook.Domain.Helpers;

namespace DineBook.Domain.Entities
{
    public class LocationSetting : Entity, IAuditableEntity
    {
        private LocationSetting()
        {
        }

        public LocationSetting(
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            decimal privateDiningMinimumFoodOrder,
            int changeCutoffHours,
            int depositWindowMinutes,
            int maxDepositRetries)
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

            MaxGuestsPerBooking = maxGuestsPerBooking;
            FamilyPartyMinGuests = familyPartyMinGuests;
            MaxPartyGuests = maxPartyGuests;
            PrivateDiningMinSeats = privateDiningMinSeats;
            PrivateDiningMaxSeats = privateDiningMaxSeats;
            MaxCombinedTables = maxCombinedTables;
            PrivateDiningMinimumFoodOrder = privateDiningMinimumFoodOrder;
            ChangeCutoffHours = changeCutoffHours;
            DepositWindowMinutes = depositWindowMinutes;
            MaxDepositRetries = maxDepositRetries;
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

        public void AddLocationTableSize(LocationTableSize locationTableSize)
        {
            _tableSizes.Add(locationTableSize);
        }

        public void AddLocationDepositRule(LocationDepositRule locationDepositRule)
        {
            _depositRules.Add(locationDepositRule);
        }

        // Replaces the limits, table sizes and deposit rules with the given policy's values
        public void ApplyBookingPolicy(LocationBookingPolicy policy)
        {
            ArgumentNullException.ThrowIfNull(policy);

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
    }

    public class LocationTableSize : Entity, IAuditableEntity
    {
        private LocationTableSize()
        {
        }

        internal LocationTableSize(int seats, decimal minimumFoodOrder)
        {
            DomainValidation<int>.Ensure(seats).IsGreaterThan(0, "Table sizes must be at least 1 guest.");
            DomainValidation<decimal>.Ensure(minimumFoodOrder).IsGreaterThanOrEqualTo(0m);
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

        public virtual LocationSetting LocationSetting { get; private set; }
    }
}
