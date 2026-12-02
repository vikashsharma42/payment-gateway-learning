using DineBook.Application.Services.Interface;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/Login has no location, so it forwards to the sign-in of the restaurant's default location.
    // Pages that know only the restaurant (profile, orders, ...) send signed-out visitors here.
    public class SignInModel : AppPageModel
    {
        private readonly IReservationService _reservations;

        public SignInModel(IReservationService reservations)
        {
            _reservations = reservations;
        }

        [FromRoute]
        public string Slug { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (restaurant is null || !restaurant.IsActive)
                return NotFound();

            var location = restaurant.DefaultLocation is { IsActive: true } defaultLocation
                ? defaultLocation
                : restaurant.ActiveLocations.FirstOrDefault();
            if (location is null)
                return NotFound();

            return RedirectToPage("/Restaurants/SignIn/", new { slug = restaurant.Slug, locationSlug = location.Slug, ReturnUrl });
        }
    }
}
