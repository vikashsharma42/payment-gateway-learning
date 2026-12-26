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

namespace DineBook.Web.Pages.Staff.Menu.Sizes
{
    // Sizes (for example Half and Full) with their own price for a dish. Table: MenuItemVariant.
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

            IQueryable<dynamic> rows = _db.MenuItemVariants.AsNoTracking().Where(v => v.MenuItem.LocationId == locationId && v.MenuItem.Location.RestaurantId == restaurantId).Select(v => new { id = v.Id, dish = v.MenuItem.Name, name = v.Name, price = v.Price.Amount, available = v.IsAvailable });
            var response = await DataTablesPageAsync(rows, request, "dish,name", ct);
            return new DataTablesJsonResult(response);
        }
    }
}
