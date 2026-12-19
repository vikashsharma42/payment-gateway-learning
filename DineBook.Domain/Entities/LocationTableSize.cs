using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{


    public class LocationTableSize : Entity, IAuditableEntity
    {
        private LocationTableSize()
        {
        }

        public LocationTableSize(int seats, decimal minimumFoodOrder)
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
}