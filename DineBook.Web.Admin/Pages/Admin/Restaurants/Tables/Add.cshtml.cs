using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.Tables
{
    // Add table popup. The Tables page loads it into the shared popup host; the form posts with AJAX and gets JSON back.
    public class AddModel(IReservationService reservations, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IReservationService _reservations = reservations;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        [BindProperty]
        public InputModal Input { get; set; } = new();

        [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            [Required(ErrorMessage = "Table label is required.")]
            [StringLength(20)]
            public string Label { get; set; }

            [Range(1, 40, ErrorMessage = "Seats must be 1 to 40.")]
            public int Capacity { get; set; } = 2;

            public bool IsPrivateDining { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            if (!await LoadLocationAsync(id, locationId, ct))
                return NotFound();

            return Page();
        }

        // A failed validation or a DomainException is answered as JSON by the shared filters, for the form's onFailure callback.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            if (!await LoadLocationAsync(id, locationId, ct))
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            if (Input.IsPrivateDining)
                await _admin.AddPrivateDiningRoomAsync(id, locationId, Input.Label, Input.Capacity, ct);
            else
                await _admin.AddTableAsync(id, locationId, Input.Label, Input.Capacity, ct);

            return Ok();
        }

        // Confirms the location belongs to this restaurant, and reads its name. False when it does not.
        private async Task<bool> LoadLocationAsync(long id, long locationId, CancellationToken ct)
        {
            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct);
            Location location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return false;

            LocationName = location.Name;
            return true;
        }
    }
}
