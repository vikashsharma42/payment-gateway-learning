using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Tables
{
    // Tables of one location. The rows load from IndexData into DataTables; Add and Edit are popups.
    // Availability and Remove are called by the page script and answer with JSON.
    public class IndexModel : ManagerPageModel
    {
        private readonly IRestaurantAdminService _admin;
        private readonly ApplicationDbContext _applicationDbContext;

        public IndexModel(IRestaurantAdminService admin, ApplicationDbContext applicationDbContext)
        {
            _admin = admin;
            _applicationDbContext = applicationDbContext;
        }

        // The page only checks the signed-in location. The rows load from IndexData, through DataTables.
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

            IQueryable<dynamic> query = _applicationDbContext.Tables.AsNoTracking()
                .Where(t => t.RestaurantId == restaurantId && t.LocationId == locationId)
                .Select(t => new { id = t.Id, label = t.Label, seats = t.Capacity, type = t.IsPrivateDining ? "Private dining" : "Standard", inService = t.IsActive });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "label,type");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }

        // Takes a table out of service or puts it back. The service refuses while guests are seated at it.

        public async Task<IActionResult> OnPostAvailabilityAsync(long tableId, bool available, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidFormResult();

        var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            RequireTableAtAssignedLocation(workspace, tableId);
            await _admin.SetTableAvailabilityAsync(workspace.Restaurant.Id, tableId, available, ct);
            return Ok();
        }

        public async Task<IActionResult> OnPostRemoveAsync(long tableId, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidFormResult();

        var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            RequireTableAtAssignedLocation(workspace, tableId);
            await _admin.RemoveTableAsync(workspace.Restaurant.Id, tableId, ct);
            return Ok();
        }
    }
}
