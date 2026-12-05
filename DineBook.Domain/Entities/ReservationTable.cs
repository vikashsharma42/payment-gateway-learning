using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;

namespace DineBook.Domain.Entities
{
    // One table held by a booking. A standard booking holds one table; a party may hold several combined tables.
    // The booking's TableId is its first (main) table. Every held table, including the main one, has a row here.
    public class ReservationTable : Entity
    {
        // Required by EF Core
        private ReservationTable()
        {
        }

        // Called by Reservation.HoldTables only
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
