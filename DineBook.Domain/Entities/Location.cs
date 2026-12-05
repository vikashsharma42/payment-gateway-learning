using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class Location : Entity, IAuditableEntity
    {
        // Table sizes a new location offers for standard tables. The manager can change them per location.
        public const string DefaultTableCapacities = "1,2,4,6,8,10";

        // A location offers at most this many standard table sizes
        private const int MaxTableSizes = 10;

        private Location()
        {
            // EF Core constructor
        }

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
            TableCapacities = DefaultTableCapacities;
        }

        public long RestaurantId { get; internal set; }

        public string Name { get; private set; }

        public string Slug { get; private set; }

        public bool IsDefault { get; private set; }

        public Address Address { get; private set; }

        public string Phone { get; private set; }

        public bool IsActive { get; private set; }

        // Stored as "1,2,4,6,8,10": the seat counts a standard table at this location may have
        public string TableCapacities { get; private set; }

        // The sizes parsed from TableCapacities (not stored)
        public IReadOnlyList<int> AllowedTableCapacities =>
            TableCapacities.Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToList().AsReadOnly();

        public bool AllowsTableCapacity(int capacity) => AllowedTableCapacities.Contains(capacity);

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; set; }

        private readonly List<Table> _tables = [];
        public virtual IReadOnlyCollection<Table> Tables => _tables.AsReadOnly();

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

        // Replaces the standard table sizes. Sizes are kept in ascending order. The restaurant checks existing tables first.
        internal void SetTableCapacities(IEnumerable<int> sizes)
        {
            var list = sizes?.ToList() ?? new List<int>();
            DomainValidation<int>.Ensure(list.Count).IsBetween(1, MaxTableSizes, $"Choose between 1 and {MaxTableSizes} table sizes.");
            DomainValidation<bool>.Ensure(list.Distinct().Count() == list.Count).IsTrue("Each table size can be listed only once.");

            foreach (var size in list)
                DomainValidation<int>.Ensure(size).IsBetween(1, Table.MaxSeats, $"Table sizes must be between 1 and {Table.MaxSeats} guests.");

            TableCapacities = string.Join(",", list.OrderBy(s => s));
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
