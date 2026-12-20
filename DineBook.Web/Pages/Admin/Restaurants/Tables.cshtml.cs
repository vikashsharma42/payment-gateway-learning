using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    // Tables of one location of a restaurant, and adding a table or a private dining room
    public class TablesModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public TablesModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        public Restaurant Restaurant { get; private set; }

        public Location Location { get; private set; }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            public long LocationId { get; set; }

            [Required(ErrorMessage = "Table label is required.")]
            [StringLength(20)]
            public string Label { get; set; }

            [Range(1, 40, ErrorMessage = "Seats must be 1 to 40.")]
            public int Capacity { get; set; } = 2;

            public bool IsPrivateDining { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long? locationId, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            Location = Restaurant.Locations.FirstOrDefault(l => l.Id == locationId)
                ?? Restaurant.DefaultLocation
                ?? Restaurant.Locations.FirstOrDefault();

            Input.LocationId = Location?.Id ?? 0;
            return Page();
        }

        public async Task<IActionResult> OnPostAddAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            Location = Restaurant.Locations.FirstOrDefault(l => l.Id == Input.LocationId);
            if (Location is null)
                ModelState.AddModelError(string.Empty, "Choose a location first.");

            if (!ModelState.IsValid)
                return Page();

            try
            {
                if (Input.IsPrivateDining)
                    await _admin.AddPrivateDiningRoomAsync(id, Input.LocationId, Input.Label, Input.Capacity, ct);
                else
                    await _admin.AddTableAsync(id, Input.LocationId, Input.Label, Input.Capacity, ct);

                ToastSuccess(Input.IsPrivateDining ? "Private dining room added." : "Table added.");
                return RedirectToPage("/Admin/Restaurants/Tables", new { id, locationId = Input.LocationId });
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return Page();
            }
        }
    }
}
