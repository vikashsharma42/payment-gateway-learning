using DineBook.Application.Services.Interface;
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
        private readonly IStaffLocationService _staffLocations;
        private readonly IRestaurantAdminService _admin;

        public IndexModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            _staffLocations = staffLocations;
            _admin = admin;
        }

        // The page only checks the signed-in location. The rows load from IndexData, through DataTables.
        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            return Page();
        }

        // JSON rows for this page's DataTable
        public async Task<IActionResult> OnGetIndexDataAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is null)
                return new JsonResult(Array.Empty<object>());

            var rows = Workspace.Restaurant.Tables
                .Where(t => t.LocationId == Workspace.Current.Id)
                .OrderBy(t => t.Label)
                .Select(t => new
                {
                    id = t.Id,
                    label = t.Label,
                    seats = t.Capacity,
                    type = t.IsPrivateDining ? "Private dining" : "Standard",
                    inService = t.IsActive,
                    editUrl = Url.Page("/Staff/Tables/Edit", new { slug = RouteData.Values["slug"], locationSlug = RouteData.Values["locationSlug"], tableId = t.Id })
                });
            return new JsonResult(rows);
        }

        // Takes a table out of service or puts it back. The service refuses while guests are seated at it.
        public Task<IActionResult> OnPostAvailabilityAsync(long tableId, bool available, CancellationToken ct) =>
            RunJsonAsync(_staffLocations,
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.SetTableAvailabilityAsync(ws.Restaurant.Id, tableId, available, ct); },
                available ? "Table is back in service." : "Table taken out of service.",
                ct);

        public Task<IActionResult> OnPostRemoveAsync(long tableId, CancellationToken ct) =>
            RunJsonAsync(_staffLocations,
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.RemoveTableAsync(ws.Restaurant.Id, tableId, ct); },
                "Table removed. Past bookings keep it.",
                ct);
    }
}
