using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class Restaurant : Entity, IAuditableEntity
    {
        public const decimal DefaultTaxPercent = 18.00m;
        public const decimal DefaultSystemAccessFee = 10.00m;
        public const decimal MaxTaxPercent = 28.00m;
        public const decimal MaxSystemAccessFee = 500.00m;
        public const string SandboxEnvironment = "sandbox";
        public const string ProductionEnvironment = "production";

        private Restaurant()
        {
        }

        public Restaurant(
            string name,
            TimeOnly opensAt,
            TimeOnly closesAt,
            string slug,
            string ownerName,
            string phone,
            string description,
            string email,
            string taxType,
            decimal taxPercent,
            decimal systemAccessFee,
            IEnumerable<string> cuisines,
            IEnumerable<string> amenities,
            bool isOpen,
            string cashfreeEnvironment,
            string sandboxAppId,
            string sandboxEncryptedSecretKey,
            string productionAppId,
            string productionEncryptedSecretKey)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<bool>.Ensure(closesAt != opensAt).IsTrue("Opening and closing times cannot be the same.");

            Name = name.Trim();
            OpensAt = opensAt;
            ClosesAt = closesAt;
            Status = RestaurantStatus.Active;
            TaxPercent = DefaultTaxPercent;
            SystemAccessFee = DefaultSystemAccessFee;
            TaxType = taxType.Trim();
            Phone = phone.Trim();
            Description = description.Trim();
            Email = email.Trim();
            OwnerName = ownerName.Trim();

            UseSlug(string.IsNullOrWhiteSpace(slug) ? RestaurantSlug.FromName(Name) : slug.Trim().ToLowerInvariant());

            if (!string.IsNullOrWhiteSpace(taxType))
                SetTaxType(taxType);

            SetOwnerName(ownerName);
            UpdateDetails(phone, description, email);
            UpdateCharges(taxPercent, systemAccessFee);
            SetFeatures(cuisines, amenities);

            SetCashfreeKeys(SandboxEnvironment, sandboxAppId, sandboxEncryptedSecretKey);
            SetCashfreeKeys(ProductionEnvironment, productionAppId, productionEncryptedSecretKey);
            UseCashfreeEnvironment(cashfreeEnvironment);

            if (!isOpen)
                Deactivate();
        }

        public string Name { get; private set; }

        public string Slug { get; private set; }

        public TimeOnly OpensAt { get; private set; }

        public TimeOnly ClosesAt { get; private set; }

        public RestaurantStatus Status { get; private set; }

        public string Phone { get; private set; }

        public string Email { get; private set; }

        public string Description { get; private set; }

        public string OwnerName { get; private set; }

        public decimal TaxPercent { get; private set; }

        public decimal SystemAccessFee { get; private set; }

        public string TaxType { get; private set; }

        public string Cuisines { get; private set; }

        public string Amenities { get; private set; }


        public string CashfreeEnvironment { get; private set; }

        public string CashfreeSandboxAppId { get; private set; }

        public string CashfreeSandboxSecretKeyEncrypted { get; private set; }

        public string CashfreeProductionAppId { get; private set; }

        public string CashfreeProductionSecretKeyEncrypted { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public bool IsActive => Status == RestaurantStatus.Active;

        public bool HasPaymentAccount => HasCashfreeKeys(CashfreeEnvironment);

        public bool IsOvernight => ClosesAt < OpensAt;

        public TimeSpan ServiceEnd => IsOvernight ? ClosesAt.ToTimeSpan() + TimeSpan.FromDays(1) : ClosesAt.ToTimeSpan();

        public Location DefaultLocation => _locations.FirstOrDefault(l => l.IsDefault);

        public IEnumerable<Location> ActiveLocations => _locations.Where(l => l.IsActive);

        private readonly List<Location> _locations = [];
        public virtual IReadOnlyCollection<Location> Locations => _locations.AsReadOnly();

        private readonly List<Table> _tables = [];
        public virtual IReadOnlyCollection<Table> Tables => _tables.AsReadOnly();

        private readonly List<MenuCategory> _menuCategories = [];
        public virtual IReadOnlyCollection<MenuCategory> MenuCategories => _menuCategories.AsReadOnly();

        private readonly List<MenuItem> _menuItems = [];
        public virtual IReadOnlyCollection<MenuItem> MenuItems => _menuItems.AsReadOnly();

        private readonly List<Orders> _orders = [];
        public virtual IReadOnlyCollection<Orders> Orders => _orders.AsReadOnly();

        private readonly List<Reservation> _reservations = [];
        public virtual IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

        public string CashfreeAppIdFor(string environment) => environment switch
        {
            SandboxEnvironment => CashfreeSandboxAppId,
            ProductionEnvironment => CashfreeProductionAppId,
            _ => null
        };

        public bool HasCashfreeKeys(string environment)
        {
            var secret = environment == ProductionEnvironment ? CashfreeProductionSecretKeyEncrypted : CashfreeSandboxSecretKeyEncrypted;

            return !string.IsNullOrWhiteSpace(CashfreeAppIdFor(environment)) && !string.IsNullOrWhiteSpace(secret);
        }

        public void SetCashfreeKeys(string environment, string appId, string encryptedSecretKey)
        {
            EnsureCashfreeEnvironment(environment);
            DomainValidation<string>.Ensure(appId, nameof(appId)).IsNotNullOrWhiteSpace("Cashfree app id is required.").HasMaxLength(100);
            DomainValidation<string>.Ensure(encryptedSecretKey, nameof(encryptedSecretKey)).IsNotNullOrWhiteSpace("Cashfree secret key is required.").HasMaxLength(500);

            if (environment == ProductionEnvironment)
            {
                CashfreeProductionAppId = appId.Trim();
                CashfreeProductionSecretKeyEncrypted = encryptedSecretKey;
            }
            else
            {
                CashfreeSandboxAppId = appId.Trim();
                CashfreeSandboxSecretKeyEncrypted = encryptedSecretKey;
            }
        }

        public void UseCashfreeEnvironment(string environment)
        {
            EnsureCashfreeEnvironment(environment);
            DomainValidation<bool>.Ensure(HasCashfreeKeys(environment)).IsTrue($"Enter the {environment} app id and secret key first.");

            CashfreeEnvironment = environment;
        }

        public void SetFeatures(IEnumerable<string> cuisines, IEnumerable<string> amenities)
        {
            var cuisineText = RestaurantFeatures.Join(cuisines, RestaurantFeatures.Cuisines, "cuisines", RestaurantFeatures.CuisinesMaxLength);
            DomainValidation<bool>.Ensure(cuisineText.Length > 0).IsTrue("Choose at least one cuisine.");


            Cuisines = cuisineText;
            Amenities = RestaurantFeatures.Join(amenities, RestaurantFeatures.Amenities, "amenities", RestaurantFeatures.AmenitiesMaxLength);
        }

        public void UpdateDetails(string phone, string description, string email = null)
        {
            var trimmedPhone = (phone ?? string.Empty).Trim();
            var trimmedDescription = (description ?? string.Empty).Trim();

            DomainValidation<string>.Ensure(trimmedPhone, nameof(phone)).HasMaxLength(15);
            DomainValidation<string>.Ensure(trimmedDescription, nameof(description)).HasMaxLength(500);

            var trimmedEmail = (email ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(trimmedEmail, nameof(email)).HasMaxLength(254);

            Phone = trimmedPhone;
            Description = trimmedDescription;
            Email = trimmedEmail;
        }

        private void UseSlug(string slug)
        {
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The restaurant URL is not valid.");

            Slug = slug;
        }

        public Bill CalculateBill(Money subtotal)
        {
            DomainValidation<Money>.Ensure(subtotal, "Subtotal").IsNotNull();

            var tax = Money.Create(
                decimal.Round(subtotal.Amount * TaxPercent / 100m, 2, MidpointRounding.AwayFromZero),
                subtotal.Currency);
            var accessFee = Money.Create(SystemAccessFee, subtotal.Currency);
            return new Bill(subtotal, tax, accessFee);
        }

        public void Activate() => Status = RestaurantStatus.Active;

        public void Deactivate() => Status = RestaurantStatus.Inactive;

        public void Rename(string name)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);

            Name = name.Trim();
        }

        public void UpdateLocationContact(Location location, string phone, string email)
        {
            EnsureLocation(location);
            location.UpdateContact(location.Address, phone, email);
        }

        public void SetTaxType(string taxType)
        {
            var trimmed = (taxType ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(trimmed, nameof(taxType)).IsNotNullOrWhiteSpace("Tax type is required.").HasMaxLength(20);

            TaxType = trimmed;
        }

        public void SetOwnerName(string ownerName)
        {
            var trimmed = (ownerName ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(trimmed, nameof(ownerName)).IsNotNullOrWhiteSpace("Owner name is required.").HasMaxLength(150);

            OwnerName = trimmed;
        }

        public void UpdateCharges(decimal taxPercent, decimal systemAccessFee)
        {
            DomainValidation<decimal>.Ensure(taxPercent, nameof(taxPercent)).IsBetween(0m, MaxTaxPercent, $"Tax must be between 0% and {MaxTaxPercent}%.");
            DomainValidation<decimal>.Ensure(systemAccessFee, nameof(systemAccessFee)).IsBetween(0m, MaxSystemAccessFee, $"System access fee must be between 0 and {MaxSystemAccessFee}.");

            TaxPercent = decimal.Round(taxPercent, 2, MidpointRounding.AwayFromZero);
            SystemAccessFee = decimal.Round(systemAccessFee, 2, MidpointRounding.AwayFromZero);
        }

        public bool IsOpenFor(DateTime startsAt, int durationMinutes)
        {
            var start = startsAt.TimeOfDay;

            if (IsOvernight && start < OpensAt.ToTimeSpan())
            {
                start += TimeSpan.FromDays(1);
            }

            var end = start + TimeSpan.FromMinutes(durationMinutes);

            return start >= OpensAt.ToTimeSpan() && end <= ServiceEnd;
        }

        public void ChangeHours(TimeOnly opensAt, TimeOnly closesAt)
        {
            DomainValidation<bool>.Ensure(closesAt != opensAt).IsTrue("Opening and closing times cannot be the same.");

            OpensAt = opensAt;
            ClosesAt = closesAt;
        }

        public void AddLocation(Location location)
        {
            DomainValidation<Location>.Ensure(location).IsNotNull();

            location.SetSlug(UniqueLocationSlug(location.Slug, excludeLocationId: null));
            _locations.Add(location);

            if (DefaultLocation is null)
            {
                location.SetDefault(true);
            }
        }

        public void ChangeLocationSlug(Location location, string slug)
        {
            EnsureLocation(location);
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The location URL is not valid.");
            DomainValidation<bool>.Ensure(
                _locations.Any(l => !ReferenceEquals(l, location) && string.Equals(l.Slug, slug, StringComparison.Ordinal)) == false)
                .IsTrue("Another location of this restaurant already uses this URL.");

            location.SetSlug(slug);
        }

        public void SetDefaultLocation(Location location)
        {
            EnsureLocation(location);
            DomainValidation<bool>.Ensure(location.IsActive).IsTrue("Open the location before making it the default.");

            foreach (var other in _locations)
            {
                other.SetDefault(ReferenceEquals(other, location));
            }
        }

        public void SetLocationActive(Location location, bool active)
        {
            EnsureLocation(location);

            if (active)
            {
                location.Activate();
                return;
            }

            if (location.IsActive)
            {
                DomainValidation<int>.Ensure(_locations.Count(l => l.IsActive)).IsGreaterThan(1, "The last open location cannot be closed.");
                DomainValidation<bool>.Ensure(location.IsDefault).IsFalse("Make another location the default before closing this one.");
            }

            location.Deactivate();
        }

        // Matches by the table's LocationId. Comparing table objects failed when the reservation and the locations were loaded
        // by separate queries, which left the slug empty and broke links such as /Reservations/Details.
        public string LocationSlugFor(Reservation reservation) =>
            reservation?.Table is null
                ? null
                : Locations.FirstOrDefault(l => l.Id == reservation.Table.LocationId)?.Slug;

        public IReadOnlyList<Table> TablesAt(Location location)
        {
            EnsureLocation(location);

            return location.Tables.ToList();
        }

        public void AddMenuCategory(Location location, MenuCategory menuCategory)
        {
            EnsureLocation(location);
            DomainValidation<MenuCategory>.Ensure(menuCategory).IsNotNull();
            DomainValidation<bool>.Ensure(
                _menuCategories.Any(c => ReferenceEquals(c.Location, location) && string.Equals(c.Name, menuCategory.Name, StringComparison.OrdinalIgnoreCase)))
                .IsFalse("This location already has a category with this name.");

            location.AddMenuCategory(menuCategory);
            _menuCategories.Add(menuCategory);
        }

        public void AddTable(Location location, Table table)
        {
            EnsureLocation(location);
            DomainValidation<Table>.Ensure(table).IsNotNull();

            var policy = location.GetBookingPolicy();
            DomainValidation<bool>.Ensure(policy.AllowsTable(table.IsPrivateDining, table.Capacity)).IsTrue(policy.TableRule);
            DomainValidation<bool>.Ensure(
                location.Tables.Any(t => string.Equals(t.Label, table.Label, StringComparison.OrdinalIgnoreCase)))
                .IsFalse("A table with this label already exists at this location.");

            location.AddTable(table);
            _tables.Add(table);
        }

        public void MoveMenuItem(MenuItem menuItem, MenuCategory targetCategory)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();
            DomainValidation<MenuCategory>.Ensure(targetCategory).IsNotNull();
            DomainValidation<bool>.Ensure(menuItem.IsDeleted).IsFalse("A removed menu item cannot be moved.");
            DomainValidation<bool>.Ensure(ReferenceEquals(targetCategory.Location, menuItem.Location)).IsTrue("A dish can only move to a category of its own location's menu.");

            var current = _menuCategories.FirstOrDefault(c => c.MenuItems.Any(i => ReferenceEquals(i, menuItem)));
            current?.RemoveMenuItem(menuItem);

            targetCategory.AddMenuItem(menuItem);
        }

        public void AddMenuItem(Location location, MenuCategory menuCategory, MenuItem menuItem)
        {
            EnsureLocation(location);
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();

            location.AddMenuItem(menuItem);

            if (menuCategory is null)
            {
                menuItem.SetCategoryName(string.Empty);
            }
            else
            {
                DomainValidation<bool>.Ensure(ReferenceEquals(menuCategory.Location, location))
                    .IsTrue("Menu category not found.");

                menuCategory.AddMenuItem(menuItem);
            }

            _menuItems.Add(menuItem);
        }

        public void AddOrder(Orders order)
        {
            DomainValidation<Orders>.Ensure(order).IsNotNull();

            _orders.Add(order);
        }

        public void AddReservation(IEnumerable<Table> tables, Reservation reservation, ApplicationUser customer)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();

            var held = tables?.ToList() ?? new List<Table>();
            DomainValidation<bool>.Ensure(held.Count > 0).IsTrue("A booking needs at least one table.");
            DomainValidation<bool>.Ensure(held.All(t => t.IsActive)).IsTrue("This table is out of service.");
            var tableLocation = LocationOf(held[0]);
            DomainValidation<bool>.Ensure(held.All(t => ReferenceEquals(LocationOf(t), tableLocation))).IsTrue("Tables for one booking must be at the same location.");
            DomainValidation<bool>.Ensure(held.Sum(t => t.Capacity) >= reservation.Guests).IsTrue("Those tables cannot seat this party.");

            var bookingPolicy = tableLocation.GetBookingPolicy();
            bookingPolicy.EnsureGuests(reservation.Guests);
            DomainValidation<bool>.Ensure(reservation.Kind == bookingPolicy.KindFor(reservation.Guests))
                .IsTrue("The party type of this booking does not match the limits of its location.");
            DomainValidation<bool>.Ensure(customer?.RestaurantId == Id)
                .IsTrue("You can only book at restaurants you are registered with.");

            reservation.HoldTables(held, bookingPolicy.MinimumFoodOrderFor(held, reservation.Guests));
            _reservations.Add(reservation);
        }

        public void ChangeTableCapacity(Table table, int capacity)
        {
            EnsureTable(table);

            var policy = LocationOf(table).GetBookingPolicy();
            DomainValidation<bool>.Ensure(policy.AllowsTable(table.IsPrivateDining, capacity)).IsTrue(policy.TableRule);

            table.ChangeCapacity(capacity);
        }

        public void SetTablePrivateDining(Table table, bool isPrivateDining)
        {
            EnsureTable(table);

            var policy = LocationOf(table).GetBookingPolicy();
            DomainValidation<bool>.Ensure(policy.AllowsTable(isPrivateDining, table.Capacity))
                .IsTrue($"A table seating {table.Capacity} does not fit that kind of table here. {policy.TableRule}");

            table.SetPrivateDining(isPrivateDining);
        }

        public void SetLocationBookingPolicy(Location location, LocationBookingPolicy policy)
        {
            EnsureLocation(location);
            DomainValidation<LocationBookingPolicy>.Ensure(policy).IsNotNull();

            var stranded = location.Tables.FirstOrDefault(t => !policy.AllowsTable(t.IsPrivateDining, t.Capacity));
            DomainValidation<bool>.Ensure(stranded is null)
                .IsTrue(stranded is null ? string.Empty : $"Table {stranded.Label} seats {stranded.Capacity}, which these settings do not allow. Change its seats first.");

            location.ApplyBookingPolicy(policy);
        }

        private void EnsureLocation(Location location)
        {
            DomainValidation<Location>.Ensure(location).IsNotNull();
            DomainValidation<bool>.Ensure(_locations.Any(l => ReferenceEquals(l, location))).IsTrue("Location not found.");
        }

        private Location LocationOf(Table table) =>
            _locations.FirstOrDefault(l => l.Tables.Any(t => ReferenceEquals(t, table)))
            ?? throw new DomainException("Table not found.");

        private void EnsureTable(Table table)
        {
            DomainValidation<Table>.Ensure(table).IsNotNull();
            LocationOf(table);
        }

        private string UniqueLocationSlug(string baseSlug, long? excludeLocationId)
        {
            var candidate = baseSlug;
            var number = 2;

            while (_locations.Any(l => l.Id != excludeLocationId && string.Equals(l.Slug, candidate, StringComparison.Ordinal)))
            {
                candidate = RestaurantSlug.WithSuffix(baseSlug, number);
                number++;
            }

            return candidate;
        }

        private static void EnsureCashfreeEnvironment(string environment) =>
            DomainValidation<bool>.Ensure(environment is SandboxEnvironment or ProductionEnvironment)
                .IsTrue("Cashfree environment must be sandbox or production.");
    }
}
