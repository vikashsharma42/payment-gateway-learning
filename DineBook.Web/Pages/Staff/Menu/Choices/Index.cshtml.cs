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

namespace DineBook.Web.Pages.Staff.Menu.Choices
{
    // Choices (for example Spice level) of a dish, with the number of options each has. Table: MenuModifierGroup.
    public class IndexModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly ApplicationDbContext _db;

        public IndexModel(IStaffLocationService staffLocations, ApplicationDbContext db)
        {
            _staffLocations = staffLocations;
            _db = db;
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

            IQueryable<dynamic> rows = _db.MenuModifierGroups.AsNoTracking().Where(g => g.MenuItem.LocationId == locationId && g.MenuItem.Location.RestaurantId == restaurantId).Select(g => new { id = g.Id, dish = g.MenuItem.Name, name = g.Name, min = g.MinSelect, max = g.MaxSelect, options = _db.MenuModifierOptions.Count(o => o.MenuModifierGroupId == g.Id) });
            var response = await DataTablesPageAsync(rows, request, "dish,name", ct);
            return new DataTablesJsonResult(response);
        }
    }
}
