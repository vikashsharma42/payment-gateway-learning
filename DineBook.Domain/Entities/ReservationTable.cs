using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;

namespace DineBook.Domain.Entities
{
    public class ReservationTable : Entity
    {
        private ReservationTable()
        {
        }

        internal ReservationTable(Table table)
        {
            DomainValidation<Table>.Ensure(table, nameof(table)).IsNotNull();

            TableId = table.Id;
        }

        public long ReservationId { get; internal set; }

        public long TableId { get; private set; }

        public virtual Reservation Reservation { get; private set; }

        public virtual Table Table { get; private set; }
    }
}
