using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class Location : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private Location()
        {
        }

        public Location(string name, string phone, string email)
        {
            ArgumentNullException.ThrowIfNull(name);
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace("Location name is required.").HasMaxLength(100);
            DomainValidation<string>.Ensure(phone ?? string.Empty, nameof(phone)).HasMaxLength(15);
            DomainValidation<string>.Ensure(email ?? string.Empty, nameof(email)).IsNotNullOrWhiteSpace("Location email is required.").HasMaxLength(254);

            Name = name.Trim();
            Slug = RestaurantSlug.FromName(Name);
            Phone = (phone ?? string.Empty).Trim();
            Email = email.Trim();
            Status = Status.Active;
        }

        public long RestaurantId { get; private set; }

        public string Name { get; private set; }

        public string Slug { get; private set; }

        public bool IsDefault { get; private set; }

        public string Phone { get; private set; }

        public string Email { get; private set; }

        public Status Status { get; private set; }

        public Address Address { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; private set; }

        private readonly List<LocationSetting> _locationSettings = [];
        public virtual IReadOnlyCollection<LocationSetting> LocationSettings => _locationSettings.AsReadOnly();

        private readonly List<Table> _tables = [];
        public virtual IReadOnlyCollection<Table> Tables => _tables.AsReadOnly();

        private readonly List<Menu> _menus = [];
        public virtual IReadOnlyCollection<Menu> Menus => _menus.AsReadOnly();

        private readonly List<MenuCategory> _menuCategories = [];
        public virtual IReadOnlyCollection<MenuCategory> MenuCategories => _menuCategories.AsReadOnly();

        private readonly List<MenuItem> _menuItems = [];
        public virtual IReadOnlyCollection<MenuItem> MenuItems => _menuItems.AsReadOnly();

        // The web address is generated from the name; the application makes it unique within the restaurant
        public void UseSlug(string slug)
        {
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The location web address is not valid.");
            Slug = slug;
        }

        public void Update(string name, string phone, string email)
        {
            ArgumentNullException.ThrowIfNull(name);
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace("Location name is required.").HasMaxLength(100);
            DomainValidation<string>.Ensure(phone ?? string.Empty, nameof(phone)).HasMaxLength(15);
            DomainValidation<string>.Ensure(email ?? string.Empty, nameof(email)).IsNotNullOrWhiteSpace("Location email is required.").HasMaxLength(254);

            // The web address (Slug) is not changed here. It is set when the location is created.
            Name = name.Trim();
            Phone = phone?.Trim();
            Email = email?.Trim();
        }

        // Saves the booking limits, table sizes and deposit rules. The first settings row is updated; a location without one gets one.
        public void ApplyBookingPolicy(LocationBookingPolicy policy)
        {
            ArgumentNullException.ThrowIfNull(policy);

            var setting = _locationSettings.FirstOrDefault();
            if (setting is null)
            {
                setting = new LocationSetting(
                    policy.MaxGuestsPerBooking, policy.FamilyPartyMinGuests, policy.MaxPartyGuests,
                    policy.PrivateDiningMinSeats, policy.PrivateDiningMaxSeats, policy.MaxCombinedTables,
                    policy.PrivateDiningMinimumFoodOrder, policy.ChangeCutoffHours,
                    policy.DepositWindowMinutes, policy.MaxDepositRetries);
                _locationSettings.Add(setting);
            }

            setting.ApplyBookingPolicy(policy);
        }

        // The booking limits of this location, or null when it has no settings yet
        public LocationBookingPolicy TryGetBookingPolicy()
        {
            var setting = _locationSettings.FirstOrDefault();
            return setting is null ? null : LocationBookingPolicy.Create(
                setting.MaxGuestsPerBooking, setting.FamilyPartyMinGuests, setting.MaxPartyGuests,
                setting.PrivateDiningMinSeats, setting.PrivateDiningMaxSeats, setting.MaxCombinedTables,
                setting.PrivateDiningMinimumFoodOrder,
                setting.TableSizes.Select(t => new TableSizeOption(t.Seats, t.MinimumFoodOrder)),
                setting.DepositRules.Select(r => new DepositRuleOption(r.Kind, r.MinGuests, r.MaxGuests, r.BaseAmount, r.AdvancePercent, r.CancellationPercent)),
                setting.ChangeCutoffHours, setting.DepositWindowMinutes, setting.MaxDepositRetries);
        }

        // Opens or closes the location. A closed location takes no bookings or staff.
        public void SetStatus(Status status)
        {
            DomainValidation<bool>.Ensure(Enum.IsDefined(status)).IsTrue("Choose a valid status.");
            Status = status;
        }

        // Only an open location can be the restaurant's default
        public void SetDefault(bool isDefault)
        {
            if (isDefault)
                DomainValidation<bool>.Ensure(Status == Status.Active).IsTrue("Open the location before making it the default.");

            IsDefault = isDefault;
        }

        public void UpdateAddress(Address address)
        {
            DomainValidation<Address>.Ensure(address).IsNotNull();
            Address = address;
        }

        public void AddLocationSetting(LocationSetting locationSetting)
        {
            DomainValidation<LocationSetting>.Ensure(locationSetting).IsNotNull();
            _locationSettings.Add(locationSetting);
        }

        public void AddTable(Table table)
        {
            DomainValidation<Table>.Ensure(table).IsNotNull();
            _tables.Add(table);
        }

        // Puts a staff member or manager at this location. They must belong to this restaurant.
        public void AddStaff(ApplicationUser user)
        {
            ArgumentNullException.ThrowIfNull(user);
            DomainValidation<ApplicationUser>.Ensure(user).IsNotNull();
            DomainValidation<bool>.Ensure(user.RestaurantId == RestaurantId).IsTrue("That staff member works at another restaurant.");

            var role = user.Roles.FirstOrDefault();
            DomainValidation<bool>.Ensure(role is not null).IsTrue("Give the user a role before assigning a location.");
            role.AssignLocation(this);
        }

        public void AddMenu(Menu menu)
        {
            DomainValidation<Menu>.Ensure(menu).IsNotNull();
            DomainValidation<bool>.Ensure(_menus.All(m => !string.Equals(m.Name, menu.Name, StringComparison.OrdinalIgnoreCase))).IsTrue("This location already has a menu with that name.");
            _menus.Add(menu);
        }

        public void AddMenuCategory(MenuCategory menuCategory)
        {
            DomainValidation<MenuCategory>.Ensure(menuCategory).IsNotNull();
            _menuCategories.Add(menuCategory);
        }

        // A category with dishes is not removed, so no dish loses its section without the owner choosing where it goes
        public void RemoveMenuCategory(MenuCategory menuCategory)
        {
            DomainValidation<MenuCategory>.Ensure(menuCategory).IsNotNull();
            if (_menuItems.Any(i => i.MenuCategoryId == menuCategory.Id))
                throw new DomainException("Move or delete this category's dishes before deleting the category.");

            _menuCategories.Remove(menuCategory);
        }

        public void AddMenuItem(MenuItem menuItem)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();
            _menuItems.Add(menuItem);
        }
    }
}
