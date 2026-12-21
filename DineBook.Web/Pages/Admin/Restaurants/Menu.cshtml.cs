using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    // Menu of one restaurant, location by location. Admins can reach every location, so no location check beyond the restaurant.
    public class MenuModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public MenuModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        public Restaurant Restaurant { get; private set; }

        public Location CurrentLocation { get; private set; }

        // Tabs in the order the page shows them
        public static readonly string[] Sections =
        {
            "categories", "items", "menus", "variants", "modifier-groups", "modifier-options", "availability"
        };

        public string View { get; private set; } = "categories";

        public MenuTables Tables { get; private set; } = new(Array.Empty<Menu>(), Array.Empty<MenuItemVariant>(),
            Array.Empty<MenuModifierGroup>(), Array.Empty<MenuModifierOption>(), Array.Empty<MenuItemAvailability>());

        // "all" (default), "active" or "inactive"
        public string Filter { get; private set; } = "all";

        public string Search { get; private set; } = string.Empty;

        // The category row open for editing, if any
        public long? EditId { get; private set; }

        public IReadOnlyList<MenuCategory> Categories { get; private set; } = Array.Empty<MenuCategory>();

        public IReadOnlyList<MenuCategory> VisibleCategories { get; private set; } = Array.Empty<MenuCategory>();

        public IReadOnlyList<MenuItem> Items { get; private set; } = Array.Empty<MenuItem>();

        public int DishCount(long categoryId) => Items.Count(i => i.MenuCategoryId == categoryId);

        public int TotalCategoryCount => Categories.Count;

        public int ActiveCategoryCount => Categories.Count(c => c.Status == DineBook.Domain.Enums.Status.Active);

        public int InactiveCategoryCount => Categories.Count(c => c.Status == DineBook.Domain.Enums.Status.Inactive);

        public async Task<IActionResult> OnGetAsync(long id, long? locationId, string view, string filter, string q, long? editId, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            View = Sections.FirstOrDefault(s => string.Equals(s, view, StringComparison.OrdinalIgnoreCase)) ?? "categories";
            Filter = filter is "active" or "inactive" ? filter : "all";
            Search = (q ?? string.Empty).Trim();
            EditId = editId;

            CurrentLocation = Restaurant.Locations.OrderBy(l => l.Id).FirstOrDefault(l => l.Id == locationId)
                              ?? Restaurant.Locations.OrderByDescending(l => l.IsDefault).ThenBy(l => l.Id).FirstOrDefault();

            if (CurrentLocation is not null)
            {
                Categories = await _admin.GetMenuCategoriesAsync(Restaurant.Id, CurrentLocation.Id, ct);
                Items = await _admin.GetMenuAsync(Restaurant.Id, CurrentLocation.Id, ct);
                Tables = await _admin.GetMenuTablesAsync(Restaurant.Id, CurrentLocation.Id, ct);

                var filtered = Categories.AsEnumerable();
                if (Filter == "active") filtered = filtered.Where(c => c.Status == DineBook.Domain.Enums.Status.Active);
                if (Filter == "inactive") filtered = filtered.Where(c => c.Status == DineBook.Domain.Enums.Status.Inactive);
                if (Search.Length > 0) filtered = filtered.Where(c => c.Name.Contains(Search, StringComparison.OrdinalIgnoreCase));
                VisibleCategories = filtered.ToList();
            }

            return Page();
        }

        // ----- Categories -----

        public async Task<IActionResult> OnPostAddCategoryAsync(long id, long locationId, string name, CancellationToken ct)
        {
            await _admin.AddMenuCategoryAsync(id, locationId, (name ?? string.Empty).Trim(), ct);
            ToastSuccess("Category added.");
            return RedirectToCategories(id, locationId);
        }

        // Saves the row opened with the edit icon: name and status
        public async Task<IActionResult> OnPostSaveCategoryAsync(long id, long locationId, long categoryId, string name, bool isActive, CancellationToken ct)
        {
            await EnsureInLocationAsync(id, locationId, categoryId, ct);
            await _admin.RenameMenuCategoryAsync(id, categoryId, (name ?? string.Empty).Trim(), ct);
            await _admin.SetMenuCategoryStatusAsync(id, categoryId, StatusOf(isActive), ct);
            ToastSuccess("Category saved.");
            return RedirectToCategories(id, locationId);
        }

        // The Status switch in the list
        public async Task<IActionResult> OnPostToggleCategoryAsync(long id, long locationId, long categoryId, bool value, CancellationToken ct)
        {
            await EnsureInLocationAsync(id, locationId, categoryId, ct);
            await _admin.SetMenuCategoryStatusAsync(id, categoryId, StatusOf(value), ct);
            ToastSuccess(value ? "Category is active." : "Category is inactive.");
            return RedirectToCategories(id, locationId);
        }

        private static DineBook.Domain.Enums.Status StatusOf(bool isActive) =>
            isActive ? DineBook.Domain.Enums.Status.Active : DineBook.Domain.Enums.Status.Inactive;

        public async Task<IActionResult> OnPostDeleteCategoryAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            await EnsureInLocationAsync(id, locationId, categoryId, ct);
            await _admin.DeleteMenuCategoryAsync(id, categoryId, ct);
            ToastSuccess("Category deleted.");
            return RedirectToCategories(id, locationId);
        }

        // ----- Items -----

        public async Task<IActionResult> OnPostAddItemAsync(long id, long locationId, string name, string description, string category, decimal price, CancellationToken ct)
        {
            await _admin.AddMenuItemAsync(id, locationId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                (category ?? string.Empty).Trim(), price, ct);
            ToastSuccess("Dish added.");
            return RedirectToItems(id, locationId);
        }

        public async Task<IActionResult> OnPostUpdateItemAsync(long id, long locationId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct)
        {
            await EnsureOnMenuAsync(id, locationId, menuItemId, ct);
            await _admin.UpdateMenuItemAsync(id, menuItemId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                price, (imageUrl ?? string.Empty).Trim(), ct);
            ToastSuccess("Dish saved.");
            return RedirectToItems(id, locationId);
        }

        public async Task<IActionResult> OnPostAvailabilityAsync(long id, long locationId, long menuItemId, bool available, CancellationToken ct)
        {
            await EnsureOnMenuAsync(id, locationId, menuItemId, ct);
            await _admin.SetMenuItemAvailabilityAsync(menuItemId, available, ct);
            ToastSuccess(available ? "Dish is available." : "Dish marked unavailable.");
            return RedirectToItems(id, locationId);
        }

        // ----- Sizes, choices, options and time windows -----

        public async Task<IActionResult> OnPostEditVariantAsync(long id, long locationId, long variantId, string name, decimal price, bool isAvailable, CancellationToken ct)
        {
            await _admin.UpdateVariantAsync(id, locationId, variantId, (name ?? string.Empty).Trim(), price, isAvailable, ct);
            ToastSuccess("Size saved.");
            return RedirectToView(id, locationId, "variants");
        }

        public async Task<IActionResult> OnPostEditGroupAsync(long id, long locationId, long groupId, string name, int minSelect, int maxSelect, CancellationToken ct)
        {
            await _admin.UpdateModifierGroupAsync(id, locationId, groupId, (name ?? string.Empty).Trim(), minSelect, maxSelect, ct);
            ToastSuccess("Choice saved.");
            return RedirectToView(id, locationId, "modifier-groups");
        }

        public async Task<IActionResult> OnPostEditOptionAsync(long id, long locationId, long optionId, string name, decimal price, CancellationToken ct)
        {
            await _admin.UpdateModifierOptionAsync(id, locationId, optionId, (name ?? string.Empty).Trim(), price, ct);
            ToastSuccess("Option saved.");
            return RedirectToView(id, locationId, "modifier-options");
        }

        public async Task<IActionResult> OnPostEditWindowAsync(long id, long locationId, long windowId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            await _admin.UpdateAvailabilityWindowAsync(id, locationId, windowId, day, startTime, endTime, ct);
            ToastSuccess("Time window saved.");
            return RedirectToView(id, locationId, "availability");
        }

        // ----- Add: menus, sizes, choices, options and time windows -----

        public async Task<IActionResult> OnPostAddMenuAsync(long id, long locationId, string name, CancellationToken ct)
        {
            await _admin.AddMenuAsync(id, locationId, (name ?? string.Empty).Trim(), ct);
            ToastSuccess("Menu added.");
            return RedirectToView(id, locationId, "menus");
        }

        public async Task<IActionResult> OnPostEditMenuAsync(long id, long locationId, long menuId, string name, CancellationToken ct)
        {
            await _admin.RenameMenuAsync(id, locationId, menuId, name, ct);
            ToastSuccess("Menu saved.");
            return RedirectToView(id, locationId, "menus");
        }

        public async Task<IActionResult> OnPostAddVariantAsync(long id, long locationId, long menuItemId, string name, decimal price, CancellationToken ct)
        {
            await _admin.AddVariantAsync(id, locationId, menuItemId, (name ?? string.Empty).Trim(), price, ct);
            ToastSuccess("Size added.");
            return RedirectToView(id, locationId, "variants");
        }

        public async Task<IActionResult> OnPostAddGroupAsync(long id, long locationId, long menuItemId, string name, int minSelect, int maxSelect, CancellationToken ct)
        {
            await _admin.AddModifierGroupAsync(id, locationId, menuItemId, (name ?? string.Empty).Trim(), minSelect, maxSelect, ct);
            ToastSuccess("Choice added.");
            return RedirectToView(id, locationId, "modifier-groups");
        }

        public async Task<IActionResult> OnPostAddOptionAsync(long id, long locationId, long groupId, string name, decimal price, CancellationToken ct)
        {
            await _admin.AddModifierOptionAsync(id, locationId, groupId, (name ?? string.Empty).Trim(), price, ct);
            ToastSuccess("Option added.");
            return RedirectToView(id, locationId, "modifier-options");
        }

        public async Task<IActionResult> OnPostAddWindowAsync(long id, long locationId, long menuItemId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            await _admin.AddAvailabilityWindowAsync(id, locationId, menuItemId, day, startTime, endTime, ct);
            ToastSuccess("Time window added.");
            return RedirectToView(id, locationId, "availability");
        }

        // ----- Checks and redirects -----

        private RedirectToPageResult RedirectToView(long id, long locationId, string view) =>
            RedirectToPage("/Admin/Restaurants/Menu", new { id, locationId, view });


        // The service looks categories up by id, so confirm the category is on this location's menu first
        private async Task EnsureInLocationAsync(long restaurantId, long locationId, long categoryId, CancellationToken ct)
        {
            var categories = await _admin.GetMenuCategoriesAsync(restaurantId, locationId, ct);
            if (!categories.Any(c => c.Id == categoryId))
                throw new DomainException("This category is not on this location's menu.");
        }

        // The service looks items up by id, so confirm the dish is on this location's menu first
        private async Task EnsureOnMenuAsync(long restaurantId, long locationId, long menuItemId, CancellationToken ct)
        {
            var items = await _admin.GetMenuAsync(restaurantId, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("This dish is not on this location's menu.");
        }

        private RedirectToPageResult RedirectToCategories(long id, long locationId) =>
            RedirectToPage("/Admin/Restaurants/Menu", new { id, locationId, view = "categories" });

        private RedirectToPageResult RedirectToItems(long id, long locationId) =>
            RedirectToPage("/Admin/Restaurants/Menu", new { id, locationId, view = "items" });
    }
}
