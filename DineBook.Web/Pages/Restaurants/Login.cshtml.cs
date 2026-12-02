using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/{locationSlug}/login: the sign-in for customers, staff and managers of one restaurant.
    // Administrators sign in at /admin/login.
    [EnableRateLimiting("auth")]
    public class LoginModel : SignInPageModel
    {
        private readonly IReservationService _reservations;

        public LoginModel(IWebAuthenticationService authentication, IReservationService reservations, ISecurityService security)
            : base(authentication, security)
        {
            _reservations = reservations;
        }

        [FromRoute]
        public string Slug { get; set; }

        [FromRoute]
        public string LocationSlug { get; set; }

        // The restaurant and open location named in the URL
        public Restaurant Restaurant { get; private set; }

        public Location SelectedLocation { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return NotFound();

            WarnIfDenied();

            // Already signed in to this restaurant: skip the form and go where this account belongs
            if (IsAuthenticated && BelongsHere(CurrentUserRole, CurrentUserRestaurantId))
                return AfterSignIn(CurrentUserRole);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            // The same email can belong to different restaurants, so the sign-in is checked within this one
            var user = await TrySignInAsync(Restaurant.Id, "That email or password is not correct for this restaurant.", ct);
            if (user is null)
                return Page();

            return AfterSignIn(user.Role);
        }

        // Admins have no restaurant. Everyone else must be an account of this restaurant.
        private bool BelongsHere(UserRole role, long restaurantId) =>
            role != UserRole.Admin && restaurantId == Restaurant.Id;

        private IActionResult AfterSignIn(UserRole role)
        {
            // Staff start at the location whose address they signed in at
            if (role is UserRole.Staff or UserRole.Manager)
            {
                Response.Cookies.Append(Staff.DashboardModel.LocationCookie, SelectedLocation.Id.ToString(CultureInfo.InvariantCulture), new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    IsEssential = true,
                    Expires = DateTimeOffset.UtcNow.AddDays(30)
                });
            }

            return RedirectAfterSignIn(role, Restaurant.Slug, SelectedLocation.Slug, ReturnUrl);
        }

        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return false;

            SelectedLocation = Restaurant.ActiveLocations
                .FirstOrDefault(l => string.Equals(l.Slug, LocationSlug, StringComparison.OrdinalIgnoreCase));
            return SelectedLocation is not null;
        }
    }
}
