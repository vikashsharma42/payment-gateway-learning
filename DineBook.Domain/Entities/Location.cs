using DineBook.Domain.Abstractions;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class Location : Entity, IAuditableEntity
    {
        private Location()
        {
            // EF Core constructor
        }

        // A new location has no booking settings. The manager saves them (ApplyBookingPolicy) before it takes bookings.
        public Location(string name, Address address, string phone)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace("Location name is required.").HasMaxLength(100);
            DomainValidation<Address>.Ensure(address).IsNotNull();
            DomainValidation<string>.Ensure(phone ?? string.Empty, nameof(phone)).HasMaxLength(15);

            Name = name.Trim();
            Slug = RestaurantSlug.FromName(Name);
            Address = address;
            Phone = (phone ?? string.Empty).Trim();
            IsActive = true;
        }

        public long RestaurantId { get; internal set; }

        public string Name { get; private set; }

        public string Slug { get; private set; }

        public bool IsDefault { get; private set; }

        public Address Address { get; private set; }

        public string Phone { get; private set; }

        public bool IsActive { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; set; }

        private readonly List<Table> _tables = [];
        public virtual IReadOnlyCollection<Table> Tables => _tables.AsReadOnly();

        // The booking settings of this location (one LocationSetting row). Null until the manager saves them.
        public virtual LocationSetting Setting { get; private set; }

        // The booking limits of this location. Throws when they have not been saved, so a booking never uses limits the manager did not set.
        public LocationBookingPolicy GetBookingPolicy() =>
            TryGetBookingPolicy()
            ?? throw new DomainException($"{Name} has no booking limits yet. Save its booking settings first.");

        // The booking limits, or null when they have not been saved
        public LocationBookingPolicy TryGetBookingPolicy() => Setting?.ToPolicy();

        public void Rename(string name)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace("Location name is required.").HasMaxLength(100);
            Name = name.Trim();

            // Tables copy the location name for display, so keep their copy in step
            foreach (var table in _tables)
                table.SetLocationName(Name);
        }

        public void UpdateContact(Address address, string phone)
        {
            DomainValidation<Address>.Ensure(address, nameof(address)).IsNotNull();
            var trimmedPhone = (phone ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(trimmedPhone, nameof(phone)).HasMaxLength(15);

            Address = address;
            Phone = trimmedPhone;
        }

        // Saves the booking limits, deposit, cancellation charge and table sizes. The restaurant checks the location's tables against them first.
        internal void ApplyBookingPolicy(LocationBookingPolicy policy)
        {
            DomainValidation<LocationBookingPolicy>.Ensure(policy).IsNotNull();

            if (Setting is null)
                Setting = new LocationSetting(policy);
            else
                Setting.Apply(policy);
        }

        internal void SetSlug(string slug)
        {
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The location URL is not valid.");
            Slug = slug;
        }

        internal void SetDefault(bool value) => IsDefault = value;

        internal void Activate() => IsActive = true;

        internal void Deactivate() => IsActive = false;

        // Called by Restaurant.AddTable, which has already checked the table's rules
        internal void AddTable(Table table)
        {
            DomainValidation<Table>.Ensure(table).IsNotNull();
            _tables.Add(table);
        }
    }
}
