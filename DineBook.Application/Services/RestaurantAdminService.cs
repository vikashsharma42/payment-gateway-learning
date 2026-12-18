using DineBook.Application.Paging;
using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.ValueObjects;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DineBook.Domain.Helpers;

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
            // The web address is free or made unique here, because that needs the database.
            var baseSlug = RestaurantSlug.FromName(name);
            var chosenSlug = (request.Slug ?? string.Empty).Trim().ToLowerInvariant();
            string slug;
            if (chosenSlug.Length > 0)
            {
                if (await _db.Restaurants.AnyAsync(r => r.Slug == chosenSlug, ct))
                    throw new DomainException("Another restaurant already uses this web address.");
                slug = chosenSlug;
            }
            else
            {
                slug = baseSlug;
                for (var number = 2; await _db.Restaurants.AnyAsync(r => r.Slug == slug, ct); number++)
                {
                    slug = RestaurantSlug.WithSuffix(baseSlug, number);
                }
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
                ParseCuisines(request.Cuisines),
                ParseAmenities(request.Amenities),
                request.IsOpen,
                SandboxEnvironment,
                account.SandboxAppId?.Trim(),
                EncryptNewKey(SandboxEnvironment, account.SandboxSecretKey),
                ProductionEnvironment,
                account.ProductionAppId?.Trim(),
                EncryptNewKey(ProductionEnvironment, account.ProductionSecretKey));

            var address = CreateAddress(request.Street, request.City, request.State, request.Country, request.ZipCode);
            var location = new Location(request.LocationName, request.LocationPhone, request.LocationEmail);
            location.UpdateAddress(address);
            restaurant.AddLocation(location);

            if (request.Tables is null || request.Tables.Count == 0)
                throw new DomainException("Add at least one table to the first location.");

            _db.Restaurants.Add(restaurant);
            await _db.SaveChangesAsync(ct);

            // The location has its id now: add its tables, then its menu (categories first, so the dishes can point at them)
            var location = restaurant.Locations.Single();

            foreach (var table in request.Tables)
                restaurant.AddTable(location, new Table(table.Label, table.Capacity, table.IsPrivateDining));
            await _db.SaveChangesAsync(ct);

            var dishes = request.Menu ?? Array.Empty<NewMenuDishRequest>();
            var categoryNames = dishes
                .Select(d => (d.Category ?? string.Empty).Trim())
                .Where(c => c.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            foreach (var categoryName in categoryNames)
                restaurant.AddMenuCategory(location, new MenuCategory(categoryName));
            await _db.SaveChangesAsync(ct);

            foreach (var dish in dishes)
            {
                var categoryName = (dish.Category ?? string.Empty).Trim();
                var category = categoryName.Length == 0
                    ? null
                    : restaurant.MenuCategories.First(c => ReferenceEquals(c.Location, location)
                        && string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase));
                var dishItem = new MenuItem(dish.Name, dish.Description, dish.Price);
                location.AddMenuItem(dishItem);
                category?.AddMenuItem(dishItem);
            }
            await _db.SaveChangesAsync(ct);

            return restaurant;
        }

        public async Task SetPaymentAccountAsync(long restaurantId, PaymentAccountRequest account, CancellationToken ct = default)
        {
            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            ApplyPaymentAccount(restaurant, account);
            await _db.SaveChangesAsync(ct);
        }

        // The restaurant keeps a sandbox key pair and a production key pair, so both are sent on every save.
        private void ApplyPaymentAccount(Restaurant restaurant, PaymentAccountRequest account)
        {
            if (account is null)
                throw new DomainException("A Cashfree payment account is required.");

            var sandbox = ResolveKeys(SandboxEnvironment, account.SandboxAppId, account.SandboxSecretKey,
                restaurant.SandboxAppId, restaurant.SandboxSecretKeyEncrypted);
            var production = ResolveKeys(ProductionEnvironment, account.ProductionAppId, account.ProductionSecretKey,
                restaurant.ProductionAppId, restaurant.ProductionSecretKeyEncrypted);

            restaurant.Update(
                restaurant.Name, restaurant.OpensAt, restaurant.ClosesAt,
                restaurant.OwnerName, restaurant.Phone, restaurant.Description,
                restaurant.Email, restaurant.TaxType,
                restaurant.TaxPercent, restaurant.SystemAccessFee,
                restaurant.Cuisines.ToList(), restaurant.Amenities.ToList(), restaurant.IsActive,
                SandboxEnvironment, sandbox.AppId, sandbox.SecretKeyEncrypted,
                ProductionEnvironment, production.AppId, production.SecretKeyEncrypted);
        }

        // An environment needs an app id. A new secret is encrypted here. A blank secret keeps the stored one,
        // and only while the app id is the stored one.
        private (string AppId, string SecretKeyEncrypted) ResolveKeys(string environment, string appId, string secretKey,
            string storedAppId, string storedSecretKeyEncrypted)
        {
            var id = (appId ?? string.Empty).Trim();
            var secret = (secretKey ?? string.Empty).Trim();

            if (id.Length == 0)
                throw new DomainException($"Enter the {environment} app id and secret key.");

            if (secret.Length == 0)
            {
                if (!string.Equals(id, storedAppId, StringComparison.Ordinal))
                    throw new DomainException($"Enter the {environment} secret key for this app id.");

                return (id, storedSecretKeyEncrypted);
            }

            return (id, _secrets.Protect(secret));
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
            location.UpdateAddress(CreateAddress(request.Street, request.City, request.State, request.Country, request.ZipCode));
            restaurant.AddLocation(location);
            await _db.SaveChangesAsync(ct);

            return location;
        }

        public async Task SetLocationActiveAsync(long restaurantId, long locationId, bool active, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            restaurant.SetLocationActive(RequireLocation(restaurant, locationId), active);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateLocationContactAsync(long restaurantId, long locationId, string phone, string email, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);
            restaurant.UpdateLocationContact(RequireLocation(restaurant, locationId), phone, email);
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
                restaurant.Cuisines.ToList(), restaurant.Amenities.ToList(), restaurant.IsActive,
                restaurant.SandboxEnvironment, restaurant.SandboxAppId, restaurant.SandboxSecretKeyEncrypted,
                restaurant.ProductionEnvironment, restaurant.ProductionAppId, restaurant.ProductionSecretKeyEncrypted);
        }

        private const string SandboxEnvironment = "sandbox";
        private const string ProductionEnvironment = "production";

        private static IList<Cuisine> ParseCuisines(IEnumerable<string> values) =>
            (values ?? Array.Empty<string>()).Select(v => Enum.Parse<Cuisine>(v.Trim(), ignoreCase: true)).ToList();

        private static IList<Amenity> ParseAmenities(IEnumerable<string> values) =>
            (values ?? Array.Empty<string>()).Select(v => Enum.Parse<Amenity>(v.Trim(), ignoreCase: true)).ToList();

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

            restaurant.SetLocationBookingPolicy(RequireLocation(restaurant, locationId), policy);
            await _db.SaveChangesAsync(ct);
        }

        public async Task SetTablePrivateDiningAsync(long restaurantId, long tableId, bool isPrivateDining, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            var table = RequireTable(restaurant, tableId);
            restaurant.SetTablePrivateDining(table, isPrivateDining);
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

        public async Task SetDefaultLocationAsync(long restaurantId, long locationId, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);
            var target = RequireLocation(restaurant, locationId);
            if (!target.IsActive)
                throw new DomainException("Open the location before making it the default.");

            foreach (var location in restaurant.Locations)
            {
                if (location.Id == target.Id)
                    location.MakeDefault();
                else
                    location.ClearDefault();
            }

            await _db.SaveChangesAsync(ct);
        }

        public async Task ChangeLocationSlugAsync(long restaurantId, long locationId, string slug, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            restaurant.ChangeLocationSlug(RequireLocation(restaurant, locationId), slug);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                throw new DomainException("That web address is already used by another location of this restaurant.");
            }
        }

        public async Task ChangeTableCapacityAsync(long restaurantId, long tableId, int capacity, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);

            // The restaurant checks the size against the table's location
            var table = RequireTable(restaurant, tableId);
            restaurant.ChangeTableCapacity(table, capacity);
            await EnsureBookingsFitTableAsync(restaurantId, tableId, capacity, table.IsPrivateDining, ct);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateMenuItemAsync(long restaurantId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct = default)
        {
            var item = await _db.MenuItems
                .FirstOrDefaultAsync(m => m.Id == menuItemId && m.Location.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Menu item not found.");

            item.UpdateDetails(name, description);
            item.ChangePrice(price);
            item.ChangeImage(imageUrl);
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

            // A booking keeps its table, so a table with bookings that have not finished cannot be removed.
            // A day of margin covers bookings still on their way to being seated, and the restaurant's own timezone.
            var from = DateTime.UtcNow.AddDays(-1);
            var hasOpenBookings = await _db.Reservations.AsNoTracking().AnyAsync(r =>
                r.RestaurantId == restaurantId
                && r.StartsAt >= from
                && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Seated
                    || r.Status == ReservationStatus.PendingPayment || r.Status == ReservationStatus.AwaitingManagerConfirmation)
                && r.HeldTables.Any(h => h.TableId == tableId), ct);

            if (hasOpenBookings)
                throw new DomainException($"Table {table.Label} has bookings that are not finished. Move them to another table before removing it.");

            table.Deactivate();
            await _db.SaveChangesAsync(ct);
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

        public async Task<IReadOnlyList<MenuCategory>> GetMenuCategoriesAsync(long restaurantId, long locationId, CancellationToken ct = default)
        {
            return await _db.MenuCategories.AsNoTracking()
                .Where(c => c.RestaurantId == restaurantId && c.LocationId == locationId)
                .OrderBy(c => c.Name)
                .ToListAsync(ct);
        }

        public async Task AddMenuCategoryAsync(long restaurantId, long locationId, string name, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);

            // The domain checks the name, the location and that the name is new there
            restaurant.AddMenuCategory(RequireLocation(restaurant, locationId), new MenuCategory(name));
            await _db.SaveChangesAsync(ct);
        }

        public async Task RenameMenuCategoryAsync(long restaurantId, long categoryId, string name, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);
            var category = restaurant.MenuCategories.FirstOrDefault(c => c.Id == categoryId)
                ?? throw new DomainException("Menu category not found.");

            var newName = (name ?? string.Empty).Trim();
            if (restaurant.MenuCategories.Any(c => c.Id != category.Id && c.LocationId == category.LocationId
                    && string.Equals(c.Name, newName, System.StringComparison.OrdinalIgnoreCase)))
                throw new DomainException("This location already has a category with this name.");

            category.Update(newName);
            await _db.SaveChangesAsync(ct);
        }

        public async Task MoveMenuItemAsync(long restaurantId, long menuItemId, long categoryId, CancellationToken ct = default)
        {
            var restaurant = await LoadMenuAsync(restaurantId, ct);

            restaurant.MoveMenuItem(RequireMenuItem(restaurant, menuItemId), RequireCategory(restaurant, categoryId));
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
                menuCategory = restaurant.MenuCategories
                    .FirstOrDefault(c => ReferenceEquals(c.Location, location) && c.Name == categoryName);

                if (menuCategory is null)
                {
                    menuCategory = new MenuCategory(categoryName);
                    restaurant.AddMenuCategory(location, menuCategory);

                    // Saved first so the category has its id
                    await _db.SaveChangesAsync(ct);
                }
            }

            var item = new MenuItem(name, description, price);
            location.AddMenuItem(item);
            menuCategory?.AddMenuItem(item);
            await _db.SaveChangesAsync(ct);

            return item;
        }

        public async Task SetMenuItemAvailabilityAsync(long menuItemId, bool available, CancellationToken ct = default)
        {
            var item = await FindMenuItemAsync(menuItemId, ct);

            item.SetAvailability(available);
            await _db.SaveChangesAsync(ct);
        }

        public async Task RemoveMenuItemAsync(long menuItemId, CancellationToken ct = default)
        {
            var item = await FindMenuItemAsync(menuItemId, ct);

            item.Remove();
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateRestaurantAsync(long restaurantId, UpdateRestaurantRequest request, CancellationToken ct = default)
        {
            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            var name = (request.Name ?? string.Empty).Trim();
            if (await _db.Restaurants.AnyAsync(r => r.Name == name && r.Id != restaurantId, ct))
                throw new DomainException("Another restaurant already has this name.");

            // The stored Cashfree secrets are passed as null, so they are kept; ApplyPaymentAccount then sets the account
            restaurant.Update(
                name, request.OpensAt, request.ClosesAt,
                request.OwnerName, request.Phone, request.Description,
                request.Email, request.TaxType,
                request.TaxPercent, request.SystemAccessFee,
                ParseCuisines(request.Cuisines), ParseAmenities(request.Amenities), request.IsOpen,
                restaurant.SandboxEnvironment, restaurant.SandboxAppId, restaurant.SandboxSecretKeyEncrypted,
                restaurant.ProductionEnvironment, restaurant.ProductionAppId, restaurant.ProductionSecretKeyEncrypted);

            ApplyPaymentAccount(restaurant, request.PaymentAccount);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateLocationDetailsAsync(long restaurantId, long locationId, string name, string street, string city, string state, string country, string zipCode, string phone, string email, CancellationToken ct = default)
        {
            var restaurant = await LoadRestaurantAsync(restaurantId, ct);
            var location = restaurant.Locations.FirstOrDefault(l => l.Id == locationId)
                ?? throw new DomainException("Location not found.");

            location.UpdateAddress(CreateAddress(street, city, state, country, zipCode));
            location.Update(name, phone, email);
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
                .Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.TableSizes)
                .Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.DepositRules)
                .Include(r => r.Locations).ThenInclude(l => l.Tables)
                .Include(r => r.MenuCategories).ThenInclude(c => c.Location)
                .Include(r => r.MenuCategories).ThenInclude(c => c.MenuItems).ThenInclude(i => i.Location)
                .Include(r => r.MenuItems).ThenInclude(i => i.Location)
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
            restaurant.MenuCategories.FirstOrDefault(c => c.Id == categoryId)
            ?? throw new DomainException("Menu category not found.");

        private static MenuItem RequireMenuItem(Restaurant restaurant, long menuItemId) =>
            restaurant.MenuItems.FirstOrDefault(i => i.Id == menuItemId)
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
