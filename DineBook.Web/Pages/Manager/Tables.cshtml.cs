using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Manager
{
    // Tables of one location: add, rename, change seats, mark private dining rooms, save the location's booking settings, and remove
    public class TablesModel : ManagerPageModel
    {
        public TablesModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
            : base(staffLocations, admin)
        {
        }

        public IReadOnlyList<Table> Tables { get; private set; } = Array.Empty<Table>();

        // The booking settings of the current location. Null until the manager saves them.
        public LocationBookingPolicy CurrentPolicy { get; private set; }

        public async Task<IActionResult> OnGetAsync(long? locationId, CancellationToken ct)
        {
            await LoadWorkspaceAsync(locationId, ct);
            if (Workspace is not null)
            {
                Tables = Workspace.Restaurant.TablesAt(Workspace.Current.Id).OrderBy(t => t.Label).ToList();
                CurrentPolicy = Workspace.Current.TryGetBookingPolicy();
            }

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
            RunAsync(
                ws => Admin.SetLocationBookingPolicyAsync(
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
                        ParseTableSizes(sizes),
                        ParseDepositRules(depositRules),
                        changeCutoffHours,
                        depositWindowMinutes,
                        maxDepositRetries),
                    ct),
                "Booking settings saved.",
                ct);

        public Task<IActionResult> OnPostRemoveAsync(long tableId, CancellationToken ct) =>
            RunAsync(
                ws => Admin.RemoveTableAsync(ws.Restaurant.Id, tableId, ct),
                "Table removed. Past bookings keep it.",
                ct);

        // One "seats: minimum" pair per line, for example "2: 400". Blank lines are skipped. Text that does not fit is refused here.
        [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance",
            Justification = "IReadOnlyList is the intended return type (API design choice). Do not change it to a concrete type.")]
        private static IReadOnlyList<TableSizeOption> ParseTableSizes(string text)
        {
            var lines = (text ?? string.Empty).Split('\n');
            var sizes = new List<TableSizeOption>();

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                var parts = line.Split(':');
                if (parts.Length != 2
                    || !int.TryParse(parts[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var seats)
                    || !decimal.TryParse(parts[1].Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var minimum))
                {
                    throw new DomainException($"Table size line {i + 1} (\"{line}\") must read \"seats: minimum food order\", for example \"2: 400\".");
                }

                sizes.Add(new TableSizeOption(seats, minimum));
            }

            return sizes.AsReadOnly();
        }

        // One deposit rule per line: "kind, fewest guests, most guests, base amount, advance %, cancellation %".
        // For example "Standard, 1, 10, 1500, 40, 20". Blank lines are skipped. Text that does not fit is refused here.
        [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance",
            Justification = "IReadOnlyList is the intended return type (API design choice). Do not change it to a concrete type.")]
        private static IReadOnlyList<DepositRuleOption> ParseDepositRules(string text)
        {
            var lines = (text ?? string.Empty).Split('\n');
            var rules = new List<DepositRuleOption>();

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                var parts = line.Split(',').Select(p => p.Trim()).ToArray();
                if (parts.Length != 6
                    || !Enum.TryParse<ReservationKind>(parts[0], true, out var kind)
                    || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var fromGuests)
                    || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var toGuests)
                    || !decimal.TryParse(parts[3], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var baseAmount)
                    || !decimal.TryParse(parts[4], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var advancePercent)
                    || !decimal.TryParse(parts[5], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var cancellationPercent))
                {
                    throw new DomainException($"Deposit line {i + 1} (\"{line}\") must read \"kind, fewest guests, most guests, base amount, advance %, cancellation %\", for example \"Standard, 1, 10, 1500, 40, 20\".");
                }

                rules.Add(new DepositRuleOption(kind, fromGuests, toGuests, baseAmount, advancePercent, cancellationPercent));
            }

            return rules.AsReadOnly();
        }
    }
}
