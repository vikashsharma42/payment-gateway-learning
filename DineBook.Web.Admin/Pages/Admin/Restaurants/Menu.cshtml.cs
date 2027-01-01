using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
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

        // The tab strip reads the restaurant id and the active tab from here.
        public RestaurantTabsModel Tabs => new(Restaurant.Id, "menu");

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

        public string Search { get; private set; }

        // The category whose edit form opens on load, if any
        public long? EditId { get; private set; }

        public IReadOnlyList<MenuCategory> Categories { get; private set; } = Array.Empty<MenuCategory>();

        public IReadOnlyList<MenuCategory> VisibleCategories { get; private set; } = Array.Empty<MenuCategory>();

        public IReadOnlyList<MenuItem> Items { get; private set; } = Array.Empty<MenuItem>();

        public int DishCount(long categoryId) => Items.Count(i => i.MenuCategoryId == categoryId);

        public int TotalCategoryCount => Categories.Count;

        public int ActiveCategoryCount => Categories.Count(c => c.Status == Status.Active);

        public int InactiveCategoryCount => Categories.Count(c => c.Status == Status.Inactive);

        // Options of the location dropdown, with the current location selected
        public SelectList LocationOptions => new SelectList(Restaurant.Locations
            .OrderBy(l => l.Id)
            .Select(l => new SelectListItem(l.Name + (l.IsDefault ? " (default)" : ""), l.Id.ToString(CultureInfo.InvariantCulture), CurrentLocation?.Id == l.Id))
            .ToList(), "Value", "Text");

        // Category names of the location's menu; the dish stores the name
        public SelectList CategoryOptions => new SelectList(Categories
            .Select(c => new SelectListItem(c.Name, c.Name))
            .ToList(), "Value", "Text");

        public SelectList DishOptions => new SelectList(Items
            .Select(d => new SelectListItem(d.Name, d.Id.ToString(CultureInfo.InvariantCulture)))
            .ToList(), "Value", "Text");

        public SelectList GroupOptions => new SelectList(Tables.ModifierGroups
            .Select(g => new SelectListItem(g.MenuItem.Name + " · " + g.Name, g.Id.ToString(CultureInfo.InvariantCulture)))
            .ToList(), "Value", "Text");

        public SelectList DayOptions => new SelectList(Enum.GetValues<DayOfWeek>()
            .Select(d => new SelectListItem(d.ToString(), ((int)d).ToString(CultureInfo.InvariantCulture)))
            .ToList(), "Value", "Text");

        // Text shown when the list of the current tab is empty
        public string EmptyText => View switch
        {
            "categories" => TotalCategoryCount == 0 ? $"No categories at {CurrentLocation?.Name} yet." : "No categories match this search or filter.",
            "items" => $"No dishes at {CurrentLocation?.Name} yet. Use Add dish to create the first one.",
            "menus" => $"No menus at {CurrentLocation?.Name} yet.",
            "variants" => $"No sizes at {CurrentLocation?.Name} yet.",
            "modifier-groups" => $"No choices at {CurrentLocation?.Name} yet.",
            "modifier-options" => $"No options at {CurrentLocation?.Name} yet.",
            _ => $"No availability windows at {CurrentLocation?.Name} yet."
        };

        public async Task<IActionResult> OnGetAsync(long id, long? locationId, string view, string filter, string q, long? editId, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            ApplyQuery(view, filter, q);
            EditId = editId;

            CurrentLocation = Restaurant.Locations.OrderBy(l => l.Id).FirstOrDefault(l => l.Id == locationId)
                              ?? Restaurant.Locations.OrderByDescending(l => l.IsDefault).ThenBy(l => l.Id).FirstOrDefault();

            if (CurrentLocation is not null)
                await LoadLocationAsync(ct);

            return Page();
        }

        // Rows of one tab of one location (AJAX), narrowed by the same filter and search as the page. A location has few rows, so each list loads in one go.
        public async Task<IActionResult> OnPostListAsync(long id, long locationId, string view, string filter, string q, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            CurrentLocation = Restaurant.Locations.FirstOrDefault(l => l.Id == locationId);
            if (CurrentLocation is null)
                return NotFound();

            ApplyQuery(view, filter, q);
            await LoadLocationAsync(ct);

            object rows = View switch
            {
                "categories" => VisibleCategories.Select(c => new
                {
                    id = c.Id,
                    name = c.Name,
                    isActive = c.Status == Status.Active,
                    dishCount = DishCount(c.Id)
                }).ToArray(),
                "items" => Items.Select(item => new
                {
                    id = item.Id,
                    name = item.Name,
                    category = item.MenuCategory?.Name ?? "Other",
                    price = DineBook.Web.Admin.Helpers.Money.Inr(item.Price.Amount),
                    priceAmount = item.Price.Amount,
                    description = item.Description ?? string.Empty,
                    imageUrl = item.ImageUrl ?? string.Empty,
                    isAvailable = item.IsAvailable
                }).ToArray(),
                "menus" => Tables.Menus.Select(menu => new
                {
                    id = menu.Id,
                    name = menu.Name
                }).ToArray(),
                "variants" => Tables.Variants.Select(variant => new
                {
                    id = variant.Id,
                    dishName = variant.MenuItem.Name,
                    name = variant.Name,
                    price = DineBook.Web.Admin.Helpers.Money.Inr(variant.Price.Amount),
                    priceAmount = variant.Price.Amount,
                    isAvailable = variant.IsAvailable
                }).ToArray(),
                "modifier-groups" => Tables.ModifierGroups.Select(group => new
                {
                    id = group.Id,
                    dishName = group.MenuItem.Name,
                    name = group.Name,
                    minSelect = group.MinSelect,
                    maxSelect = group.MaxSelect
                }).ToArray(),
                "modifier-options" => Tables.ModifierOptions.Select(option => new
                {
                    id = option.Id,
                    groupName = option.MenuModifierGroup.Name,
                    name = option.Name,
                    price = DineBook.Web.Admin.Helpers.Money.Inr(option.Price.Amount),
                    priceAmount = option.Price.Amount
                }).ToArray(),
                _ => Tables.Availability.Select(window => new
                {
                    id = window.Id,
                    dishName = window.MenuItem.Name,
                    day = (int)window.Day,
                    dayName = window.Day.ToString(),
                    startTime = window.StartTime,
                    endTime = window.EndTime
                }).ToArray()
            };

            return new JsonResult(new { data = rows });
        }

        // Reads the tab, filter and search from the query string, or from the same values the list posts back
        private void ApplyQuery(string view, string filter, string q)
        {
            View = Sections.FirstOrDefault(s => string.Equals(s, view, StringComparison.OrdinalIgnoreCase)) ?? "categories";
            Filter = filter is "active" or "inactive" ? filter : "all";
            Search = (q ?? string.Empty).Trim();
        }

        // Categories, dishes and the other menu tables of CurrentLocation. The category list is narrowed by Filter and Search.
        private async Task LoadLocationAsync(CancellationToken ct)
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

        // ----- Categories -----

        public async Task<IActionResult> OnPostAddCategoryAsync(long id, long locationId, string name, CancellationToken ct)
        {
            try
            {
                await _admin.AddMenuCategoryAsync(id, locationId, (name ?? string.Empty).Trim(), ct);
                ToastSuccess("Category added.");
            }
            catch (DomainException ex)
            {
                // Business rule failure (for example a duplicate name): show the message on the page.
                ToastError(ex.Message);
            }
            return RedirectToCategories(id, locationId);
        }

        // Saves the row opened with the edit button: name and status. Returns JSON for a toastr message.
        public async Task<IActionResult> OnPostSaveCategoryAsync(long id, long locationId, long categoryId, string name, bool isActive, CancellationToken ct)
        {
            return await AnswerAsync("Category saved.", async () =>
            {
                await EnsureInLocationAsync(id, locationId, categoryId, ct);
                await _admin.RenameMenuCategoryAsync(id, categoryId, (name ?? string.Empty).Trim(), ct);
                await _admin.SetMenuCategoryStatusAsync(id, categoryId, StatusOf(isActive), ct);
            });
        }

        // The status switch in the list. Returns JSON for a toastr message.
        public async Task<IActionResult> OnPostToggleCategoryAsync(long id, long locationId, long categoryId, bool value, CancellationToken ct)
        {
            return await AnswerAsync(value ? "Category is active." : "Category is inactive.", async () =>
            {
                await EnsureInLocationAsync(id, locationId, categoryId, ct);
                await _admin.SetMenuCategoryStatusAsync(id, categoryId, StatusOf(value), ct);
            });
        }

        private static DineBook.Domain.Enums.Status StatusOf(bool isActive) =>
            isActive ? DineBook.Domain.Enums.Status.Active : DineBook.Domain.Enums.Status.Inactive;

        // Returns JSON for a toastr message. A refused delete (for example a category that still has dishes) comes back as its message.
        public async Task<IActionResult> OnPostDeleteCategoryAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            return await AnswerAsync("Category deleted.", async () =>
            {
                await EnsureInLocationAsync(id, locationId, categoryId, ct);
                await _admin.DeleteMenuCategoryAsync(id, categoryId, ct);
            });
        }

        // ----- Items -----

        public async Task<IActionResult> OnPostAddItemAsync(long id, long locationId, string name, string description, string category, decimal price, CancellationToken ct)
        {
            await _admin.AddMenuItemAsync(id, locationId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                (category ?? string.Empty).Trim(), price, ct);
            ToastSuccess("Dish added.");
            return RedirectToItems(id, locationId);
        }

        // Saves the edit form of one dish. Returns JSON for a toastr message.
        public async Task<IActionResult> OnPostUpdateItemAsync(long id, long locationId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct)
        {
            return await AnswerAsync("Dish saved.", async () =>
            {
                await EnsureOnMenuAsync(id, locationId, menuItemId, ct);
                await _admin.UpdateMenuItemAsync(id, menuItemId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                    price, (imageUrl ?? string.Empty).Trim(), ct);
            });
        }

        // The availability switch in the list. Returns JSON for a toastr message.
        public async Task<IActionResult> OnPostAvailabilityAsync(long id, long locationId, long menuItemId, bool available, CancellationToken ct)
        {
            return await AnswerAsync(available ? "Dish is available." : "Dish marked unavailable.", async () =>
            {
                await EnsureOnMenuAsync(id, locationId, menuItemId, ct);
                await _admin.SetMenuItemAvailabilityAsync(menuItemId, available, ct);
            });
        }

        // ----- Sizes, choices, options and time windows -----

        public async Task<IActionResult> OnPostEditVariantAsync(long id, long locationId, long variantId, string name, decimal price, bool isAvailable, CancellationToken ct)
        {
            return await AnswerAsync("Size saved.", () =>
                _admin.UpdateVariantAsync(id, locationId, variantId, (name ?? string.Empty).Trim(), price, isAvailable, ct));
        }

        public async Task<IActionResult> OnPostEditGroupAsync(long id, long locationId, long groupId, string name, int minSelect, int maxSelect, CancellationToken ct)
        {
            return await AnswerAsync("Choice saved.", () =>
                _admin.UpdateModifierGroupAsync(id, locationId, groupId, (name ?? string.Empty).Trim(), minSelect, maxSelect, ct));
        }

        public async Task<IActionResult> OnPostEditOptionAsync(long id, long locationId, long optionId, string name, decimal price, CancellationToken ct)
        {
            return await AnswerAsync("Option saved.", () =>
                _admin.UpdateModifierOptionAsync(id, locationId, optionId, (name ?? string.Empty).Trim(), price, ct));
        }

        public async Task<IActionResult> OnPostEditWindowAsync(long id, long locationId, long windowId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            return await AnswerAsync("Time window saved.", () =>
                _admin.UpdateAvailabilityWindowAsync(id, locationId, windowId, day, startTime, endTime, ct));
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
            return await AnswerAsync("Menu saved.", () =>
                _admin.RenameMenuAsync(id, locationId, menuId, name, ct));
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

        // Runs one change for the AJAX forms. A business rule refusal becomes a JSON 400 with its message, which the page shows as a toast.
        private static async Task<IActionResult> AnswerAsync(string message, Func<Task> change)
        {
            try
            {
                await change();
                return new JsonResult(new { ok = true, type = "success", message });
            }
            catch (DomainException ex)
            {
                return new JsonResult(new { ok = false, type = "error", message = ex.Message }) { StatusCode = 400 };
            }
        }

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
