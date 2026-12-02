using DineBook.Application.Services.Interface;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // Old address /{slug}/Login. Sign-in now lives at /{slug}/{locationSlug}/Login, so this forwards to the
    // restaurant's default location (keeping ReturnUrl and Denied). Links that only know the restaurant use it.
    public class LoginRedirectModel : AppPageModel
    {
        private readonly IReservationService _reservations;

        public LoginRedirectModel(IReservationService reservations)
        {
            _reservations = reservations;
        }

        [FromRoute]
        public string Slug { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(string returnUrl, bool denied, CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (restaurant is null || !restaurant.IsActive)
                return NotFound();

            var location = restaurant.ActiveLocations.FirstOrDefault(l => l.IsDefault)
                ?? restaurant.ActiveLocations.OrderBy(l => l.Id).FirstOrDefault();
            if (location is null)
                return NotFound();

            return RedirectToPage("/Restaurants/LocationLogin", new { slug = restaurant.Slug, locationSlug = location.Slug, returnUrl, denied });
        }
    }
}
