using DineBook.Domain.Exceptions;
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

namespace DineBook.Web.Admin.Pages.Staff.Menu.Choices
{
    // Choices (for example Spice level) of a dish, with the number of options each has. Table: MenuModifierGroup.
    public class IndexModel : ManagerPageModel
    {
        private readonly ApplicationDbContext _applicationDbContext;

        public IndexModel(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            return Page();
        }

        // Server-side DataTables: the query is built here from the DbContext.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                throw new DomainException("The list request is missing.");

            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()), true);

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;

            IQueryable<dynamic> query = _applicationDbContext.MenuModifierGroups.AsNoTracking().Where(g => g.MenuItem.LocationId == locationId && g.MenuItem.Location.RestaurantId == restaurantId).Select(g => new { id = g.Id, dish = g.MenuItem.Name, name = g.Name, min = g.MinSelect, max = g.MaxSelect, options = _applicationDbContext.MenuModifierOptions.Count(o => o.MenuModifierGroupId == g.Id) });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "dish,name");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }
    }
}
