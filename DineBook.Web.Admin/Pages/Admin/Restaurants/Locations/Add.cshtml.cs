using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.Locations
{
    // Add location popup. The Locations page loads it into its modal, and the form posts with AJAX and gets OK back.
    public class AddModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public AddModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        public Restaurant Restaurant { get; private set; }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            [Required(ErrorMessage = "Location name is required.")]
            [StringLength(100)]
            public string Name { get; set; }

            public string Phone { get; set; }

            [Required(ErrorMessage = "Location email is required.")]
            [StringLength(254)]
            [EmailAddress]
            public string Email { get; set; }

            [Required(ErrorMessage = "Street is required.")]
            [StringLength(200)]
            public string Street { get; set; }

            [Required(ErrorMessage = "City is required.")]
            [StringLength(100)]
            public string City { get; set; }

            [Required(ErrorMessage = "State is required.")]
            [StringLength(100)]
            public string State { get; set; }

            [Required(ErrorMessage = "Country is required.")]
            [StringLength(100)]
            public string Country { get; set; } = "India";

            [Required(ErrorMessage = "Zip code is required.")]
            [StringLength(20)]
            public string ZipCode { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            return Restaurant is null ? NotFound() : Page();
        }

        // A failed validation or a DomainException is answered as JSON by the shared filters, for the form's onFailure callback.
        public async Task<IActionResult> OnPostAsync(long id, CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (restaurant is null)
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            await _admin.AddLocationAsync(id, new AddLocationRequest(
                Input.Name, Input.Street, Input.City, Input.State, Input.Country, Input.ZipCode, Input.Phone, Input.Email), ct);

            return Ok();
        }
    }
}
