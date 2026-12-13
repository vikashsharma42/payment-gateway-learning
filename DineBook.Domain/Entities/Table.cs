using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{
    public class Table : Entity, IAuditableEntity
    {
        public Table(string label, int capacity, bool isPrivateDining = false)
        {
            DomainValidation<string>.Ensure(label).IsNotNullOrWhiteSpace().HasMaxLength(20);
            EnsureCapacity(capacity);

            Label = label.Trim();
            Capacity = capacity;
            IsPrivateDining = isPrivateDining;
            Location = string.Empty;
            Status = TableStatus.Available;
        }

        public long RestaurantId { get; internal set; }

        public long LocationId { get; internal set; }

        public string Label { get; private set; }

        public int Capacity { get; private set; }

        public bool IsPrivateDining { get; private set; }

        public string Location { get; private set; }

        public TableStatus Status { get; private set; }

        public bool IsDeleted { get; private set; }

        public DateTimeOffset? DeletedAt { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public bool IsActive => Status != TableStatus.OutOfService;

        public virtual Restaurant Restaurant { get; private set; }

        internal void AssignLocation(Location location)
        {
            LocationId = location.Id;
            Location = location.Name;
        }

        internal void SetLocationName(string name) => Location = name;

        internal void SetPrivateDining(bool value) => IsPrivateDining = value;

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
            {
                Status = TableStatus.Available;
            }
        }

        public void ChangeCapacity(int capacity)
        {
            EnsureCapacity(capacity);

            Capacity = capacity;
        }

        public void Rename(string label)
        {
            DomainValidation<string>.Ensure(label).IsNotNullOrWhiteSpace().HasMaxLength(20);

            Label = label.Trim();
        }

        public void Delete()
        {
            if (IsDeleted)
            {
                return;
            }

            IsDeleted = true;
            Status = TableStatus.OutOfService;
            DeletedAt = DateTimeOffset.UtcNow;
        }

        private static void EnsureCapacity(int capacity) =>
            DomainValidation<int>.Ensure(capacity).IsGreaterThan(0, "A table seats at least 1 guest.");
    }
}
