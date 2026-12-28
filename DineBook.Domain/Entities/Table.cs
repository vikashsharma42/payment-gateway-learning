using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;

namespace DineBook.Domain.Entities
{
    public class Table : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private Table()
        {
        }

        public Table(string label, int capacity, bool isPrivateDining = false)
        {
            ArgumentNullException.ThrowIfNull(label);
            DomainValidation<string>.Ensure(label).IsNotNullOrWhiteSpace().HasMaxLength(20);
            DomainValidation<int>.Ensure(capacity).IsGreaterThan(0);

            Label = label.Trim();
            Capacity = capacity;
            IsPrivateDining = isPrivateDining;
            Status = TableStatus.Available;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string Label { get; private set; }

        public int Capacity { get; private set; }

        public bool IsPrivateDining { get; private set; }

        public TableStatus Status { get; private set; }

        public bool IsActive => Status != TableStatus.OutOfService;

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; private set; }

        public virtual Location Location { get; private set; }

        private readonly List<Reservation> _reservations = [];
        public virtual IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

        private readonly List<ReservationTable> _reservationTables = [];
        public virtual IReadOnlyCollection<ReservationTable> ReservationTables => _reservationTables.AsReadOnly();

        public void ChangeCapacity(int capacity)
        {
            DomainValidation<int>.Ensure(capacity).IsGreaterThan(0);
            Capacity = capacity;
        }

        public void SetPrivateDining(bool isPrivateDining) => IsPrivateDining = isPrivateDining;

        public void Rename(string label)
        {
            ArgumentNullException.ThrowIfNull(label);
            DomainValidation<string>.Ensure(label).IsNotNullOrWhiteSpace().HasMaxLength(20);
            Label = label.Trim();
        }

        // Puts a table back in service. A table with guests seated at it cannot be changed.
        public void Activate()
        {
            DomainValidation<TableStatus>.Ensure(Status).IsNotEqualTo(TableStatus.Occupied);
            Status = TableStatus.Available;
        }

        // Takes a table out of service. A table with guests seated at it cannot be taken out.
        public void Deactivate()
        {
            DomainValidation<TableStatus>.Ensure(Status).IsNotEqualTo(TableStatus.Occupied);
            Status = TableStatus.OutOfService;
        }

        public void Occupy()
        {
            DomainValidation<TableStatus>.Ensure(Status).IsNotEqualTo(TableStatus.Available);
            DomainValidation<TableStatus>.Ensure(Status).IsNotEqualTo(TableStatus.OutOfService);
            Status = TableStatus.Occupied;
        }

        public void Release()
        {
            DomainValidation<TableStatus>.Ensure(Status).IsNotEqualTo(TableStatus.Available);
            DomainValidation<TableStatus>.Ensure(Status).IsNotEqualTo(TableStatus.OutOfService);
            Status = TableStatus.Available;
        }

        public void AddReservation(Reservation reservation)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();
            _reservations.Add(reservation);
        }

        public void AddReservationTable(ReservationTable reservationTable)
        {
            DomainValidation<ReservationTable>.Ensure(reservationTable).IsNotNull();
            _reservationTables.Add(reservationTable);
        }
    }
}
