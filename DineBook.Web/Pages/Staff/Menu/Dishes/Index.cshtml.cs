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
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IRestaurantAdminService _admin;

        public IndexModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            return Page();
        }

        // Server-side DataTables, as Phoenix does it: the query is built here from the DbContext.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()), true);

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;

            IQueryable<dynamic> query = _applicationDbContext.MenuItems.AsNoTracking().Where(i => i.Location.RestaurantId == restaurantId && i.LocationId == locationId).Select(i => new { id = i.Id, name = i.Name, category = i.MenuCategory == null ? "No category" : i.MenuCategory.Name, price = i.Price.Amount, available = i.IsAvailable });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "name,category");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }

        public Task<IActionResult> OnPostAvailabilityAsync(long menuItemId, bool available, CancellationToken ct) =>
            RunJsonAsync(_applicationDbContext, async ws =>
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
