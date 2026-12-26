using DineBook.Application.Services.Interface;
using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu
{
    // Shared by the menu table folders (Menus, Categories, Dishes, Sizes, Choices, Options, Times).
    // Every save uses the location on the sign-in claim (SignedInLocationId) and checks that the row belongs to it.
    public abstract class MenuPageModel : ManagerPageModel
    {
        protected MenuPageModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            StaffLocations = staffLocations;
            Admin = admin;
        }

        protected IStaffLocationService StaffLocations { get; }
        protected IRestaurantAdminService Admin { get; }

        // Runs one menu change and answers with JSON, for the popup script
        protected Task<IActionResult> SaveAsync(Func<StaffWorkspace, long, Task> action, string success, CancellationToken ct) =>
            RunJsonAsync(StaffLocations,
                ws =>
                {
                    var locationId = SignedInLocationId;
                    RequireAssignedLocation(ws, locationId);
                    return action(ws, locationId);
                },
                success,
                ct);

        // The menu tables of the signed-in location (menus, sizes, choices, options, ordering times), for reading
        protected Task<MenuTables> LoadTablesAsync(StaffWorkspace ws, CancellationToken ct) =>
            Admin.GetMenuTablesAsync(ws.Restaurant.Id, ws.Current.Id, ct);

        // A dish must be on this location's menu before a row under it changes
        protected async Task EnsureOnMenuAsync(long restaurantId, long locationId, long menuItemId, CancellationToken ct)
        {
            var items = await Admin.GetMenuAsync(restaurantId, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("This dish is not on this location's menu.");
        }

        // A category must belong to this location before it changes
        protected async Task EnsureCategoryAsync(long restaurantId, long locationId, long categoryId, CancellationToken ct)
        {
            var categories = await Admin.GetMenuCategoriesAsync(restaurantId, locationId, ct);
            if (!categories.Any(c => c.Id == categoryId))
                throw new DomainException("This category is not on this location's menu.");
        }
    }
}
