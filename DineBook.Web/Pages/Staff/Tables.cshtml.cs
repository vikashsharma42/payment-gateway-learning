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
    // Tables of one location: add, rename, change seats, mark private dining rooms, save the location's booking settings, and remove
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

        // The booking settings of the current location. Null until the manager saves them.
        public LocationBookingPolicy CurrentPolicy { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is not null)
            {
                Tables = Workspace.Restaurant.Tables.Where(t => t.LocationId == Workspace.Current.Id).OrderBy(t => t.Label).ToList();
                CurrentPolicy = Workspace.Current.TryGetBookingPolicy();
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

        public Task<IActionResult> OnPostRenameAsync(long tableId, string label, CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.RenameTableAsync(ws.Restaurant.Id, tableId, (label ?? string.Empty).Trim(), ct); },
                "Table renamed.",
                ct);

        public Task<IActionResult> OnPostCapacityAsync(long tableId, int capacity, CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.ChangeTableCapacityAsync(ws.Restaurant.Id, tableId, capacity, ct); },
                "Seats updated.",
                ct);

        // The edit popup saves label, seats and private room together. Each change goes through the same service call as before.
        public Task<IActionResult> OnPostEditAsync(long locationId, long tableId, string label, int capacity, bool isPrivateDining, CancellationToken ct) =>
            RunAsync(_staffLocations,
                async ws =>
                {
                    RequireAssignedLocation(ws, locationId);
                    RequireTableAtAssignedLocation(ws, tableId);
                    if (capacity < 1 || capacity > 40)
                        throw new DomainException("Seats must be 1 to 40.");

                    var table = ws.Restaurant.Tables.First(t => t.Id == tableId);
                    var newLabel = (label ?? string.Empty).Trim();

                    if (table.Label != newLabel)
                        await _admin.RenameTableAsync(ws.Restaurant.Id, tableId, newLabel, ct);

                    if (table.Capacity != capacity)
                        await _admin.ChangeTableCapacityAsync(ws.Restaurant.Id, tableId, capacity, ct);

                    if (table.IsPrivateDining != isPrivateDining)
                        await _admin.SetTablePrivateDiningAsync(ws.Restaurant.Id, tableId, isPrivateDining, ct);
                },
                "Table saved.",
                ct);

        public Task<IActionResult> OnPostPrivateAsync(long tableId, bool isPrivateDining, CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws => { RequireTableAtAssignedLocation(ws, tableId); return _admin.SetTablePrivateDiningAsync(ws.Restaurant.Id, tableId, isPrivateDining, ct); },
                isPrivateDining ? "Marked as a private dining room." : "Marked as a standard table.",
                ct);

        // The location's own limits and table sizes. Nothing here is shared with other locations.
        public Task<IActionResult> OnPostSettingsAsync(
            long locationId,
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            decimal privateDiningMinimumFoodOrder,
            string sizes,
            string depositRules,
            int changeCutoffHours,
            int depositWindowMinutes,
            int maxDepositRetries,
            CancellationToken ct) =>
            RunAsync(_staffLocations, 
                ws => { RequireAssignedLocation(ws, locationId); return _admin.SetLocationBookingPolicyAsync(
                    ws.Restaurant.Id,
                    locationId,
                    LocationBookingPolicy.Create(
                        maxGuestsPerBooking,
                        familyPartyMinGuests,
                        maxPartyGuests,
                        privateDiningMinSeats,
                        privateDiningMaxSeats,
                        maxCombinedTables,
                        privateDiningMinimumFoodOrder,
                        DineBook.Web.Helpers.BookingPolicyText.ParseTableSizes(sizes),
                        DineBook.Web.Helpers.BookingPolicyText.ParseDepositRules(depositRules),
                        changeCutoffHours,
                        depositWindowMinutes,
                        maxDepositRetries),
                    ct); },
                "Booking settings saved.",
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
