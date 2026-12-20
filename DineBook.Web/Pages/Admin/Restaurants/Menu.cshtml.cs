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

        public IReadOnlyList<MenuCategory> Categories { get; private set; } = Array.Empty<MenuCategory>();

        public IReadOnlyList<MenuItem> Items { get; private set; } = Array.Empty<MenuItem>();

        public async Task<IActionResult> OnGetAsync(long id, long? locationId, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            CurrentLocation = Restaurant.Locations.OrderBy(l => l.Id).FirstOrDefault(l => l.Id == locationId)
                              ?? Restaurant.Locations.OrderByDescending(l => l.IsDefault).ThenBy(l => l.Id).FirstOrDefault();

            if (CurrentLocation is not null)
            {
                Categories = await _admin.GetMenuCategoriesAsync(Restaurant.Id, CurrentLocation.Id, ct);
                Items = await _admin.GetMenuAsync(Restaurant.Id, CurrentLocation.Id, ct);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAddCategoryAsync(long id, long locationId, string name, CancellationToken ct)
        {
            await _admin.AddMenuCategoryAsync(id, locationId, (name ?? string.Empty).Trim(), ct);
            ToastSuccess("Category added.");
            return RedirectToLocation(id, locationId);
        }

        public async Task<IActionResult> OnPostRenameCategoryAsync(long id, long locationId, long categoryId, string name, CancellationToken ct)
        {
            await _admin.RenameMenuCategoryAsync(id, categoryId, (name ?? string.Empty).Trim(), ct);
            ToastSuccess("Category renamed.");
            return RedirectToLocation(id, locationId);
        }

        public async Task<IActionResult> OnPostAddItemAsync(long id, long locationId, string name, string description, string category, decimal price, CancellationToken ct)
        {
            await _admin.AddMenuItemAsync(id, locationId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                (category ?? string.Empty).Trim(), price, ct);
            ToastSuccess("Dish added.");
            return RedirectToLocation(id, locationId);
        }

        public async Task<IActionResult> OnPostUpdateItemAsync(long id, long locationId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct)
        {
            await EnsureOnMenuAsync(id, locationId, menuItemId, ct);
            await _admin.UpdateMenuItemAsync(id, menuItemId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                price, (imageUrl ?? string.Empty).Trim(), ct);
            ToastSuccess("Dish saved.");
            return RedirectToLocation(id, locationId);
        }

        public async Task<IActionResult> OnPostAvailabilityAsync(long id, long locationId, long menuItemId, bool available, CancellationToken ct)
        {
            await EnsureOnMenuAsync(id, locationId, menuItemId, ct);
            await _admin.SetMenuItemAvailabilityAsync(menuItemId, available, ct);
            ToastSuccess(available ? "Dish is available." : "Dish marked unavailable.");
            return RedirectToLocation(id, locationId);
        }

        // The service looks items up by id, so confirm the dish is on this location's menu first
        private async Task EnsureOnMenuAsync(long restaurantId, long locationId, long menuItemId, CancellationToken ct)
        {
            var items = await _admin.GetMenuAsync(restaurantId, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("This dish is not on this location's menu.");
        }

        private RedirectToPageResult RedirectToLocation(long id, long locationId) =>
            RedirectToPage("/Admin/Restaurants/Menu", new { id, locationId });
    }
}
