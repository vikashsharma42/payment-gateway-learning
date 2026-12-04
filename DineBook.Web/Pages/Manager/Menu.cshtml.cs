using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Manager
{
    // Dishes and their categories, prices, descriptions, photos and availability
    public class MenuModel : ManagerPageModel
    {
        public MenuModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
            : base(staffLocations, admin)
        {
        }

        public IReadOnlyList<MenuItem> Menu { get; private set; } = Array.Empty<MenuItem>();

        // The location the manager is working on. Kept when an action redirects back to this page.
        private long? _returnLocationId;

        protected override object ReturnRoute => _returnLocationId is long id ? new { locationId = id } : null;

        public async Task<IActionResult> OnGetAsync(long? locationId, CancellationToken ct)
        {
            await LoadWorkspaceAsync(locationId, ct);
            if (Workspace is not null)
                Menu = await Admin.GetMenuAsync(Workspace.Restaurant.Id, Workspace.Current.Id, ct);

            return Page();
        }

        // Every change names the location whose menu it is for. The service checks that the location is the manager's.
        public Task<IActionResult> OnPostAddAsync(long locationId, string name, string description, string category, decimal price, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(
                ws => Admin.AddMenuItemAsync(ws.Restaurant.Id, locationId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                    (category ?? string.Empty).Trim(), price, ct),
                "Dish added to this location's menu.",
                ct);
        }

        public Task<IActionResult> OnPostUpdateAsync(long locationId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(
                ws => Admin.UpdateMenuItemAsync(ws.Restaurant.Id, menuItemId, (name ?? string.Empty).Trim(),
                    (description ?? string.Empty).Trim(), price, (imageUrl ?? string.Empty).Trim(), ct),
                "Dish saved.",
                ct);
        }

        public Task<IActionResult> OnPostAvailabilityAsync(long locationId, long menuItemId, bool available, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(async ws =>
            {
                await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
                await Admin.SetMenuItemAvailabilityAsync(menuItemId, available, ct);
            }, available ? "Dish is available." : "Dish marked unavailable.", ct);
        }

        public Task<IActionResult> OnPostRemoveAsync(long locationId, long menuItemId, CancellationToken ct)
        {
            _returnLocationId = locationId;
            return RunAsync(async ws =>
            {
                await EnsureOnMenuAsync(ws.Restaurant.Id, locationId, menuItemId, ct);
                await Admin.RemoveMenuItemAsync(menuItemId, ct);
            }, "Dish removed. Past orders keep it.", ct);
        }

        // The service looks items up by id, so the page confirms the dish is on this location's menu of the manager's restaurant first
        private async Task EnsureOnMenuAsync(long restaurantId, long locationId, long menuItemId, CancellationToken ct)
        {
            var items = await Admin.GetMenuAsync(restaurantId, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("That dish is not on this location's menu.");
        }
    }
}
