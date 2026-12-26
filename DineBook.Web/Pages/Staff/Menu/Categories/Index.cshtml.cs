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

namespace DineBook.Web.Pages.Staff.Menu.Categories
{
    // Menu categories of this location. Table: MenuCategory.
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

            IQueryable<dynamic> rows = _db.MenuCategories.AsNoTracking().Where(c => c.Location.RestaurantId == restaurantId && c.LocationId == locationId).Select(c => new { id = c.Id, name = c.Name, active = c.Status == DineBook.Domain.Enums.Status.Active });
            var response = await DataTablesPageAsync(rows, request, "name", ct);
            return new DataTablesJsonResult(response);
        }

        public Task<IActionResult> OnPostStatusAsync(long categoryId, bool active, CancellationToken ct) =>
            RunJsonAsync(_staffLocations, async ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                await MenuChecks.EnsureCategoryAsync(_admin, ws.Restaurant.Id, locationId, categoryId, ct);
                await _admin.SetMenuCategoryStatusAsync(ws.Restaurant.Id, categoryId,
                    active ? DineBook.Domain.Enums.Status.Active : DineBook.Domain.Enums.Status.Inactive, ct);
            },
            active ? "Category is active." : "Category is inactive.",
            ct);

        public Task<IActionResult> OnPostDeleteAsync(long categoryId, CancellationToken ct) =>
            RunJsonAsync(_staffLocations, async ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                await MenuChecks.EnsureCategoryAsync(_admin, ws.Restaurant.Id, locationId, categoryId, ct);
                await _admin.DeleteMenuCategoryAsync(ws.Restaurant.Id, categoryId, ct);
            },
            "Category deleted.",
            ct);
    }
}
