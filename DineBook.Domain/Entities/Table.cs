using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{
    // A table inside one location of a restaurant. Added through Restaurant.AddTable, which keeps labels unique per location.
    // Removal is a soft delete, so past bookings keep their table.
    // A standard table seats one of its location's table sizes (Location.AllowedTableCapacities). A private dining room
    // can seat any number up to MaxSeats, and is offered to family parties.
    public class Table : Entity, IAuditableEntity
    {
        // Largest party a single table or private room can seat. A family party can be up to this size.
        public const int MaxSeats = 40;

        public Table(string label, int capacity, bool isPrivateDining = false)
        {
            DomainValidation<string>.Ensure(label).IsNotNullOrWhiteSpace().HasMaxLength(20);
            DomainValidation<int>.Ensure(capacity).IsBetween(1, MaxSeats, $"Table capacity must be between 1 and {MaxSeats} guests.");

            Label = label.Trim();
            Capacity = capacity;
            IsPrivateDining = isPrivateDining;
            Location = string.Empty;
            Status = TableStatus.Available;
        }

        public long RestaurantId { get; internal set; }

        // The location this table is at. Set by Restaurant.AddTable.
        public long LocationId { get; internal set; }

        public string Label { get; private set; }

        public int Capacity { get; private set; }

        // True for a private dining room. Family parties are seated here first.
        public bool IsPrivateDining { get; private set; }

        // Name of the location this table is at. Set by Restaurant.AddTable.
        public string Location { get; private set; }

        public TableStatus Status { get; private set; }

        public bool IsDeleted { get; private set; }

        public DateTimeOffset? DeletedAt { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        // Tables that are out of service are not offered for new bookings
        public bool IsActive => Status != TableStatus.OutOfService;

        public virtual Restaurant Restaurant { get; private set; }

        // Called by Restaurant.AddTable only
        internal void AssignLocation(Location location)
        {
            LocationId = location.Id;
            Location = location.Name;
        }

        public void Activate()
        {
            DomainValidation<bool>.Ensure(IsDeleted).IsFalse("A removed table cannot be activated.");

            Status = TableStatus.Available;
        }

        public void Deactivate() => Status = TableStatus.OutOfService;

        public void Occupy()
        {
            DomainValidation<bool>.Ensure(IsActive).IsTrue("A table that is out of service cannot be occupied.");

            Status = TableStatus.Occupied;
        }

        public void Release()
        {
            if (Status == TableStatus.Occupied)
                Status = TableStatus.Available;
        }

        // The size rule for standard tables is checked by Restaurant.ChangeTableCapacity, which knows the location
        public void ChangeCapacity(int capacity)
        {
            DomainValidation<int>.Ensure(capacity).IsBetween(1, MaxSeats, $"Table capacity must be between 1 and {MaxSeats} guests.");
            Capacity = capacity;
        }

        // Called by Restaurant.SetTablePrivateDining, which checks the size rule first
        internal void SetPrivateDining(bool value) => IsPrivateDining = value;

        // Called by Location.Rename so the copied location name stays current
        internal void SetLocationName(string name) => Location = name;

        public void Rename(string label)
        {
            DomainValidation<string>.Ensure(label).IsNotNullOrWhiteSpace().HasMaxLength(20);

            Label = label.Trim();
        }

        public void Delete()
        {
            if (IsDeleted)
                return;

            IsDeleted = true;
            Status = TableStatus.OutOfService;
            DeletedAt = DateTimeOffset.UtcNow;
        }
    }
}
