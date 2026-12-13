using DineBook.Domain.Abstractions;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;

namespace DineBook.Domain.Entities
{
    public class Location : Entity, IAuditableEntity
    {
        private Location()
        {
        }

        public Location(string name, Address address, string phone, string email, string webAddress = null, LocationBookingPolicy bookingPolicy = null)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace("Location name is required.").HasMaxLength(100);
            DomainValidation<Address>.Ensure(address).IsNotNull();
            DomainValidation<string>.Ensure(phone ?? string.Empty, nameof(phone)).HasMaxLength(15);
            DomainValidation<string>.Ensure(email ?? string.Empty, nameof(email)).IsNotNullOrWhiteSpace("Location email is required.").HasMaxLength(254);

            Name = name.Trim();
            Slug = RestaurantSlug.FromName(Name);
            Address = address;
            Phone = (phone ?? string.Empty).Trim();
            Email = email.Trim();
            IsActive = true;

            var chosen = (webAddress ?? string.Empty).Trim().ToLowerInvariant();
            if (chosen.Length > 0)
            {
                DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(chosen)).IsTrue("The location web address is not valid.");
                Slug = chosen;
            }

            if (bookingPolicy is not null)
                ApplyBookingPolicy(bookingPolicy);
        }

        public long RestaurantId { get; internal set; }

        public string Name { get; private set; }

        public string Slug { get; private set; }

        public bool IsDefault { get; private set; }

        public Address Address { get; private set; }

        public string Phone { get; private set; }

        public string Email { get; private set; }

        public bool IsActive { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; set; }

        private readonly List<Table> _tables = [];
        public virtual IReadOnlyCollection<Table> Tables => _tables.AsReadOnly();

        private readonly List<MenuCategory> _menuCategories = [];
        public virtual IReadOnlyCollection<MenuCategory> MenuCategories => _menuCategories.AsReadOnly();

        private readonly List<MenuItem> _menuItems = [];
        public virtual IReadOnlyCollection<MenuItem> MenuItems => _menuItems.AsReadOnly();

        public virtual LocationSetting Setting { get; private set; }

        public LocationBookingPolicy GetBookingPolicy() =>
            TryGetBookingPolicy()
            ?? throw new DomainException($"{Name} has no booking limits yet. Save its booking settings first.");

        public LocationBookingPolicy TryGetBookingPolicy() => Setting?.ToPolicy();

        internal void ApplyBookingPolicy(LocationBookingPolicy policy)
        {
            DomainValidation<LocationBookingPolicy>.Ensure(policy).IsNotNull();

            if (Setting is null)
            {
                Setting = new LocationSetting(policy);
            }
            else
            {
                Setting.Apply(policy);
            }
        }

        internal void SetSlug(string slug)
        {
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The location URL is not valid.");

            Slug = slug;
        }

        internal void SetDefault(bool value) => IsDefault = value;

        internal void Activate() => IsActive = true;

        internal void Deactivate() => IsActive = false;

        public void AddTable(Table table)
        {
            DomainValidation<Table>.Ensure(table).IsNotNull();

            table.SetLocationName(Name);
            _tables.Add(table);
        }

        public void AddMenuCategory(MenuCategory menuCategory)
        {
            DomainValidation<MenuCategory>.Ensure(menuCategory).IsNotNull();

            _menuCategories.Add(menuCategory);
        }

        public void AddMenuItem(MenuItem menuItem)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();

            _menuItems.Add(menuItem);
        }

        public void Rename(string name)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace("Location name is required.").HasMaxLength(100);

            Name = name.Trim();

            foreach (var table in _tables)
            {
                table.SetLocationName(Name);
            }
        }

        public void UpdateContact(Address address, string phone, string email)
        {
            DomainValidation<Address>.Ensure(address, nameof(address)).IsNotNull();

            var trimmedPhone = (phone ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(trimmedPhone, nameof(phone)).HasMaxLength(15);

            var trimmedEmail = (email ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(trimmedEmail, nameof(email)).IsNotNullOrWhiteSpace("Location email is required.").HasMaxLength(254);

            Address = address;
            Phone = trimmedPhone;
            Email = trimmedEmail;
        }
    }
}
