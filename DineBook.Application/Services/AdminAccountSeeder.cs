using DineBook.Application.Security;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    /// <summary>
    /// Creates the first admin account when no admin exists yet, and adds sample menus to locations
    /// that have none. The admin email and password come from configuration (Admin:Email and
    /// Admin:Password, for example in user-secrets). The password is stored only as a hash.
    /// </summary>
    public sealed class AdminAccountSeeder(
        ApplicationDbContext db,
        IPasswordHasher hasher,
        IConfiguration configuration,
        ILogger<AdminAccountSeeder> logger)
    {
        private const string SampleMenuName = "Dinner";

        public async Task SeedAsync(CancellationToken ct = default)
        {
            if (await db.ApplicationUsers.AnyAsync(u => u.Roles.Any(r => r.Role == UserRole.Admin), ct))
                return;

            var email = (configuration["Admin:Email"]).ToLowerInvariant();
            var password = configuration["Admin:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("No admin account exists and Admin:Email or Admin:Password is not set.");
                return;
            }

            if (await db.ApplicationUsers.AnyAsync(u => u.Email == email, ct))
            {
                // The address already belongs to a non-admin account. Never change it silently.
                logger.LogWarning("Admin:Email belongs to an existing non-admin account; no admin was created.");
                return;
            }

            var admin = new ApplicationUser(
                email,
                hasher.Hash(password),
                "System",
                "Administrator",
                countryCode: CountryRules.Default,
                phone: null);

            // An admin has a role and no restaurant
            admin.AddRole(new ApplicationUserRole(UserRole.Admin));

            db.ApplicationUsers.Add(admin);
            await db.SaveChangesAsync(ct);

            logger.LogInformation("First admin account created.");
        }

        /// <summary>
        /// Adds a sample menu to every location that does not have one yet. It fills all menu tables:
        /// menu, categories, dishes, sizes (variants), choice groups, choice options and availability windows.
        /// Dish names already on a location are skipped, so running it again adds nothing.
        /// Development only: call it after the sample restaurants exist.
        /// </summary>
        public async Task SeedSampleMenusAsync(CancellationToken ct = default)
        {
            var locations = await db.Locations.ToListAsync(ct);
            var added = 0;

            foreach (var location in locations)
            {
                if (await db.Menus.AnyAsync(m => m.LocationId == location.Id && m.Name == SampleMenuName, ct))
                    continue;

                var existingNames = await db.MenuItems.AsNoTracking()
                    .Where(m => m.LocationId == location.Id)
                    .Select(m => m.Name)
                    .ToListAsync(ct);

                var menu = new Menu(SampleMenuName);
                location.AddMenu(menu);

                var categories = new Dictionary<string, MenuCategory>(StringComparer.OrdinalIgnoreCase);
                foreach (var name in SampleCategories)
                {
                    var category = new MenuCategory(name);
                    location.AddMenuCategory(category);
                    categories[name] = category;
                }

                foreach (var dish in SampleDishes)
                {
                    if (existingNames.Contains(dish.Name, StringComparer.OrdinalIgnoreCase))
                        continue;

                    var item = new MenuItem(dish.Name, dish.Description, dish.Price, dish.FoodType, dish.GlutenFree);

                    foreach (var (name, price) in dish.Sizes)
                        item.AddVariant(new MenuItemVariant(name, price));

                    foreach (var group in dish.Choices)
                    {
                        var modifierGroup = new MenuModifierGroup(group.Name, group.Min, group.Max);
                        foreach (var (name, price) in group.Options)
                            modifierGroup.AddOption(new MenuModifierOption(name, price));
                        item.AddModifierGroup(modifierGroup);
                    }

                    foreach (var (day, start, end) in dish.Windows)
                        item.AddAvailability(new MenuItemAvailability(day, start, end));

                    categories[dish.Category].AddMenuItem(item);
                    location.AddMenuItem(item);
                    added++;
                }

                await db.SaveChangesAsync(ct);

                // Categories and the menu now have ids and locations, so each category can be filed under the menu
                foreach (var category in categories.Values)
                    menu.AddCategory(category);

                await db.SaveChangesAsync(ct);
            }

            if (added > 0)
                logger.LogInformation("Sample menus added: {Count} dishes.", added);
        }

        private static readonly string[] SampleCategories = ["Starters", "Mains", "Desserts"];

        private static readonly (DayOfWeek, TimeOnly, TimeOnly)[] DinnerEveryDay = AllDays(new TimeOnly(18, 0), new TimeOnly(23, 0));
        private static readonly (DayOfWeek, TimeOnly, TimeOnly)[] LunchEveryDay = AllDays(new TimeOnly(12, 0), new TimeOnly(15, 0));

        private static readonly SampleDish[] SampleDishes =
        [
            new("Veg Samosa", "Crisp pastry filled with spiced potato and peas.", 120m, "Starters", FoodType.Vegetarian, false,
                [], [new("Chutney", 0, 2, [("Mint", 0m), ("Tamarind", 10m), ("Garlic", 15m)])], []),

            new("Chicken Tikka", "Chargrilled chicken marinated in yoghurt and spices.", 340m, "Starters", FoodType.NonVegetarian, false,
                [], [new("Spice level", 1, 1, [("Mild", 0m), ("Medium", 0m), ("Hot", 0m)])], DinnerEveryDay),

            new("Paneer Butter Masala", "Cottage cheese in a rich tomato and butter gravy.", 280m, "Mains", FoodType.Vegetarian, false,
                [("Half", 180m), ("Full", 280m)], [new("Extras", 0, 3, [("Extra paneer", 60m), ("Extra butter", 20m)])], []),

            new("Chicken Biryani", "Basmati rice layered with spiced chicken and saffron.", 360m, "Mains", FoodType.NonVegetarian, false,
                [], [new("Raita", 0, 1, [("Boondi raita", 40m), ("Cucumber raita", 40m)])], LunchEveryDay),

            new("Dal Tadka", "Yellow lentils tempered with cumin and garlic.", 220m, "Mains", FoodType.Vegan, true,
                [("Single", 220m), ("Family", 420m)], [], []),

            new("Gulab Jamun", "Milk dumplings soaked in rose syrup.", 120m, "Desserts", FoodType.Eggetarian, true,
                [], [], []),
        ];

        private sealed record SampleDish(
            string Name,
            string Description,
            decimal Price,
            string Category,
            FoodType FoodType,
            bool GlutenFree,
            (string, decimal)[] Sizes,
            SampleChoice[] Choices,
            (DayOfWeek, TimeOnly, TimeOnly)[] Windows);

        private sealed record SampleChoice(string Name, int Min, int Max, (string, decimal)[] Options);

        private static (DayOfWeek, TimeOnly, TimeOnly)[] AllDays(TimeOnly start, TimeOnly end) =>
            Enum.GetValues<DayOfWeek>().Select(day => (day, start, end)).ToArray();
    }
}
