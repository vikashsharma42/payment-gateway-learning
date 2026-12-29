using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff
{
    // /{slug}/{locationSlug}/login: staff and managers of that restaurant. Customers sign in on the customer site.
    // /{slug}/login (no location) is mapped to this same page in Startup.cs and uses the restaurant's default location.
    // Administrators sign in at /admin/login (Admin/Login).
    [EnableRateLimiting("auth")]
    public class LocationLoginModel : AppPageModel
    {
        private readonly IWebAuthenticationService _authentication;
        private readonly IReservationService _reservations;
        private readonly ISecurityService _security;

        public LocationLoginModel(IWebAuthenticationService authentication, IReservationService reservations, ISecurityService security)
        {
            _authentication = authentication;
            _reservations = reservations;
            _security = security;
        }

        [FromRoute]
        public string Slug { get; set; }

        // Empty on /{slug}/login
        [FromRoute]
        public string LocationSlug { get; set; }

        [BindProperty]
        public InputModal Input { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Denied { get; set; }

        public Restaurant Restaurant { get; private set; }

        public Location Location { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFoundWithToast(LocationNotFoundMessage);

            if (Denied)
                ToastWarning("This account does not have access to that page. Sign in with a different account.");

            // Already signed in here: skip the form and go where this account belongs.
            // A customer of another restaurant stays on this form, so the address never shows another restaurant's pages.
            if (IsAuthenticated && (CurrentUserRole != UserRole.Customer || CurrentUserRestaurantId == Restaurant.Id))
            {
                var result = GoAfterSignIn(CurrentUserRole);
                if (result is not null)
                    return result;
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFoundWithToast(LocationNotFoundMessage);

            if (!ModelState.IsValid)
                return Page();

            var email = Input.Email.Trim().ToLowerInvariant();
            var address = ClientInfo.Address(HttpContext);
            var agent = ClientInfo.Agent(HttpContext);
            var path = Request.Path.Value ?? string.Empty;

            // Brute-force protection: repeated failures for this account or address pause sign-in for a while
            if (await _security.IsSignInLockedAsync(email, address, ct))
            {
                await _security.RecordAsync(SecurityEventKind.LoginLocked, address, agent, Request.Method, path, email,
                    "Sign-in paused after repeated failures", true, ct);
                ToastError("Too many failed sign-in attempts. Wait 15 minutes, then try again.");
                return Page();
            }

            var user = await _authentication.LoginAsync(Input.Email.Trim(), Input.Password, Restaurant.Id, ct, new[] { UserRole.Staff, UserRole.Manager }, "Customers sign in on the restaurant booking site.");
            if (user is null)
            {
                await _security.RecordAsync(SecurityEventKind.LoginFailed, address, agent, Request.Method, path, email,
                    "Wrong email or password", false, ct);
                ToastError("The email or password is incorrect for this restaurant.");
                return Page();
            }

            ToastSuccess($"Welcome back, {user.FirstName}.");
            return GoAfterSignIn(UserClaimsFactory.RoleOf(user)) ?? Page();
        }

        // A safe ReturnUrl wins; staff and managers go to the staff dashboard; customers land on this location.
        private IActionResult GoAfterSignIn(UserRole role) =>
            RedirectAfterSignIn(role, Restaurant.Slug, ReturnUrl, Location.Slug);

        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return false;

            // The location in the address, or the restaurant's default location when there is none
            Location = string.IsNullOrWhiteSpace(LocationSlug)
                ? (Restaurant.DefaultLocation is { Status: DineBook.Domain.Enums.Status.Active } d ? d : Restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active).FirstOrDefault())
                : Restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active).FirstOrDefault(l => string.Equals(l.Slug, LocationSlug, StringComparison.OrdinalIgnoreCase));

            return Location is not null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            [Required(ErrorMessage = "Enter your email.")]
            [EmailAddress(ErrorMessage = "Enter a valid email.")]
            [StringLength(254)]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Enter your password.")]
            [StringLength(128)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }
        }
    }
}
