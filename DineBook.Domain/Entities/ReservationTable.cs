using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{
    public class ReservationTable : Entity, IAuditableEntity
    {
        private ReservationTable()
        {
        }

        internal ReservationTable(Table table)
        {
            DomainValidation<Table>.Ensure(table, nameof(table)).IsNotNull();
        }

        public long ReservationId { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public long TableId { get; private set; }

        public virtual Reservation Reservation { get; private set; }

        public virtual Table Table { get; private set; }
    }
}
