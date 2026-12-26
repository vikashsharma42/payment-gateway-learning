using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff
{
    // Dishes and their categories, prices, descriptions, photos and availability
    public class MenuModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly IRestaurantAdminService _admin;

        public MenuModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            _staffLocations = staffLocations;
            _admin = admin;
        }

        public IReadOnlyList<MenuItem> Menu { get; private set; } = Array.Empty<MenuItem>();

        // The active categories of the current location, for the Add dish dropdown
        public IReadOnlyList<MenuCategory> Categories { get; private set; } = Array.Empty<MenuCategory>();

        // Sizes, choices, options and time windows of this location's dishes
        public MenuTables Details { get; private set; }

        // The location the manager is working on. Kept when an action redirects back to this page.
        private long? _returnLocationId;

        // Keeps the sub-view (Dishes, Sizes, ...) when an action redirects back
        protected override object ReturnRoute => _returnLocationId is long id
            ? new { locationId = id, view = View == "dishes" ? null : View }
            : null;

        // Which part of the menu the page shows: dishes (default), categories, sizes, choices or times
        public string View { get; private set; } = "dishes";

        // Forms post to the same page with ?view=..., so each save knows which sub-view to return to
        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            base.OnPageHandlerExecuting(context);
            if (HttpMethods.IsPost(context.HttpContext.Request.Method))
                View = NormalizeView(context.HttpContext.Request.Query["view"].ToString());
        }

        private static string NormalizeView(string view) =>
            view is "categories" or "sizes" or "choices" or "times" ? view : "dishes";

        public async Task<IActionResult> OnGetAsync(string view, CancellationToken ct)
        {
            View = NormalizeView(view);

            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is not null)
            {
                Menu = await _admin.GetMenuAsync(Workspace.Restaurant.Id, Workspace.Current.Id, ct);
                Categories = (await _admin.GetMenuCategoriesAsync(Workspace.Restaurant.Id, Workspace.Current.Id, ct))
                    .Where(c => c.Status == DineBook.Domain.Enums.Status.Active).ToList();
                Details = await _admin.GetMenuTablesAsync(Workspace.Restaurant.Id, Workspace.Current.Id, ct);
            }

            return Page();
        }

        // Every change names the location whose menu it is for. The service checks that the location is the manager's.
        public Task<IActionResult> OnPostAddAsync(long locationId, string name, string description, long categoryId, decimal price, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations,
                ws => { RequireAssignedLocation(ws, locationId); return _admin.AddMenuItemToCategoryAsync(ws.Restaurant.Id, locationId, categoryId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(), price, ct); },
                "Dish added to this location's menu.",
                ct);
        }

        public Task<IActionResult> OnPostUpdateAsync(long locationId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
                await _admin.UpdateMenuItemAsync(ws.Restaurant.Id, menuItemId, (name ?? string.Empty).Trim(),
                    (description ?? string.Empty).Trim(), price, (imageUrl ?? string.Empty).Trim(), ct);
            },
                "Dish saved.",
                ct);
        }

        public Task<IActionResult> OnPostAvailabilityAsync(long locationId, long menuItemId, bool available, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
                await _admin.SetMenuItemAvailabilityAsync(menuItemId, available, ct);
            }, available ? "Dish is available." : "Dish marked unavailable.", ct);
        }

        // ----- Sizes (variants) -----

        public Task<IActionResult> OnPostAddVariantAsync(long locationId, long menuItemId, string name, decimal price, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
                await _admin.AddVariantAsync(ws.Restaurant.Id, locationId, menuItemId, (name ?? string.Empty).Trim(), price, ct);
            }, "Size added.", ct);
        }

        public Task<IActionResult> OnPostEditVariantAsync(long locationId, long variantId, string name, decimal price, bool isAvailable, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await _admin.UpdateVariantAsync(ws.Restaurant.Id, locationId, variantId, (name ?? string.Empty).Trim(), price, isAvailable, ct);
            }, "Size saved.", ct);
        }

        // ----- Choices (modifier groups) and their options -----

        public Task<IActionResult> OnPostAddGroupAsync(long locationId, long menuItemId, string name, int minSelect, int maxSelect, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
                await _admin.AddModifierGroupAsync(ws.Restaurant.Id, locationId, menuItemId, (name ?? string.Empty).Trim(), minSelect, maxSelect, ct);
            }, "Choice added.", ct);
        }

        public Task<IActionResult> OnPostEditGroupAsync(long locationId, long groupId, string name, int minSelect, int maxSelect, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await _admin.UpdateModifierGroupAsync(ws.Restaurant.Id, locationId, groupId, (name ?? string.Empty).Trim(), minSelect, maxSelect, ct);
            }, "Choice saved.", ct);
        }

        public Task<IActionResult> OnPostAddOptionAsync(long locationId, long groupId, string name, decimal price, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await _admin.AddModifierOptionAsync(ws.Restaurant.Id, locationId, groupId, (name ?? string.Empty).Trim(), price, ct);
            }, "Option added.", ct);
        }

        public Task<IActionResult> OnPostEditOptionAsync(long locationId, long optionId, string name, decimal price, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await _admin.UpdateModifierOptionAsync(ws.Restaurant.Id, locationId, optionId, (name ?? string.Empty).Trim(), price, ct);
            }, "Option saved.", ct);
        }

        // ----- Time windows when a dish can be ordered -----

        public Task<IActionResult> OnPostAddWindowAsync(long locationId, long menuItemId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
                await _admin.AddAvailabilityWindowAsync(ws.Restaurant.Id, locationId, menuItemId, day, startTime, endTime, ct);
            }, "Time window added.", ct);
        }

        public Task<IActionResult> OnPostEditWindowAsync(long locationId, long windowId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(_staffLocations, async ws =>
            {
                RequireAssignedLocation(ws, locationId);
                await _admin.UpdateAvailabilityWindowAsync(ws.Restaurant.Id, locationId, windowId, day, startTime, endTime, ct);
            }, "Time window saved.", ct);
        }

        // The service looks items up by id, so the page confirms the dish is on this location's menu of the manager's restaurant first
        private async Task EnsureOnMenuAsync(long restaurantId, long locationId, long menuItemId, CancellationToken ct)
        {
            var items = await _admin.GetMenuAsync(restaurantId, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("This dish is not on this location's menu.");
        }
    }
}
