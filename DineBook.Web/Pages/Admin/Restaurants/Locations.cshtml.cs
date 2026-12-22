using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    // Locations of one restaurant, and adding a new one
    public class LocationsModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public LocationsModel(IReservationService reservations, IRestaurantAdminService admin)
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

            public Country PhoneCountry { get; set; } = CountryRules.Default;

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

        public async Task<IActionResult> OnPostAddAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            var phone = ResolvePhone(Input.PhoneCountry, Input.Phone, "Input.Phone");
            if (!ModelState.IsValid)
                return Page();

            try
            {
                await _admin.AddLocationAsync(id, new AddLocationRequest(
                    Input.Name, Input.Street, Input.City, Input.State, Input.Country, Input.ZipCode, phone, Input.Email), ct);

                ToastSuccess("Location added.");
                return RedirectToPage("/Admin/Restaurants/Locations", new { id });
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return Page();
            }
        }

        // Closes or reopens one location. The service refuses to close the last open location (a DomainException, shown by the error filter).
        public async Task<IActionResult> OnPostSetActiveAsync(long id, long locationId, bool active, CancellationToken ct)
        {
            await _admin.SetLocationActiveAsync(id, locationId, active, ct);

            ToastSuccess(active ? "Location is open." : "Location is closed.");
            return RedirectToPage("/Admin/Restaurants/Locations", new { id });
        }

        private string ResolvePhone(Country country, string typed, string field)
        {
            if (string.IsNullOrWhiteSpace(typed))
                return null;

            try
            {
                return "+" + DineBook.Domain.ValueObjects.PhoneNumbers.Resolve(country, typed);
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(field, ex.Message);
                return null;
            }
        }
    }
}
