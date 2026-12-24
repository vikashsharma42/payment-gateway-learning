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
    // Booking settings of one location: guest limits, deposit rules, cutoffs and table-size bands. Read-only until the manager edits.
    public class BookingSettingsModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly IRestaurantAdminService _admin;

        public BookingSettingsModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            _staffLocations = staffLocations;
            _admin = admin;
        }

        // The booking settings of the current location. Null until the manager saves them.
        public LocationBookingPolicy CurrentPolicy { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is not null)
                CurrentPolicy = Workspace.Current.TryGetBookingPolicy();

            return Page();
        }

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

    }
}
