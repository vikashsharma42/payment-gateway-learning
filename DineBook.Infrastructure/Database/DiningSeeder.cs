using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Helpers;
using DineBook.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Infrastructure.Database
{
    /// <summary>
    /// Adds sample restaurants, tables and menus when they are missing. Development only.
    /// Menus are added one dish at a time, by name, so running this on an existing database adds only the
    /// dishes that are missing. A dish that was removed from a menu is not added back.
    /// </summary>
    // One Cashfree account for the sample restaurants. The secret is already encrypted.
    public sealed record SeedCashfreeKeys(string AppId, string ProtectedSecretKey);

    public static class DiningSeeder
    {
        // One sample dish. A null category means the dish has no category and is listed under "Other".
        private sealed record SampleDish(string Name, string Description, string Category, decimal Price, string PhotoSeed);

        private static readonly SampleDish[] SpiceRouteMenu =
        [
            // Paneer appears under several categories: starters, gravies, rolls, breads
            new("Paneer Tikka", "Char-grilled cottage cheese with mint chutney", "Starters", 280m, "paneer-tikka"),
            new("Paneer Pakora", "Gram-flour fritters filled with cottage cheese", "Starters", 200m, "paneer-pakora"),
            new("Paneer Bhurji", "Scrambled cottage cheese with onion and tomato", "Starters", 240m, "paneer-bhurji"),
            new("Paneer Butter Masala", "Cottage cheese in a tomato and cashew gravy", "Mains", 340m, "paneer-butter-masala"),
            new("Palak Paneer", "Cottage cheese in a spiced spinach gravy", "Mains", 320m, "palak-paneer"),
            new("Dal Makhani", "Black lentils slow-cooked overnight with butter and cream", "Mains", 320m, "dal-makhani"),
            new("Veg Biryani", "Basmati rice with vegetables, saffron and fried onion", "Rice", 300m, "veg-biryani"),
            new("Jeera Rice", "Basmati rice tempered with cumin", "Rice", 140m, "jeera-rice"),
            new("Paneer Kathi Roll", "Paneer, onion and peppers rolled in a paratha", "Rolls", 220m, "paneer-kathi-roll"),
            new("Soya Tikka Roll", "Spiced soya chunks with onion in a paratha", "Rolls", 200m, "soya-tikka-roll"),
            new("Paneer Paratha", "Whole-wheat flatbread stuffed with spiced cottage cheese", "Breads", 180m, "paneer-paratha"),
            new("Garlic Naan", "Tandoor-baked bread with garlic and butter", "Breads", 60m, "garlic-naan"),
            new("Butter Naan", "Soft tandoor bread brushed with butter", "Breads", 50m, "butter-naan"),
            new("Tandoori Roti", "Whole-wheat bread from the tandoor", "Breads", 35m, "tandoori-roti"),
            new("Sweet Lassi", "Chilled yoghurt drink with sugar", "Drinks", 120m, "sweet-lassi"),
            new("Mango Lassi", "Yoghurt blended with Alphonso mango", "Drinks", 150m, "mango-lassi"),
            new("Gulab Jamun", "Milk dumplings soaked in rose syrup", "Desserts", 120m, "gulab-jamun"),
            new("Pistachio Kulfi", "Slow-set Indian ice cream with pistachio", "Desserts", 130m, "kulfi"),
            new("Masala Papad", "Roasted papad with onion, tomato and chilli", null, 60m, "masala-papad"),
            new("Mint Raita", "Yoghurt with mint and roasted cumin", null, 80m, "mint-raita"),
            new("Green Salad", "Cucumber, onion, tomato and lemon", null, 90m, "green-salad"),
            new("Onion Pakora", "Crisp onion fritters", null, 110m, "onion-pakora"),
        ];

        private static readonly SampleDish[] ChaiMenu =
        [
            new("Masala Chai", "Spiced milk tea", "Drinks", 40m, "masala-chai"),
            new("Filter Coffee", "South Indian coffee, strong and frothy", "Drinks", 60m, "filter-coffee"),
            new("Cold Coffee", "Chilled coffee with milk and ice cream", "Drinks", 150m, "cold-coffee"),
            new("Hot Chocolate", "Dark chocolate in hot milk", "Drinks", 140m, "hot-chocolate"),
            new("Lemon Iced Tea", "Black tea with lemon and mint", "Drinks", 120m, "lemon-iced-tea"),
            new("Mango Smoothie", "Seasonal mango with yoghurt", "Drinks", 160m, "mango-smoothie"),
            new("Veg Sandwich", "Grilled vegetables on toast", "Snacks", 150m, "veg-sandwich"),
            new("Paneer Sandwich", "Grilled cottage cheese and peppers on toast", "Snacks", 170m, "paneer-sandwich"),
            new("Paneer Toast", "Spiced cottage cheese on buttered bread", "Snacks", 160m, "paneer-toast"),
            new("Paneer Puff", "Flaky puff pastry with spiced cottage cheese", "Snacks", 80m, "paneer-puff"),
            new("Paneer Wrap", "Cottage cheese, onion and lettuce in a tortilla", "Snacks", 190m, "paneer-wrap"),
            new("Cheese Toast", "Melted cheese on toasted bread", "Snacks", 130m, "cheese-toast"),
            new("Samosa", "Potato and pea samosa with mint chutney", "Snacks", 40m, "samosa"),
            new("Vada Pav", "Spiced potato fritter in a bun", "Snacks", 50m, "vada-pav"),
            new("Chocolate Brownie", "Warm brownie with chocolate sauce", "Desserts", 120m, "brownie"),
            new("New York Cheesecake", "Baked cheesecake with berry compote", "Desserts", 220m, "cheesecake"),
            new("Butter Cookies", "Pack of six crisp butter cookies", "Desserts", 90m, "butter-cookies"),
            new("Bread Pakora", "Bread stuffed with spiced potato and fried", null, 60m, "bread-pakora"),
            new("Chilli Potato", "Crisp potato tossed with green chilli and garlic", null, 140m, "chilli-potato"),
            new("Fresh Fruit Bowl", "Seasonal fruit with honey and lemon", null, 180m, "fruit-bowl"),
            new("Bottled Water", "500 ml still water", null, 30m, "bottled-water"),
        ];

        // Larger sample tables, so every location can take any party size up to the default online limit of 10
        private static readonly (string Label, int Capacity)[] GroupTables =
        [
            ("G1", 4),
            ("G2", 4),
            ("G3", 6),
            ("G4", 8),
            ("G5", 10),
        ];

        // The standard booking limits. New sample locations use them, and so do locations that have no settings yet.
        public static LocationBookingPolicy StandardBookingPolicy() => LocationBookingPolicy.Create(9, 10, 40, 20, 40, 4, 1500m,
            [new TableSizeOption(2, 400m), new TableSizeOption(3, 500m), new TableSizeOption(4, 600m), new TableSizeOption(6, 800m), new TableSizeOption(8, 1000m), new TableSizeOption(10, 1200m)],
            [
                new DepositRuleOption(ReservationKind.Standard, 1, 9, 1500m, 40m, 20m),
                new DepositRuleOption(ReservationKind.FamilyParty, 10, 40, 8000m, 20m, 25m)
            ]);

        // Gives each location that has no booking settings the standard limits. Returns how many were given them.
        public static async Task<int> AddMissingBookingSettingsAsync(ApplicationDbContext db, CancellationToken ct = default)
        {
            var locations = await db.Locations.Include(l => l.LocationSettings)
                .Where(l => !l.LocationSettings.Any())
                .ToListAsync(ct);

            var policy = StandardBookingPolicy();
            foreach (var location in locations)
                location.ApplyBookingPolicy(policy);

            if (locations.Count > 0)
                await db.SaveChangesAsync(ct);

            return locations.Count;
        }

        public static async Task SeedAsync(ApplicationDbContext db, SeedCashfreeKeys sandbox, SeedCashfreeKeys production, CancellationToken ct = default)
        {
            if (!await db.Restaurants.AnyAsync(ct))
            {
                // Features and both Cashfree key pairs are NOT NULL columns. The keys come from the developer's own configuration
                // (or a placeholder), and the samples always start in sandbox.
                ArgumentNullException.ThrowIfNull(sandbox);
                ArgumentNullException.ThrowIfNull(production);

                var spiceRoute = new Restaurant("Spice Route", new TimeOnly(12, 0), new TimeOnly(23, 30),
                    "Asha Rao", "1234567809", "Spice Route is a popular restaurant known for its delicious North Indian cuisine.", "spiceroute@example.com", "GST",
                    Restaurant.DefaultTaxPercent, Restaurant.DefaultSystemAccessFee,
                    [Cuisine.NorthIndian], [], true);
                // Domain order: sandbox environment, sandbox secret, sandbox app id, then production environment, production app id, production secret
                spiceRoute.SetPaymentGatewaySecrets(
                    "sandbox", sandbox.ProtectedSecretKey, sandbox.AppId,
                    "production", production.AppId, production.ProtectedSecretKey);
                var seedPolicy = StandardBookingPolicy();

                var spiceMain = new Location("Main", "+911100000001", "main.spiceroute@example.com");
                spiceMain.UpdateAddress(new Address("12 Sample Street", "Sample City", "Sample State", "India", "110001"));
                spiceMain.ApplyBookingPolicy(seedPolicy);
                spiceRoute.AddLocation(spiceMain);
                var spiceSouth = new Location("South", "+911100000002", "south.spiceroute@example.com");
                spiceSouth.UpdateAddress(new Address("8 Sample Road", "Sample City", "Sample State", "India", "110049"));
                spiceSouth.ApplyBookingPolicy(seedPolicy);
                spiceRoute.AddLocation(spiceSouth);

                var chai = new Restaurant("Chai & Co.", new TimeOnly(8, 0), new TimeOnly(22, 0),
                    "Vikram Mehta", "1234567890", "Chai & Co. is a cozy tea house serving the best chai in town.", "chaiandco@example.com", "GST",
                    Restaurant.DefaultTaxPercent, Restaurant.DefaultSystemAccessFee,
                    [Cuisine.NorthIndian], [], true);
                // Domain order: sandbox environment, sandbox secret, sandbox app id, then production environment, production app id, production secret
                chai.SetPaymentGatewaySecrets(
                    "sandbox", sandbox.ProtectedSecretKey, sandbox.AppId,
                    "production", production.AppId, production.ProtectedSecretKey);
                var chaiMainLocation = new Location("Main", "+911100000003", "main.chaiandco@example.com");
                chaiMainLocation.UpdateAddress(new Address("45 Sample Lane", "Sample City", "Sample State", "India", "110016"));
                chaiMainLocation.ApplyBookingPolicy(seedPolicy);
                chai.AddLocation(chaiMainLocation);

                db.Restaurants.AddRange(spiceRoute, chai);
                await db.SaveChangesAsync(ct);

                // Locations have ids now, so tables can be placed at them
                var spice = await db.Restaurants.Include(r => r.Locations).SingleAsync(r => r.Name == "Spice Route", ct);
                var chaiCo = await db.Restaurants.Include(r => r.Locations).SingleAsync(r => r.Name == "Chai & Co.", ct);

                var main = spice.Locations.Single(l => l.Name == "Main");
                var south = spice.Locations.Single(l => l.Name == "South");
                var chaiMain = chaiCo.Locations.Single(l => l.Name == "Main");

                spice.AddTable(main, new Table("T1", 2));
                spice.AddTable(main, new Table("T2", 2));
                spice.AddTable(main, new Table("T3", 4));
                spice.AddTable(south, new Table("T1", 6));

                chaiCo.AddTable(chaiMain, new Table("A1", 2));
                chaiCo.AddTable(chaiMain, new Table("A2", 4));

                await db.SaveChangesAsync(ct);
            }

            await SeedGroupTablesAsync(db, "Spice Route", ct);
            await SeedGroupTablesAsync(db, "Chai & Co.", ct);

            await SeedMenuAsync(db, "Spice Route", SpiceRouteMenu, ct);
            await SeedMenuAsync(db, "Chai & Co.", ChaiMenu, ct);
        }

        // Runs on new and existing databases. A label already used at a location is skipped, removed tables included,
        // so running again adds nothing and a table the staff removed is not added back.
        private static async Task SeedGroupTablesAsync(ApplicationDbContext db, string restaurantName, CancellationToken ct)
        {
            var restaurant = await db.Restaurants.Include(r => r.Locations)
                .Include(r => r.Locations).ThenInclude(l => l.Tables)
                .SingleAsync(r => r.Name == restaurantName, ct);

            foreach (var location in restaurant.Locations)
            {
                var existing = await db.Tables.IgnoreQueryFilters().AsNoTracking()
                    .Where(t => t.LocationId == location.Id)
                    .Select(t => t.Label)
                    .ToListAsync(ct);

                foreach (var (label, capacity) in GroupTables)
                {
                    if (!existing.Contains(label, StringComparer.OrdinalIgnoreCase))
                        restaurant.AddTable(location, new Table(label, capacity));
                }
            }

            await db.SaveChangesAsync(ct);
        }

        private static async Task SeedMenuAsync(ApplicationDbContext db, string restaurantName, IEnumerable<SampleDish> dishes, CancellationToken ct)
        {
            // The back-references to Location are filled in automatically, so they are not included
            var restaurant = await db.Locations.Include(l => l.MenuItems)
                .Include(l => l.MenuCategories)
                .Where(l => l.Restaurant.Name == restaurantName)
                .AsSplitQuery()
                .ToListAsync(ct);

            // Each location has its own menu, so the sample dishes are added to every location
            foreach (var location in restaurant)
            {
                // Every name already on this location's menu, so a dish is not added twice
                var existing = await db.MenuItems.AsNoTracking()
                    .Where(m => m.LocationId == location.Id)
                    .Select(m => m.Name)
                    .ToListAsync(ct);

                foreach (var dish in dishes)
                {
                    if (existing.Contains(dish.Name))
                        continue;

                    await AddDishAsync(db, location, dish, ct);
                }
            }
        }

        private static async Task AddDishAsync(ApplicationDbContext db, Location location, SampleDish dish, CancellationToken ct)
        {
            MenuCategory category = null;

            if (!string.IsNullOrWhiteSpace(dish.Category))
            {
                category = location.MenuCategories.FirstOrDefault(c => ReferenceEquals(c.Location, location) && c.Name == dish.Category);
                if (category is null)
                {
                    // The category must be saved first: a dish is filed under the category's id
                    category = new MenuCategory(dish.Category);
                    location.AddMenuCategory(category);
                    await db.SaveChangesAsync(ct);
                }
            }

            var imageUrl = $"/img/dishes/{dish.PhotoSeed}.webp";
            // The sample data has no diet field. Dishes whose name starts with "Veg " are vegetarian; the rest are non-vegetarian.
            var foodType = dish.Name.StartsWith("Veg ", StringComparison.Ordinal) ? FoodType.Vegetarian : FoodType.NonVegetarian;
            var menuItem = new MenuItem(dish.Name, dish.Description, dish.Price, foodType, isGlutenFree: false);
            location.AddMenuItem(menuItem);
            menuItem.UpdateImage(imageUrl);
            await db.SaveChangesAsync(ct);
        }
    }
}
