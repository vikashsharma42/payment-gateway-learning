using DineBook.Web.Helpers;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DineBook.Domain.Helpers;

namespace DineBook.Web.Pages.Staff
{
    // Tables of one location: add, edit, mark private dining rooms, take out of service and remove
    public class TablesModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly IRestaurantAdminService _admin;

        public TablesModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            _staffLocations = staffLocations;
            _admin = admin;
        }

        public IReadOnlyList<Table> Tables { get; private set; } = Array.Empty<Table>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is not null)
            {
                Tables = Workspace.Restaurant.Tables.Where(t => t.LocationId == Workspace.Current.Id).OrderBy(t => t.Label).ToList();
            }

            return Page();
        }

        public Task<IActionResult> OnPostAddAsync(long locationId, string label, int capacity, bool privateDining, CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws =>
                {
                    RequireAssignedLocation(ws, locationId);
                    return privateDining
                        ? _admin.AddPrivateDiningRoomAsync(ws.Restaurant.Id, locationId, (label ?? string.Empty).Trim(), capacity, ct)
                        : _admin.AddTableAsync(ws.Restaurant.Id, locationId, (label ?? string.Empty).Trim(), capacity, ct);
                },
                privateDining ? "Private dining room added." : "Table added.",
                ct);

        // The edit popup saves label and seats in one service call and one database save. Private dining is set separately.
        public Task<IActionResult> OnPostEditAsync(long locationId, long tableId, string label, int capacity, CancellationToken ct) =>
            RunAsync(_staffLocations,
                async ws =>
                {
                    RequireAssignedLocation(ws, locationId);
                    RequireTableAtAssignedLocation(ws, tableId);
                    if (capacity < 1 || capacity > 40)
                        throw new DomainException("Seats must be 1 to 40.");

                    await _admin.UpdateTableAsync(ws.Restaurant.Id, tableId, (label ?? string.Empty).Trim(), capacity, ct);
                },
                "Table saved.",
                ct);

        public Task<IActionResult> OnPostPrivateAsync(long tableId, bool isPrivateDining, CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.SetTablePrivateDiningAsync(ws.Restaurant.Id, tableId, isPrivateDining, ct); },
                isPrivateDining ? "Marked as a private dining room." : "Marked as a standard table.",
                ct);

        // Takes a table out of service or puts it back. The service refuses while guests are seated at it.
        public Task<IActionResult> OnPostAvailabilityAsync(long tableId, bool available, CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.SetTableAvailabilityAsync(ws.Restaurant.Id, tableId, available, ct); },
                available ? "Table is back in service." : "Table taken out of service.",
                ct);

        public Task<IActionResult> OnPostRemoveAsync(long tableId, CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.RemoveTableAsync(ws.Restaurant.Id, tableId, ct); },
                "Table removed. Past bookings keep it.",
                ct);

    }
}
