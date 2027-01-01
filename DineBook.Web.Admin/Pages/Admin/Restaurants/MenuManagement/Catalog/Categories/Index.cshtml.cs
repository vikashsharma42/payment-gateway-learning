using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Pages.Staff.Menu;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Catalog.Categories
{
    // Menu categories of one location of one restaurant. Table: MenuCategory.
    public class IndexModel : AppPageModel
    {
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IRestaurantAdminService _admin;

        public IndexModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            var location = await _applicationDbContext.Locations.AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == locationId && l.RestaurantId == id, ct);
            if (location is null)
            {
                return NotFound();
            }

            RestaurantId = id;
            LocationId = locationId;
            LocationName = location.Name;
            return Page();
        }

        // Server-side DataTables: the query is built here from the DbContext.
        public async Task<IActionResult> OnPostIndexDataAsync(long id, long locationId, IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
            {
                return BadRequest();
            }

            IQueryable<dynamic> query = _applicationDbContext.MenuCategories.AsNoTracking()
                .Where(c => c.Location.RestaurantId == id && c.LocationId == locationId)
                .Select(c => new { id = c.Id, name = c.Name, active = c.Status == Status.Active });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "name");
            var totalRecordsFiltered = await query.CountAsync(ct);
            System.Collections.Generic.List<object> pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }

        public async Task<IActionResult> OnPostStatusAsync(long id, long locationId, long categoryId, bool active, CancellationToken ct)
        {
            await MenuChecks.EnsureCategoryAsync(_admin, id, locationId, categoryId, ct);
            await _admin.SetMenuCategoryStatusAsync(id, categoryId, active ? Status.Active : Status.Inactive, ct);
            return Ok();
        }

        public async Task<IActionResult> OnPostDeleteAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            await MenuChecks.EnsureCategoryAsync(_admin, id, locationId, categoryId, ct);
            await _admin.DeleteMenuCategoryAsync(id, categoryId, ct);
            return Ok();
        }
    }
}
