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

namespace DineBook.Web.Pages.Staff.Menu.Options
{
    // Options of each choice (for example Extra cheese), with the extra price. Table: MenuModifierOption.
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

            IQueryable<dynamic> rows = _db.MenuModifierOptions.AsNoTracking().Where(o => o.MenuModifierGroup.MenuItem.LocationId == locationId && o.MenuModifierGroup.MenuItem.Location.RestaurantId == restaurantId).Select(o => new { id = o.Id, dish = o.MenuModifierGroup.MenuItem.Name, choice = o.MenuModifierGroup.Name, name = o.Name, extra = o.Price.Amount });
            var response = await DataTablesPageAsync(rows, request, "dish,choice,name", ct);
            return new DataTablesJsonResult(response);
        }
    }
}
