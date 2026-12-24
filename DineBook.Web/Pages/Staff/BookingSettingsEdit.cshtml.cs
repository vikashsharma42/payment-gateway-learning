using DineBook.Application.Services.Interface;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff
{
    // Edit form for one location's booking settings. A successful save returns to Booking settings.
    public class BookingSettingsEditModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly IRestaurantAdminService _admin;

        public BookingSettingsEditModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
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
        // A rule that fails is shown by DomainErrorPageFilter as a toast, and the form reloads.
        public async Task<IActionResult> OnPostSettingsAsync(
            string slug,
            string locationSlug,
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
            CancellationToken ct)
        {
            var workspace = await _staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct)
                ?? throw new DomainException("You are not assigned to a location. Ask an admin to assign you.");
            RequireAssignedLocation(workspace, locationId);

            await _admin.SetLocationBookingPolicyAsync(
                workspace.Restaurant.Id,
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
                ct);

            ToastSuccess("Booking settings saved.");
            return RedirectToPage("/Staff/BookingSettings", new { slug, locationSlug });
        }
    }
}
