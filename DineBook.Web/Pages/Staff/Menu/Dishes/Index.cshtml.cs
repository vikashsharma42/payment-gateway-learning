using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Infrastructure.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Dishes
{
    // Dishes of this location, with their category, price and availability. Table: MenuItem.
    public class IndexModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly ApplicationDbContext _db;
        private readonly IRestaurantAdminService _admin;

        public IndexModel(IStaffLocationService staffLocations, ApplicationDbContext db, IRestaurantAdminService admin)
        {
            _staffLocations = staffLocations;
            _db = db;
            _admin = admin;
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            return Page();
        }

        // Server-side DataTables, as Phoenix does it: the query is built here from the DbContext.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()));

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;

            IQueryable<dynamic> rows = _db.MenuItems.AsNoTracking().Where(i => i.Location.RestaurantId == restaurantId && i.LocationId == locationId).Select(i => new { id = i.Id, name = i.Name, category = i.MenuCategory == null ? "No category" : i.MenuCategory.Name, price = i.Price.Amount, available = i.IsAvailable });
            var response = await DataTablesPageAsync(rows, request, "name,category", ct);
            return new DataTablesJsonResult(response);
        }

        public Task<IActionResult> OnPostAvailabilityAsync(long menuItemId, bool available, CancellationToken ct) =>
            RunJsonAsync(_staffLocations, async ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                await MenuChecks.EnsureOnMenuAsync(_admin, ws.Restaurant.Id, locationId, menuItemId, ct);
                await _admin.SetMenuItemAvailabilityAsync(menuItemId, available, ct);
            },
            available ? "Dish is available." : "Dish marked unavailable.",
            ct);
    }
}
