using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Helpers;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{


    public class LocationDepositRule : Entity, IAuditableEntity
    {
        private LocationDepositRule()
        {
        }

        public LocationDepositRule(DepositRuleOption rule)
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
