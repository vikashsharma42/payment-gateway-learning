using DineBook.Application.Paging;
using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using DineBook.Domain.ValueObjects;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class RestaurantAdminService : IRestaurantAdminService
    {
        private readonly ApplicationDbContext _db;
        private readonly IPaymentSecretProtector _secrets;

        public RestaurantAdminService(ApplicationDbContext db, IPaymentSecretProtector secrets)
        {
            _db = db;
            _secrets = secrets;
        }

        public Task<PagedResult<Restaurant>> SearchRestaurantsAsync(string search, string sort, bool descending, int page, int pageSize, CancellationToken ct = default)
        {
            var query = _db.Restaurants.AsNoTracking()
                .Include(r => r.Locations)
                .AsSplitQuery()
                .AsQueryable();

            var term = (search ?? string.Empty).Trim();
            if (term.Length > 0)
            {
                query = query.Where(r =>
                    r.Name.Contains(term) ||
                    r.OwnerName.Contains(term) ||
                    r.Email.Contains(term) ||
                    r.Phone.Contains(term));
            }

            var ordered = sort switch
            {
                "owner" => descending ? query.OrderByDescending(r => r.OwnerName) : query.OrderBy(r => r.OwnerName),
                "status" => descending ? query.OrderByDescending(r => r.Status) : query.OrderBy(r => r.Status),
                "environment" => descending ? query.OrderByDescending(r => r.ProductionSecretKeyEncrypted != null) : query.OrderBy(r => r.ProductionSecretKeyEncrypted != null),
                _ => descending ? query.OrderByDescending(r => r.Name) : query.OrderBy(r => r.Name),
            };

            return ordered.ThenBy(r => r.Id).ToPagedAsync(page, pageSize, ct);
        }

        // The restaurant, its first location, tables and menu are saved together, or not at all
        public async Task<Restaurant> CreateRestaurantAsync(CreateRestaurantRequest request, CancellationToken ct = default)
        {
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(ct)
                    : null;

                var restaurant = await CreateRestaurantCoreAsync(request, ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                return restaurant;
            });
        }

        private async Task<Restaurant> CreateRestaurantCoreAsync(CreateRestaurantRequest request, CancellationToken ct)
        {
            var name = (request.Name ?? string.Empty).Trim();

            if (await _db.Restaurants.AnyAsync(r => r.Name == name, ct))
                throw new DomainException("A restaurant with this name already exists.");

            // Name, address and time rules are checked by the domain objects.
            // The web address is generated from the name and made unique here, because that needs the database.
            var baseSlug = RestaurantSlug.FromName(name);
            var slug = baseSlug;
            for (var number = 2; await _db.Restaurants.AnyAsync(r => r.Slug == slug, ct); number++)
            {
                slug = RestaurantSlug.WithSuffix(baseSlug, number);
            }

            var account = request.PaymentAccount ?? throw new DomainException("A Cashfree payment account is required.");

            var restaurant = new Restaurant(
                name,
                request.OpensAt,
                request.ClosesAt,
                request.OwnerName,
                request.Phone,
                request.Description,
                request.Email,
                request.TaxType,
                request.TaxPercent ?? Restaurant.DefaultTaxPercent,
                request.SystemAccessFee ?? Restaurant.DefaultSystemAccessFee,
                request.Cuisines,
                request.Amenities,
                request.IsOpen);

            restaurant.UseSlug(slug);

            // Domain order: environment, encrypted secret, app id (sandbox), then the same for production
            restaurant.SetPaymentGatewaySecrets(
                SandboxEnvironment,
                EncryptNewKey(SandboxEnvironment, account.SandboxSecretKey),
                account.SandboxAppId?.Trim(),
                ProductionEnvironment,
                account.ProductionAppId?.Trim(),
                EncryptNewKey(ProductionEnvironment, account.ProductionSecretKey));

            if (request.Locations is null || request.Locations.Count == 0)
                throw new DomainException("Add at least one location.");

            // Location names must be unique within the restaurant
            var duplicateName = request.Locations
                .GroupBy(l => (l.LocationName ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(g => g.Count() > 1);
            if (duplicateName is not null)
                throw new DomainException($"Location \"{duplicateName.Key}\" is listed more than once. Each location needs its own name.");

            var created = new List<(Location Location, NewLocationRequest Request)>();
            foreach (var item in request.Locations)
            {
                if (item.Tables is null || item.Tables.Count == 0)
                    throw new DomainException($"Add at least one table to {item.LocationName}.");

                // The database requires labels to be unique within a location, so refuse a repeat here with a readable message
                var duplicateLabel = item.Tables
                    .GroupBy(t => t.Label.Trim(), StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault(g => g.Count() > 1);
                if (duplicateLabel is not null)
                    throw new DomainException($"Table \"{duplicateLabel.Key}\" is listed more than once in {item.LocationName}. Each table needs its own label.");

                var address = CreateAddress(item.Street, item.City, item.State, item.Country, item.ZipCode);
                var location = new Location(item.LocationName, item.LocationPhone, item.LocationEmail);
                location.UpdateAddress(address);
                if (item.Policy is not null)
                    location.ApplyBookingPolicy(item.Policy);
                restaurant.AddLocation(location);
                created.Add((location, item));
            }

            _db.Restaurants.Add(restaurant);
            await _db.SaveChangesAsync(ct);

            // The locations have ids now: add each one's tables
            foreach (var (location, item) in created)
            {
                foreach (var table in item.Tables)
                    restaurant.AddTable(location, new Table(table.Label, table.Capacity, table.IsPrivateDining));
            }
            await _db.SaveChangesAsync(ct);

            // The menu belongs to the first location: categories first, so the dishes can point at them
            var firstLocation = created[0].Location;
            var dishes = request.Menu ?? Array.Empty<NewMenuDishRequest>();
            var categoryNames = dishes
                .Select(d => (d.Category ?? string.Empty).Trim())
                .Where(c => c.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            foreach (var categoryName in categoryNames)
                firstLocation.AddMenuCategory(new MenuCategory(categoryName));
            await _db.SaveChangesAsync(ct);

            foreach (var dish in dishes)
            {
                var categoryName = (dish.Category ?? string.Empty).Trim();
                var category = categoryName.Length == 0
                    ? null
                    : firstLocation.MenuCategories.First(c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase));
                // The dish form has no food-type field yet: a new dish is non-vegetarian and not gluten free until it is set
                var dishItem = new MenuItem(dish.Name, dish.Description, dish.Price, FoodType.NonVegetarian, false);
                firstLocation.AddMenuItem(dishItem);
                category?.AddMenuItem(dishItem);
            }
            await _db.SaveChangesAsync(ct);

            return restaurant;
        }

        // A new restaurant needs a secret key for each environment. It is encrypted here, so only the encrypted text is stored.
        private string EncryptNewKey(string environment, string secretKey)
        {
            var secret = (secretKey ?? string.Empty).Trim();
            if (secret.Length == 0)
                throw new DomainException($"Enter the {environment} app id and secret key.");

            return _secrets.Protect(secret);
        }

        public async Task SetRestaurantActiveAsync(long restaurantId, bool active, CancellationToken ct = default)
        {
            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            if (active)
                restaurant.Activate();
            else
                restaurant.Deactivate();

            await _db.SaveChangesAsync(ct);
        }

        public async Task<Location> AddLocationAsync(long restaurantId, AddLocationRequest request, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            var location = new Location(request.Name, request.Phone, request.Email);
            location.UseSlug(UniqueLocationSlug(restaurant, location.Name));
            location.UpdateAddress(CreateAddress(request.Street, request.City, request.State, request.Country, request.ZipCode));
            if (request.Policy is not null)
                location.ApplyBookingPolicy(request.Policy);
            restaurant.AddLocation(location);
            await _db.SaveChangesAsync(ct);

            return location;
        }

        // The web address of a location is its name, with a number added if another location of the restaurant has it
        private static string UniqueLocationSlug(Restaurant restaurant, string name)
        {
            var baseSlug = RestaurantSlug.FromName(name);
            var slug = baseSlug;
            for (var number = 2; restaurant.Locations.Any(l => l.Slug == slug); number++)
            {
                slug = RestaurantSlug.WithSuffix(baseSlug, number);
            }

            return slug;
        }

        // The staff member must belong to this restaurant. Names and the role are checked by the domain; the location must be at this restaurant.
        public async Task UpdateStaffAsync(long restaurantId, long userId, string firstName, string lastName, long locationId, CancellationToken ct = default)
        {
            var user = await _db.ApplicationUsers
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == userId && u.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Staff member not found.");

            var location = await _db.Locations
                .FirstOrDefaultAsync(l => l.Id == locationId && l.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Location not found at this restaurant.");

            user.Update(firstName, lastName, user.CountryCode, user.Phone);
            location.AddStaff(user);

            await _db.SaveChangesAsync(ct);
        }

        public async Task SetLocationActiveAsync(long restaurantId, long locationId, bool active, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            RequireLocation(restaurant, locationId).SetStatus(active ? Status.Active : Status.Inactive);
            await _db.SaveChangesAsync(ct);
        }

        // Sets the restaurant through its single Update method. Only the given fields change; everything else keeps its stored value,
        // and the Cashfree secrets are left alone (null keeps the stored key).
        private static void Reapply(Restaurant restaurant, string ownerName = null, string phone = null, string description = null,
            decimal? taxPercent = null, decimal? systemAccessFee = null)
        {
            restaurant.Update(
                restaurant.Name, restaurant.OpensAt, restaurant.ClosesAt,
                ownerName ?? restaurant.OwnerName, phone ?? restaurant.Phone, description ?? restaurant.Description,
                restaurant.Email, restaurant.TaxType,
                taxPercent ?? restaurant.TaxPercent, systemAccessFee ?? restaurant.SystemAccessFee,
                restaurant.Cuisine.ToList(), restaurant.Amenity.ToList(), restaurant.IsActive);
        }

        private const string SandboxEnvironment = "sandbox";
        private const string ProductionEnvironment = "production";

        // Unknown values are reported as a normal validation message, not as a server error
        private static List<T> ParseEnumList<T>(IEnumerable<string> values, string label) where T : struct, Enum
        {
            var result = new List<T>();
            foreach (var value in values ?? Array.Empty<string>())
            {
                if (!Enum.TryParse<T>((value ?? string.Empty).Trim(), ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                    throw new DomainException($"\"{value}\" is not a valid {label}.");

                result.Add(parsed);
            }
            return result;
        }

        public async Task<Table> AddTableAsync(long restaurantId, long locationId, string label, int capacity, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            // The domain checks the location, the label and the capacity
            var table = new Table(label, capacity);
            restaurant.AddTable(RequireLocation(restaurant, locationId), table);
            await _db.SaveChangesAsync(ct);

            return table;
        }

        public async Task<Table> AddPrivateDiningRoomAsync(long restaurantId, long locationId, string label, int capacity, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            // A private room can seat any number up to the maximum, so it is not limited to the location's table sizes
            var table = new Table(label, capacity, isPrivateDining: true);
            restaurant.AddTable(RequireLocation(restaurant, locationId), table);
            await _db.SaveChangesAsync(ct);

            return table;
        }

        public async Task SetLocationBookingPolicyAsync(long restaurantId, long locationId, LocationBookingPolicy policy, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            RequireLocation(restaurant, locationId).ApplyBookingPolicy(policy);
            await _db.SaveChangesAsync(ct);
        }

        public async Task SetTablePrivateDiningAsync(long restaurantId, long tableId, bool isPrivateDining, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            var table = RequireTable(restaurant, tableId);
            table.SetPrivateDining(isPrivateDining);
            await EnsureBookingsFitTableAsync(restaurantId, tableId, table.Capacity, isPrivateDining, ct);
            await _db.SaveChangesAsync(ct);
        }

        public async Task RenameTableAsync(long restaurantId, long tableId, string label, CancellationToken ct = default)
        {
            var table = await _db.Tables
                .FirstOrDefaultAsync(t => t.Id == tableId && t.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Table not found.");

            table.Rename(label);

            await _db.SaveChangesAsync(ct);
        }

        // Saves the restaurant's own details. The payment keys are not changed here.
        public async Task UpdateRestaurantAsync(long restaurantId, UpdateRestaurantRequest request, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);
            var name = (request.Name ?? string.Empty).Trim();

            if (await _db.Restaurants.AnyAsync(r => r.Name == name && r.Id != restaurantId, ct))
                throw new DomainException("A restaurant with this name already exists.");

            restaurant.Update(
                name, request.OpensAt, request.ClosesAt, request.OwnerName, request.Phone, request.Description,
                request.Email, request.TaxType, request.TaxPercent, request.SystemAccessFee,
                request.Cuisines, request.Amenities, request.IsOpen);

            await _db.SaveChangesAsync(ct);
        }

        // Saves one location's name, phone, email and address
        public async Task UpdateLocationDetailsAsync(long restaurantId, long locationId, string name, string phone, string email, string street, string city, string state, string country, string zipCode, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);
            var location = restaurant.Locations.FirstOrDefault(l => l.Id == locationId)
                ?? throw new DomainException("Location not found.");

            location.Update(name, phone, email);
            location.UpdateAddress(CreateAddress(street, city, state, country, zipCode));
            await _db.SaveChangesAsync(ct);
        }

        public async Task SetOwnerNameAsync(long restaurantId, string ownerName, CancellationToken ct = default)
        {
            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            Reapply(restaurant, ownerName: ownerName);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateDetailsAsync(long restaurantId, string phone, string description, CancellationToken ct = default)
        {
            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            Reapply(restaurant, phone: phone, description: description);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateChargesAsync(long restaurantId, decimal taxPercent, decimal systemAccessFee, CancellationToken ct = default)
        {
            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            Reapply(restaurant, taxPercent: taxPercent, systemAccessFee: systemAccessFee);
            await _db.SaveChangesAsync(ct);
        }

        public async Task SetDefaultLocationAsync(long restaurantId, long locationId, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);
            var target = RequireLocation(restaurant, locationId);

            foreach (var location in restaurant.Locations)
                location.SetDefault(location.Id == target.Id);

            await _db.SaveChangesAsync(ct);
        }

        public async Task ChangeTableCapacityAsync(long restaurantId, long tableId, int capacity, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            // The restaurant checks the size against the table's location
            var table = RequireTable(restaurant, tableId);
            table.ChangeCapacity(capacity);
            await EnsureBookingsFitTableAsync(restaurantId, tableId, capacity, table.IsPrivateDining, ct);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateTableAsync(long restaurantId, long tableId, string label, int capacity, CancellationToken ct = default)
        {
            var table = await _db.Tables
                .FirstOrDefaultAsync(t => t.Id == tableId && t.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Table not found.");

            var newLabel = (label ?? string.Empty).Trim();
            var sizeChanged = table.Capacity != capacity;

            // Domain rules run in memory; nothing is written until the single SaveChangesAsync below
            if (table.Label != newLabel)
                table.Rename(newLabel);
            if (sizeChanged)
                table.ChangeCapacity(capacity);

            // Only a seat change can break a booking already on this table
            if (sizeChanged)
                await EnsureBookingsFitTableAsync(restaurantId, tableId, capacity, table.IsPrivateDining, ct);

            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateMenuItemAsync(long restaurantId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct = default)
        {
            var item = await _db.MenuItems
                .FirstOrDefaultAsync(m => m.Id == menuItemId && m.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Menu item not found.");

            item.Update(name, description);
            item.UpdatePrice(new Money(price, Money.DefaultCurrency));
            item.UpdateImage(imageUrl);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateHoursAsync(long restaurantId, TimeOnly opensAt, TimeOnly closesAt, CancellationToken ct = default)
        {
            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            restaurant.ChangeHours(opensAt, closesAt);
            await _db.SaveChangesAsync(ct);
        }

        public async Task RemoveTableAsync(long restaurantId, long tableId, CancellationToken ct = default)
        {
            var table = await _db.Tables
                .FirstOrDefaultAsync(t => t.Id == tableId && t.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Table not found.");

            await EnsureNoOpenBookingsAsync(restaurantId, tableId, table.Label, "removing", ct);
            table.Deactivate();
            await _db.SaveChangesAsync(ct);
        }

        // Puts a table in or out of service. Taking it out of service is blocked while its bookings are still open.
        public async Task SetTableAvailabilityAsync(long restaurantId, long tableId, bool available, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);
            var table = RequireTable(restaurant, tableId);

            if (available)
            {
                table.Activate();
            }
            else
            {
                await EnsureNoOpenBookingsAsync(restaurantId, tableId, table.Label, "taking it out of service", ct);
                table.Deactivate();
            }

            await _db.SaveChangesAsync(ct);
        }

        // A booking keeps its table, so a table with bookings that have not finished cannot be removed or taken out of service.
        // A day of margin covers bookings still on their way to being seated, and the restaurant's own timezone.
        private async Task EnsureNoOpenBookingsAsync(long restaurantId, long tableId, string label, string action, CancellationToken ct)
        {
            var from = DateTime.UtcNow.AddDays(-1);
            var hasOpenBookings = await _db.Reservations.AsNoTracking().AnyAsync(r =>
                r.RestaurantId == restaurantId
                && r.StartsAt >= from
                && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Seated
                    || r.Status == ReservationStatus.PendingPayment || r.Status == ReservationStatus.AwaitingManagerConfirmation)
                && r.HeldTables.Any(h => h.TableId == tableId), ct);

            if (hasOpenBookings)
                throw new DomainException($"Table {label} has bookings that are not finished. Move them to another table before {action}.");
        }

        public async Task<IReadOnlyList<MenuItem>> GetMenuAsync(long restaurantId, long locationId, CancellationToken ct = default)
        {
            return await _db.MenuItems.AsNoTracking()
                .Where(m => m.Location.RestaurantId == restaurantId && m.LocationId == locationId)
                .OrderBy(m => m.MenuCategoryId == null)
                .ThenBy(m => m.MenuCategory.Name)
                .ThenBy(m => m.Name)
                .ToListAsync(ct);
        }

        // Each of these looks the row up on this location's menu of this restaurant, so another location's row cannot be changed
        public async Task UpdateVariantAsync(long restaurantId, long locationId, long variantId, string name, decimal price, bool isAvailable, CancellationToken ct = default)
        {
            var variant = await _db.MenuItemVariants
                .FirstOrDefaultAsync(v => v.Id == variantId && v.MenuItem.LocationId == locationId && v.MenuItem.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Size not found on this location's menu.");

            variant.Rename(name);
            variant.ChangePrice(price);
            variant.SetAvailability(isAvailable);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateModifierGroupAsync(long restaurantId, long locationId, long groupId, string name, int minSelect, int maxSelect, CancellationToken ct = default)
        {
            var group = await _db.MenuModifierGroups
                .FirstOrDefaultAsync(g => g.Id == groupId && g.MenuItem.LocationId == locationId && g.MenuItem.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Choice not found on this location's menu.");

            group.Update(name, minSelect, maxSelect);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateModifierOptionAsync(long restaurantId, long locationId, long optionId, string name, decimal price, CancellationToken ct = default)
        {
            var option = await _db.MenuModifierOptions
                .FirstOrDefaultAsync(o => o.Id == optionId && o.MenuModifierGroup.MenuItem.LocationId == locationId && o.MenuModifierGroup.MenuItem.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Option not found on this location's menu.");

            option.Update(name, price);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateAvailabilityWindowAsync(long restaurantId, long locationId, long windowId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct = default)
        {
            var window = await _db.MenuItemAvailabilities
                .FirstOrDefaultAsync(a => a.Id == windowId && a.MenuItem.LocationId == locationId && a.MenuItem.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Time window not found on this location's menu.");

            window.Update(day, startTime, endTime);
            await _db.SaveChangesAsync(ct);
        }

        public async Task AddMenuAsync(long restaurantId, long locationId, string name, CancellationToken ct = default)
        {
            var location = await _db.Locations.Include(l => l.Menus)
                .FirstOrDefaultAsync(l => l.Id == locationId && l.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Location not found.");

            location.AddMenu(new Menu(name));
            await _db.SaveChangesAsync(ct);
        }

        public async Task RenameMenuAsync(long restaurantId, long locationId, long menuId, string name, CancellationToken ct = default)
        {
            var location = await _db.Locations.Include(l => l.Menus)
                .FirstOrDefaultAsync(l => l.Id == locationId && l.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Location not found.");

            var menu = location.Menus.FirstOrDefault(m => m.Id == menuId)
                ?? throw new DomainException("Menu not found on this location.");

            var newName = (name ?? string.Empty).Trim();
            if (location.Menus.Any(m => m.Id != menu.Id && string.Equals(m.Name, newName, StringComparison.OrdinalIgnoreCase)))
                throw new DomainException("This location already has a menu with that name.");

            menu.Update(newName);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<bool> IsRestaurantNameAvailableAsync(string name, long? exceptRestaurantId, CancellationToken ct = default)
        {
            var newName = (name ?? string.Empty).Trim();
            return !await _db.Restaurants.AnyAsync(r => r.Name == newName && r.Id != exceptRestaurantId, ct);
        }

        public async Task<bool> IsMenuNameAvailableAsync(long restaurantId, long locationId, string name, long? exceptMenuId, CancellationToken ct = default)
        {
            var location = await _db.Locations.Include(l => l.Menus)
                .FirstOrDefaultAsync(l => l.Id == locationId && l.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Location not found.");

            var newName = (name ?? string.Empty).Trim();
            return !location.Menus.Any(m => m.Id != exceptMenuId && string.Equals(m.Name, newName, StringComparison.OrdinalIgnoreCase));
        }

        public async Task AddVariantAsync(long restaurantId, long locationId, long menuItemId, string name, decimal price, CancellationToken ct = default)
        {
            var item = await _db.MenuItems.Include(m => m.Variants)
                .FirstOrDefaultAsync(m => m.Id == menuItemId && m.LocationId == locationId && m.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Dish not found on this location's menu.");

            item.AddVariant(new MenuItemVariant(name, price));
            await _db.SaveChangesAsync(ct);
        }

        public async Task AddModifierGroupAsync(long restaurantId, long locationId, long menuItemId, string name, int minSelect, int maxSelect, CancellationToken ct = default)
        {
            var item = await _db.MenuItems.Include(m => m.ModifierGroups)
                .FirstOrDefaultAsync(m => m.Id == menuItemId && m.LocationId == locationId && m.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Dish not found on this location's menu.");

            item.AddModifierGroup(new MenuModifierGroup(name, minSelect, maxSelect));
            await _db.SaveChangesAsync(ct);
        }

        public async Task AddModifierOptionAsync(long restaurantId, long locationId, long groupId, string name, decimal price, CancellationToken ct = default)
        {
            var group = await _db.MenuModifierGroups.Include(g => g.Options)
                .FirstOrDefaultAsync(g => g.Id == groupId && g.MenuItem.LocationId == locationId && g.MenuItem.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Choice not found on this location's menu.");

            group.AddOption(new MenuModifierOption(name, price));
            await _db.SaveChangesAsync(ct);
        }

        public async Task AddAvailabilityWindowAsync(long restaurantId, long locationId, long menuItemId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct = default)
        {
            var item = await _db.MenuItems.Include(m => m.Availabilities)
                .FirstOrDefaultAsync(m => m.Id == menuItemId && m.LocationId == locationId && m.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Dish not found on this location's menu.");

            item.AddAvailability(new MenuItemAvailability(day, startTime, endTime));
            await _db.SaveChangesAsync(ct);
        }

        public async Task<MenuTables> GetMenuTablesAsync(long restaurantId, long locationId, CancellationToken ct = default)
        {
            var menus = await _db.Menus.AsNoTracking()
                .Where(m => m.Location.RestaurantId == restaurantId && m.LocationId == locationId)
                .OrderBy(m => m.Name)
                .ToListAsync(ct);

            var variants = await _db.MenuItemVariants.AsNoTracking()
                .Include(v => v.MenuItem)
                .Where(v => v.MenuItem.Location.RestaurantId == restaurantId && v.MenuItem.LocationId == locationId)
                .OrderBy(v => v.MenuItem.Name).ThenBy(v => v.Name)
                .ToListAsync(ct);

            var groups = await _db.MenuModifierGroups.AsNoTracking()
                .Include(g => g.MenuItem)
                .Where(g => g.MenuItem.Location.RestaurantId == restaurantId && g.MenuItem.LocationId == locationId)
                .OrderBy(g => g.MenuItem.Name).ThenBy(g => g.Name)
                .ToListAsync(ct);

            var options = await _db.MenuModifierOptions.AsNoTracking()
                .Include(o => o.MenuModifierGroup).ThenInclude(g => g.MenuItem)
                .Where(o => o.MenuModifierGroup.MenuItem.Location.RestaurantId == restaurantId && o.MenuModifierGroup.MenuItem.LocationId == locationId)
                .OrderBy(o => o.MenuModifierGroup.Name).ThenBy(o => o.Name)
                .ToListAsync(ct);

            var availability = await _db.MenuItemAvailabilities.AsNoTracking()
                .Include(a => a.MenuItem)
                .Where(a => a.MenuItem.Location.RestaurantId == restaurantId && a.MenuItem.LocationId == locationId)
                .OrderBy(a => a.MenuItem.Name).ThenBy(a => a.Day).ThenBy(a => a.StartTime)
                .ToListAsync(ct);

            return new MenuTables(menus, variants, groups, options, availability);
        }

        public async Task<IReadOnlyList<MenuCategory>> GetMenuCategoriesAsync(long restaurantId, long locationId, CancellationToken ct = default)
        {
            return await _db.MenuCategories.AsNoTracking()
                .Where(c => c.Location.RestaurantId == restaurantId && c.LocationId == locationId)
                .OrderBy(c => c.Name)
                .ToListAsync(ct);
        }

        public async Task AddMenuCategoryAsync(long restaurantId, long locationId, string name, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);

            // The domain checks the name, the location and that the name is new there
            RequireLocation(restaurant, locationId).AddMenuCategory(new MenuCategory(name));
            await _db.SaveChangesAsync(ct);
        }

        public async Task<bool> IsMenuCategoryNameAvailableAsync(long restaurantId, long locationId, string name, long? exceptCategoryId, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);
            var newName = (name ?? string.Empty).Trim();
            return !RequireLocation(restaurant, locationId).MenuCategories.Any(c => c.Id != exceptCategoryId
                && string.Equals(c.Name, newName, System.StringComparison.OrdinalIgnoreCase));
        }

        public async Task RenameMenuCategoryAsync(long restaurantId, long categoryId, string name, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);
            var category = RequireCategory(restaurant, categoryId);

            var newName = (name ?? string.Empty).Trim();
            if (RequireLocation(restaurant, category.LocationId).MenuCategories.Any(c => c.Id != category.Id
                    && string.Equals(c.Name, newName, System.StringComparison.OrdinalIgnoreCase)))
                throw new DomainException("This location already has a category with this name.");

            category.Update(newName);
            await _db.SaveChangesAsync(ct);
        }

        public async Task SetMenuCategoryStatusAsync(long restaurantId, long categoryId, DineBook.Domain.Enums.Status status, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);

            RequireCategory(restaurant, categoryId).SetStatus(status);
            await _db.SaveChangesAsync(ct);
        }

        public async Task DeleteMenuCategoryAsync(long restaurantId, long categoryId, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);
            var category = RequireCategory(restaurant, categoryId);

            RequireLocation(restaurant, category.LocationId).RemoveMenuCategory(category);
            await _db.SaveChangesAsync(ct);
        }

        public async Task MoveMenuItemAsync(long restaurantId, long menuItemId, long categoryId, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);

            RequireMenuItem(restaurant, menuItemId).MoveTo(RequireCategory(restaurant, categoryId));
            await _db.SaveChangesAsync(ct);
        }

        // The restaurant with its locations, categories and dishes, for category changes
        private async Task<Restaurant> LoadMenuAsync(long restaurantId, CancellationToken ct) =>
            await LoadGraphAsync(restaurantId, ct);

        public async Task<MenuItem> AddMenuItemAsync(
            long restaurantId, long locationId, string name, string description, string category, decimal price,
            CancellationToken ct = default)
        {
            var restaurant = await LoadGraphAsync(restaurantId, ct);

            // The location must be one of this restaurant's (a manager cannot add to another restaurant's location)
            var location = RequireLocation(restaurant, locationId);

            // The category is optional. A dish without one is listed under "Other".
            var categoryName = (category ?? string.Empty).Trim();

            MenuCategory menuCategory = null;
            if (categoryName.Length > 0)
            {
                menuCategory = location.MenuCategories.FirstOrDefault(c => c.Name == categoryName);

                if (menuCategory is null)
                {
                    menuCategory = new MenuCategory(categoryName);
                    location.AddMenuCategory(menuCategory);

                    // Saved first so the category has its id
                    await _db.SaveChangesAsync(ct);
                }
            }

            // The dish form has no food-type field yet: a new dish is non-vegetarian and not gluten free until it is set
            var item = new MenuItem(name, description, price, FoodType.NonVegetarian, false);
            location.AddMenuItem(item);
            menuCategory?.AddMenuItem(item);
            await _db.SaveChangesAsync(ct);

            return item;
        }

        public async Task<MenuItem> AddMenuItemToCategoryAsync(
            long restaurantId, long locationId, long categoryId, string name, string description, decimal price,
            CancellationToken ct = default)
        {
            var restaurant = await LoadGraphAsync(restaurantId, ct);
            var location = RequireLocation(restaurant, locationId);

            var menuCategory = location.MenuCategories.FirstOrDefault(c => c.Id == categoryId)
                ?? throw new DomainException("Choose a category of this location.");

            // The dish form has no food-type field yet: a new dish is non-vegetarian and not gluten free until it is set
            var item = new MenuItem(name, description, price, FoodType.NonVegetarian, false);
            location.AddMenuItem(item);
            menuCategory.AddMenuItem(item);
            await _db.SaveChangesAsync(ct);

            return item;
        }

        public async Task SetMenuItemAvailabilityAsync(long menuItemId, bool available, CancellationToken ct = default)
        {
            var item = await FindMenuItemAsync(menuItemId, ct);

            item.SetAvailability(available);
            await _db.SaveChangesAsync(ct);
        }

        private static Address CreateAddress(string street, string city, string state, string country, string zipCode) =>
            new Address(street, city, state, country, zipCode);

        private async Task<Restaurant> LoadRestaurantAsync(long restaurantId, CancellationToken ct) =>
            await LoadGraphAsync(restaurantId, ct);

        // The restaurant with its locations (settings, tables), categories and dishes, with the locations loaded
        // on each category and dish, so the domain can check them
        private async Task<Restaurant> LoadGraphAsync(long restaurantId, CancellationToken ct) =>
            await _db.Restaurants
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.TableSizes)
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.DepositRules)
                .Include(r => r.Locations).ThenInclude(l => l.Tables)
                .Include(r => r.Locations).ThenInclude(l => l.MenuCategories).ThenInclude(c => c.MenuItems)
                .Include(r => r.Locations).ThenInclude(l => l.MenuItems)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
            ?? throw new DomainException("Restaurant not found.");

        // Finds an entity that belongs to this restaurant, by id
        private static Location RequireLocation(Restaurant restaurant, long locationId) =>
            restaurant.Locations.FirstOrDefault(l => l.Id == locationId)
            ?? throw new DomainException("Location not found.");

        private static Table RequireTable(Restaurant restaurant, long tableId) =>
            restaurant.Locations.SelectMany(l => l.Tables).FirstOrDefault(t => t.Id == tableId)
            ?? throw new DomainException("Table not found.");

        private static MenuCategory RequireCategory(Restaurant restaurant, long categoryId) =>
            restaurant.Locations.SelectMany(l => l.MenuCategories).FirstOrDefault(c => c.Id == categoryId)
            ?? throw new DomainException("Menu category not found.");

        private static MenuItem RequireMenuItem(Restaurant restaurant, long menuItemId) =>
            restaurant.Locations.SelectMany(l => l.MenuItems).FirstOrDefault(i => i.Id == menuItemId)
            ?? throw new DomainException("Menu item not found.");

        // Bookings still to come on this table must fit it after the change: their party size, and the kind of room they need.
        // Bookings from the last two days are checked too, because a seated or unfinished party may still be there.
        private async Task EnsureBookingsFitTableAsync(long restaurantId, long tableId, int capacity, bool isPrivateDining, CancellationToken ct)
        {
            var since = DateTime.UtcNow.AddDays(-2);
            var bookings = await _db.Reservations.AsNoTracking()
                .Where(r => r.RestaurantId == restaurantId && r.StartsAt >= since
                            && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.PendingPayment
                                || r.Status == ReservationStatus.AwaitingManagerConfirmation || r.Status == ReservationStatus.Seated)
                            && r.HeldTables.Any(h => h.TableId == tableId))
                .Select(r => new { r.Code, r.Guests, r.Kind, r.StartsAt })
                .ToListAsync(ct);

            foreach (var booking in bookings)
            {
                var when = booking.StartsAt.ToString("d MMM HH:mm", CultureInfo.InvariantCulture);
                if (booking.Guests > capacity)
                    throw new DomainException($"Booking {booking.Code} on {when} has {booking.Guests} guests, more than this table would seat. Move that booking first.");

                if ((booking.Kind == ReservationKind.FamilyParty) != isPrivateDining)
                    throw new DomainException($"Booking {booking.Code} on {when} needs {(booking.Kind == ReservationKind.FamilyParty ? "a private dining room" : "a standard table")}. Move that booking first.");
            }
        }

        private async Task<MenuItem> FindMenuItemAsync(long menuItemId, CancellationToken ct) =>
            await _db.MenuItems.FirstOrDefaultAsync(m => m.Id == menuItemId, ct)
            ?? throw new DomainException("Menu item not found.");
    }
}
