using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Manager
{
    // Tables of one location: add, rename, change seats, mark private dining rooms, set the table sizes, and remove
    public class TablesModel : ManagerPageModel
    {
        public TablesModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
            : base(staffLocations, admin)
        {
        }

        public IReadOnlyList<Table> Tables { get; private set; } = Array.Empty<Table>();

        public async Task<IActionResult> OnGetAsync(long? locationId, CancellationToken ct)
        {
            await LoadWorkspaceAsync(locationId, ct);
            if (Workspace is not null)
                Tables = Workspace.Restaurant.TablesAt(Workspace.Current.Id).OrderBy(t => t.Label).ToList();

            return Page();
        }

        public Task<IActionResult> OnPostAddAsync(long locationId, string label, int capacity, bool privateDining, CancellationToken ct) =>
            RunAsync(
                ws => privateDining
                    ? Admin.AddPrivateDiningRoomAsync(ws.Restaurant.Id, locationId, (label ?? string.Empty).Trim(), capacity, ct)
                    : Admin.AddTableAsync(ws.Restaurant.Id, locationId, (label ?? string.Empty).Trim(), capacity, ct),
                privateDining ? "Private dining room added." : "Table added.",
                ct);

        public Task<IActionResult> OnPostRenameAsync(long tableId, string label, CancellationToken ct) =>
            RunAsync(
                ws => Admin.RenameTableAsync(ws.Restaurant.Id, tableId, (label ?? string.Empty).Trim(), ct),
                "Table renamed.",
                ct);

        public Task<IActionResult> OnPostCapacityAsync(long tableId, int capacity, CancellationToken ct) =>
            RunAsync(
                ws => Admin.ChangeTableCapacityAsync(ws.Restaurant.Id, tableId, capacity, ct),
                "Seats updated.",
                ct);

        public Task<IActionResult> OnPostPrivateAsync(long tableId, bool isPrivateDining, CancellationToken ct) =>
            RunAsync(
                ws => Admin.SetTablePrivateDiningAsync(ws.Restaurant.Id, tableId, isPrivateDining, ct),
                isPrivateDining ? "Marked as a private dining room." : "Marked as a standard table.",
                ct);

        public Task<IActionResult> OnPostSizesAsync(long locationId, string sizes, CancellationToken ct) =>
            RunAsync(
                ws => Admin.SetLocationTableCapacitiesAsync(ws.Restaurant.Id, locationId, ParseSizes(sizes), ct),
                "Table sizes saved.",
                ct);

        public Task<IActionResult> OnPostRemoveAsync(long tableId, CancellationToken ct) =>
            RunAsync(
                ws => Admin.RemoveTableAsync(ws.Restaurant.Id, tableId, ct),
                "Table removed. Past bookings keep it.",
                ct);

        // "1, 2, 4, 6" to a list of sizes. Text that is not whole numbers is refused here.
        private static IReadOnlyList<int> ParseSizes(string text)
        {
            var parts = (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var sizes = new List<int>();

            foreach (var part in parts)
            {
                if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var size))
                    throw new DomainException("Table sizes must be whole numbers, separated by commas.");

                sizes.Add(size);
            }

            return sizes;
        }
    }
}
