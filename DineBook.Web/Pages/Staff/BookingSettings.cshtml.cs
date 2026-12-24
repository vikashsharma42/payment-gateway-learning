using DineBook.Application.Services.Interface;
using DineBook.Domain.Helpers;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff
{
    // Booking settings of one location, read-only. The Edit settings page changes them.
    public class BookingSettingsModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;

        public BookingSettingsModel(IStaffLocationService staffLocations)
        {
            _staffLocations = staffLocations;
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
    }
}
