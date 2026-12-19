using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Models;
using DineBook.Web.Infrastructure;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/Profile: the signed-in customer's own details. The restaurant in the address is where they are signed in.
    public class ProfileModel : AppPageModel
    {
        private readonly ICustomerService _customers;
        private readonly IReservationService _reservations;

        public ProfileModel(ICustomerService customers, IReservationService reservations)
        {
            _customers = customers;
            _reservations = reservations;
        }

        // Restaurant web address from the URL
        [FromRoute]
        public string Slug { get; set; } = string.Empty;

        public Restaurant Restaurant { get; private set; }

        [BindProperty]
        public CustomerProfileDto Input { get; set; } = new();

        // Shown but not editable here. Changing the sign-in email is not part of this version.
        public string Email { get; private set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var denied = await EnsureCustomerAsync(ct);
            if (denied is not null)
                return denied;

            var profile = await _customers.GetProfileAsync(CurrentUserId, ct);
            Email = profile.Email;
            Input = new CustomerProfileDto
            {
                FirstName = profile.FirstName,
                LastName = profile.LastName,
                CountryCode = profile.CountryCode,
                Phone = DineBook.Domain.ValueObjects.PhoneNumbers.National(profile.CountryCode, profile.Phone ?? string.Empty)
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            var denied = await EnsureCustomerAsync(ct);
            if (denied is not null)
                return denied;

            if (!ModelState.IsValid)
            {
                await LoadEmailAsync(ct);
                return Page();
            }

            try
            {
                await _customers.UpdateProfileAsync(CurrentUserId, Input.FirstName, Input.LastName, Input.CountryCode,
                    DineBook.Domain.ValueObjects.PhoneNumbers.Resolve(Input.CountryCode, Input.Phone), ct);
                ToastSuccess("Your profile has been updated.");
                return RedirectToPage(new { slug = Slug });
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await LoadEmailAsync(ct);
                return Page();
            }
        }

        // Loads the restaurant and checks the visitor is a signed-in customer. Returns a result to send back, or null to continue.
        private async Task<IActionResult> EnsureCustomerAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return NotFoundWithToast(RestaurantNotFoundMessage);

            // Only customers of this restaurant have a profile here. Everyone else signs in here first.
            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/LocationLogin", new { slug = Slug, ReturnUrl = Request.Path.ToString() });

            return null;
        }

        private async Task LoadEmailAsync(CancellationToken ct)
        {
            Email = (await _customers.GetProfileAsync(CurrentUserId, ct)).Email;
        }

        public class CustomerProfileDto
        {
            [Required(ErrorMessage = "First name is required.")]
            [StringLength(100)]
            [Display(Name = "First name")]
            public string FirstName { get; set; }

            [Required(ErrorMessage = "Last name is required.")]
            [StringLength(100)]
            [Display(Name = "Last name")]
            public string LastName { get; set; }

            [Required(ErrorMessage = "Choose your country.")]
            [Display(Name = "Country")]
            public Country CountryCode { get; set; } = CountryRules.Default;

            [Required(ErrorMessage = "Phone is required.")]
            [RegularExpression(@"^\+?[0-9 ]{4,20}$", ErrorMessage = "Enter a valid phone number.")]
            [Display(Name = "Phone")]
            public string Phone { get; set; }
        }
    }
}
