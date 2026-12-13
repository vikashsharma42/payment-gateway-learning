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

        // Used by EF Core when loading. Validation runs only in the public constructor.
        private Restaurant()
        {
        }

        // A restaurant starts with no locations. Add at least one with AddLocation before it takes bookings.
        public Restaurant(string name, TimeOnly opensAt, TimeOnly closesAt)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<bool>.Ensure(closesAt != opensAt).IsTrue("Opening and closing times cannot be the same.");

            Name = name.Trim();
            Slug = RestaurantSlug.FromName(Name);
            OpensAt = opensAt;
            ClosesAt = closesAt;
            Status = RestaurantStatus.Active;
            TaxPercent = DefaultTaxPercent;
            SystemAccessFee = DefaultSystemAccessFee;
            TaxType = "GST";
            Phone = string.Empty;
            Description = string.Empty;
            Email = string.Empty;
            OwnerName = string.Empty;
        }

        public string Name { get; private set; }

        public string Slug { get; private set; }

        public TimeOnly OpensAt { get; private set; }

        public TimeOnly ClosesAt { get; private set; }

        public RestaurantStatus Status { get; private set; }

        public string Phone { get; private set; }

        // The restaurant's email. Printed on the bill and shown to guests.
        public string Email { get; private set; }

        public string Description { get; private set; }

        // The owner's full name. Required for every restaurant created from now on (admin sets it).
        public string OwnerName { get; private set; }

        // GST rate applied to each bill (percent), and the flat system access fee added per food order
        public decimal TaxPercent { get; private set; }

        public decimal SystemAccessFee { get; private set; }

        // Label shown on the bill, for example GST or VAT
        public string TaxType { get; private set; }

        // Comma-separated choices from RestaurantFeatures (NOT NULL columns, set by SetFeatures when the restaurant is created)
        public string Cuisines { get; private set; }

        public string Amenities { get; private set; }

        public string PaymentMethods { get; private set; }

        // The restaurant's own Cashfree account. Null until the admin configures it (NULL in the database).
        // The secret is stored encrypted by the application (never plain text, never sent to a page).
        public const string SandboxEnvironment = "sandbox";

        public const string ProductionEnvironment = "production";

        // Which account takes new payments: "sandbox" (testing) or "production" (real money)
        public string CashfreeEnvironment { get; private set; }

        public string CashfreeSandboxAppId { get; private set; }

        public string CashfreeSandboxSecretKeyEncrypted { get; private set; }

        public string CashfreeProductionAppId { get; private set; }

        public string CashfreeProductionSecretKeyEncrypted { get; private set; }

        public bool HasPaymentAccount => HasCashfreeKeys(CashfreeEnvironment);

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

        // Saves one environment's keys. The caller passes the secret already encrypted.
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

        // Chooses the account for new payments. Its keys must be saved first.
        public void UseCashfreeEnvironment(string environment)
        {
            EnsureCashfreeEnvironment(environment);
            DomainValidation<bool>.Ensure(HasCashfreeKeys(environment)).IsTrue($"Enter the {environment} app id and secret key first.");

            CashfreeEnvironment = environment;
        }

        private static void EnsureCashfreeEnvironment(string environment) =>
            DomainValidation<bool>.Ensure(environment is SandboxEnvironment or ProductionEnvironment)
                .IsTrue("Cashfree environment must be sandbox or production.");

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public bool IsActive => Status == RestaurantStatus.Active;

        private readonly List<Location> _locations = [];
        public virtual IReadOnlyCollection<Location> Locations => _locations.AsReadOnly();

        // Locations that are open for staff and new bookings
        public IEnumerable<Location> ActiveLocations => _locations.Where(l => l.IsActive);

        // Slug of the location a booking is for, found through its table. Needs Locations and the booking's Table loaded.
        public string LocationSlugFor(Reservation reservation) =>
            Locations.FirstOrDefault(l => l.Id == reservation?.Table?.LocationId)?.Slug;

        private readonly List<Table> _tables = [];
        public virtual IReadOnlyCollection<Table> Tables => _tables.AsReadOnly();

        private readonly List<MenuCategory> _menuCategories = [];
        public virtual IReadOnlyCollection<MenuCategory> MenuCategories => _menuCategories.AsReadOnly();

        private readonly List<MenuItem> _menuItems = [];
        public virtual IReadOnlyCollection<MenuItem> MenuItems => _menuItems.AsReadOnly();

        private readonly List<Reservation> _reservations = [];
        public virtual IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

        // What guests see: cuisines and payment methods need at least one choice, amenities may be none
        public void SetFeatures(IEnumerable<string> cuisines, IEnumerable<string> amenities, IEnumerable<string> paymentMethods)
        {
            var cuisineText = RestaurantFeatures.Join(cuisines, RestaurantFeatures.Cuisines, "cuisines", RestaurantFeatures.CuisinesMaxLength);
            DomainValidation<bool>.Ensure(cuisineText.Length > 0).IsTrue("Choose at least one cuisine.");

            var payments = RestaurantFeatures.Join(paymentMethods, RestaurantFeatures.PaymentMethods, "payment methods", RestaurantFeatures.PaymentMethodsMaxLength);
            DomainValidation<bool>.Ensure(payments.Length > 0).IsTrue("Choose at least one payment method.");

            Cuisines = cuisineText;
            Amenities = RestaurantFeatures.Join(amenities, RestaurantFeatures.Amenities, "amenities", RestaurantFeatures.AmenitiesMaxLength);
            PaymentMethods = payments;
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

        // Used when the name's slug is taken. The caller picks the free slug (for example "spice-garden-2").
        public void UseSlug(string slug)
        {
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The restaurant URL is not valid.");

            Slug = slug;
        }

        // Bill for an order's items: GST on the items, plus the access fee once per order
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

        // Changes a location's phone and email. Its address stays as it is.
        public void UpdateLocationContact(long locationId, string phone, string email)
        {
            var location = FindLocation(locationId);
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

        // Compares times of day only. A booking that runs past midnight is not supported.
        // A closing time before the opening time means the restaurant closes after midnight
        public bool IsOvernight => ClosesAt < OpensAt;

        // The end of service on the opening day, as a time from midnight (past 24 hours for an overnight restaurant)
        public TimeSpan ServiceEnd => IsOvernight ? ClosesAt.ToTimeSpan() + TimeSpan.FromDays(1) : ClosesAt.ToTimeSpan();

        public bool IsOpenFor(DateTime startsAt, int durationMinutes)
        {
            var start = startsAt.TimeOfDay;

            // After midnight, an overnight restaurant's service is still the one that opened the day before
            if (IsOvernight && start < OpensAt.ToTimeSpan())
                start += TimeSpan.FromDays(1);

            var end = start + TimeSpan.FromMinutes(durationMinutes);

            return start >= OpensAt.ToTimeSpan() && end <= ServiceEnd;
        }

        public void ChangeHours(TimeOnly opensAt, TimeOnly closesAt)
        {
            DomainValidation<bool>.Ensure(closesAt != opensAt).IsTrue("Opening and closing times cannot be the same.");
            OpensAt = opensAt;
            ClosesAt = closesAt;
        }

        // The default location is the one a restaurant's web address opens with. The first location added is the default.
        public Location DefaultLocation => _locations.FirstOrDefault(l => l.IsDefault);

        public void AddLocation(Location location)
        {
            DomainValidation<Location>.Ensure(location).IsNotNull();

            location.RestaurantId = Id;
            location.SetSlug(UniqueLocationSlug(location.Slug, excludeLocationId: null));
            _locations.Add(location);

            if (DefaultLocation is null)
                location.SetDefault(true);
        }

        // A location is always added with its booking settings. Admin creates it with them; the manager never adds locations.
        public void AddLocation(Location location, LocationBookingPolicy policy)
        {
            DomainValidation<LocationBookingPolicy>.Ensure(policy).IsNotNull();
            AddLocation(location);
            location.ApplyBookingPolicy(policy);
        }

        // Location slugs are unique within one restaurant, so /{restaurant}/{location} is unambiguous
        public void ChangeLocationSlug(long locationId, string slug)
        {
            var location = FindLocation(locationId);
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The location URL is not valid.");
            DomainValidation<bool>.Ensure(
                _locations.Any(l => l.Id != locationId && string.Equals(l.Slug, slug, StringComparison.Ordinal)) == false)
                .IsTrue("Another location of this restaurant already uses this URL.");
            location.SetSlug(slug);
        }

        public void SetDefaultLocation(long locationId)
        {
            var location = FindLocation(locationId);
            DomainValidation<bool>.Ensure(location.IsActive).IsTrue("Open the location before making it the default.");

            foreach (var other in _locations)
                other.SetDefault(other.Id == location.Id);
        }

        // Opens or closes a location. The last open location cannot be closed, and the default cannot be closed.
        public void SetLocationActive(long locationId, bool active)
        {
            var location = FindLocation(locationId);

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

        private Location FindLocation(long locationId) =>
            _locations.FirstOrDefault(l => l.Id == locationId)
            ?? throw new DomainException("Location not found.");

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

        // Each location has its own menu: the category belongs to one of this restaurant's locations
        public void AddMenuCategory(long locationId, MenuCategory menuCategory)
        {
            DomainValidation<MenuCategory>.Ensure(menuCategory).IsNotNull();
            var location = FindLocation(locationId);

            DomainValidation<bool>.Ensure(
                _menuCategories.Any(c => c.LocationId == location.Id && string.Equals(c.Name, menuCategory.Name, StringComparison.OrdinalIgnoreCase)))
                .IsFalse("This location already has a category with this name.");

            menuCategory.RestaurantId = Id;
            menuCategory.LocationId = location.Id;
            _menuCategories.Add(menuCategory);
        }

        // Tables at one location, including the ones that are out of service (the staff page shows their status)
        public IReadOnlyList<Table> TablesAt(long locationId) =>
            _tables.Where(t => t.LocationId == locationId).ToList();

        // Adds a table to one of this restaurant's locations. Labels are unique per location.
        public void AddTable(long locationId, Table table)
        {
            DomainValidation<Table>.Ensure(table).IsNotNull();

            var location = _locations.FirstOrDefault(l => l.Id == locationId)
                ?? throw new DomainException("Location not found.");

            var policy = location.GetBookingPolicy();
            DomainValidation<bool>.Ensure(policy.AllowsTable(table.IsPrivateDining, table.Capacity)).IsTrue(policy.TableRule);

            DomainValidation<bool>.Ensure(
                _tables.Any(t => t.LocationId == location.Id && string.Equals(t.Label, table.Label, StringComparison.OrdinalIgnoreCase)))
                .IsFalse("A table with this label already exists at this location.");

            table.RestaurantId = Id;
            table.AssignLocation(location);
            _tables.Add(table);
            location.AddTable(table);
        }

        // The item goes into another category of the same location, which also sets the item's category name.
        public void MoveMenuItem(long menuItemId, long menuCategoryId)
        {
            var item = _menuItems.FirstOrDefault(i => i.Id == menuItemId)
                ?? throw new DomainException("Menu item not found.");
            var target = _menuCategories.FirstOrDefault(c => c.Id == menuCategoryId)
                ?? throw new DomainException("Menu category not found.");
            DomainValidation<bool>.Ensure(item.IsDeleted).IsFalse("A removed menu item cannot be moved.");
            DomainValidation<bool>.Ensure(target.LocationId == item.LocationId).IsTrue("A dish can only move to a category of its own location's menu.");

            var current = _menuCategories.FirstOrDefault(c => c.Id == item.MenuCategoryId);
            current?.RemoveMenuItem(item);

            item.MenuCategoryId = target.Id;
            target.AddMenuItem(item);
        }

        // Adds a dish to one location's menu. Pass null for a dish without a category; it is listed under "Other".
        // The category, when given, must belong to the same location.
        public void AddMenuItem(long locationId, long? menuCategoryId, MenuItem menuItem)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();
            var location = FindLocation(locationId);

            menuItem.RestaurantId = Id;
            menuItem.LocationId = location.Id;

            if (menuCategoryId is null)
            {
                menuItem.MenuCategoryId = null;
                menuItem.SetCategoryName(string.Empty);
            }
            else
            {
                var category = _menuCategories.FirstOrDefault(c => c.Id == menuCategoryId.Value && c.LocationId == location.Id)
                    ?? throw new DomainException("Menu category not found.");

                menuItem.MenuCategoryId = category.Id;
                category.AddMenuItem(menuItem);
            }

            _menuItems.Add(menuItem);
        }

        // Tables for a standard booking or a party: they must belong to this restaurant, be in service, be at one location
        // and together seat the party. The first table is the main table. The customer must be registered with this restaurant.
        public void AddReservation(IEnumerable<long> tableIds, Reservation reservation)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();

            var tables = tableIds.Select(id => _tables.FirstOrDefault(t => t.Id == id)
                ?? throw new DomainException("Table not found.")).ToList();

            DomainValidation<bool>.Ensure(tables.Count > 0).IsTrue("A booking needs at least one table.");
            DomainValidation<bool>.Ensure(tables.All(t => t.IsActive)).IsTrue("This table is out of service.");
            DomainValidation<bool>.Ensure(tables.All(t => t.LocationId == tables[0].LocationId)).IsTrue("Tables for one booking must be at the same location.");
            DomainValidation<bool>.Ensure(tables.Sum(t => t.Capacity) >= reservation.Guests).IsTrue("Those tables cannot seat this party.");

            // The party size and its kind follow the limits of the location the tables are at
            var bookingPolicy = FindLocation(tables[0].LocationId).GetBookingPolicy();
            bookingPolicy.EnsureGuests(reservation.Guests);
            DomainValidation<bool>.Ensure(reservation.Kind == bookingPolicy.KindFor(reservation.Guests))
                .IsTrue("The party type of this booking does not match the limits of its location.");
            DomainValidation<bool>.Ensure(reservation.Customer?.RestaurantId == Id)
                .IsTrue("You can only book at restaurants you are registered with.");

            reservation.RestaurantId = Id;
            reservation.HoldTables(tables, bookingPolicy.MinimumFoodOrderFor(tables, reservation.Guests));
            _reservations.Add(reservation);
        }

        // Changes the seats of a table. A standard table must keep one of its location's sizes; a private room can take any size.
        public void ChangeTableCapacity(long tableId, int capacity)
        {
            var table = _tables.FirstOrDefault(t => t.Id == tableId)
                ?? throw new DomainException("Table not found.");
            var location = FindLocation(table.LocationId);

            var policy = location.GetBookingPolicy();
            DomainValidation<bool>.Ensure(policy.AllowsTable(table.IsPrivateDining, capacity)).IsTrue(policy.TableRule);

            table.ChangeCapacity(capacity);
        }

        // Turns a table into a private dining room or back. A standard table must still have one of its location's sizes.
        public void SetTablePrivateDining(long tableId, bool isPrivateDining)
        {
            var table = _tables.FirstOrDefault(t => t.Id == tableId)
                ?? throw new DomainException("Table not found.");

            var policy = FindLocation(table.LocationId).GetBookingPolicy();
            DomainValidation<bool>.Ensure(policy.AllowsTable(isPrivateDining, table.Capacity))
                .IsTrue($"A table seating {table.Capacity} does not fit that kind of table here. {policy.TableRule}");

            table.SetPrivateDining(isPrivateDining);
        }

        // Saves the booking limits and table sizes of one location. Its existing tables must still fit the new limits.
        public void SetLocationBookingPolicy(long locationId, LocationBookingPolicy policy)
        {
            var location = FindLocation(locationId);
            DomainValidation<LocationBookingPolicy>.Ensure(policy).IsNotNull();

            var stranded = _tables.FirstOrDefault(t => t.LocationId == locationId && !policy.AllowsTable(t.IsPrivateDining, t.Capacity));
            DomainValidation<bool>.Ensure(stranded is null)
                .IsTrue(stranded is null ? string.Empty : $"Table {stranded.Label} seats {stranded.Capacity}, which these settings do not allow. Change its seats first.");

            location.ApplyBookingPolicy(policy);
        }
    }
}
