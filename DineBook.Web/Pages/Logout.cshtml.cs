using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.ValueObjects;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages
{
    // The one sign-out for every role (admin, staff, manager, customer). Anyone may open it;
    // signing out when not signed in does nothing harmful.
    //
    // The restaurant comes from the address the user is on (the ?slug= value the sign-out form carries).
    // When the page has no address (the sign-out modal in the header or sidebar), it comes from the
    // signed-in account's own restaurant. After sign-out the user lands on that restaurant's page for their role.
    public class LogoutModel : AppPageModel
    {
        private readonly IWebAuthenticationService _authentication;
        private readonly IReservationService _reservations;

        public LogoutModel(IWebAuthenticationService authentication, IReservationService reservations)
        {
            _authentication = authentication;
            _reservations = reservations;
        }

        public bool IsSignedIn => IsAuthenticated;

        // Restaurant web address of the page the user signed out from. Empty on a page with no restaurant address.
        [FromQuery]
        public string Slug { get; set; }

        // Where "Stay signed in" goes
        public string CancelPage { get; private set; }

        public string CancelSlug { get; private set; }

        public async Task OnGetAsync(CancellationToken ct)
        {
            if (!IsAuthenticated)
                return;

            var restaurant = await ResolveCurrentRestaurantAsync(ct);
            if (restaurant is not null)
            {
                CancelPage = "/Restaurants/Index";
                CancelSlug = restaurant.Slug;
                return;
            }

            switch (CurrentUserRole)
            {
                case UserRole.Admin:
                    CancelPage = "/Admin/Dashboard";
                    break;
                case UserRole.Staff:
                case UserRole.Manager:
                    CancelPage = "/Staff/Dashboard";
                    break;
            }
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            // Resolved before signing out, while the request still names the restaurant the user is viewing
            var isCustomer = IsAuthenticated && CurrentUserRole == UserRole.Customer;
            var wasAdmin = IsAuthenticated && CurrentUserRole == UserRole.Admin;
            var restaurant = await ResolveCurrentRestaurantAsync(ct);

            await _authentication.LogoutAsync(ct);

            // The chosen staff location belongs to the session that is ending
            Response.Cookies.Delete(Staff.IndexModel.LocationCookie);

            ToastSuccess("You have signed out.");

            // Customers return to the restaurant they were viewing; everyone else goes to the sign-in page
            if (isCustomer && restaurant is not null)
                return RedirectToPage("/Restaurants/Index", new { slug = restaurant.Slug });

            // Staff and managers sign in at their restaurant's default location, administrators at /admin/login
            if (!wasAdmin && restaurant is not null)
            {
                var location = restaurant.DefaultLocation is { Status: DineBook.Domain.Enums.Status.Active } d
                    ? d
                    : restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active).FirstOrDefault();

                if (location is not null)
                    return RedirectToPage("/Restaurants/LocationLogin", new { slug = restaurant.Slug, locationSlug = location.Slug });
            }

            // Administrators sign in at /Admin/Login. Anyone else with no restaurant goes to the public home page.
            return wasAdmin ? RedirectToPage("/Admin/Login") : Redirect("/");
        }

        // The restaurant of the page the user signed out from (?slug=). When there is none (the header or sidebar
        // sign-out modal), the signed-in account's own restaurant. Administrators have none.
        private async Task<Restaurant> ResolveCurrentRestaurantAsync(CancellationToken ct)
        {
            var fromAddress = await ResolveRestaurantAsync(ct);
            if (fromAddress is not null || !IsAuthenticated || CurrentUserRestaurantId == 0)
                return fromAddress;

            var own = await _reservations.GetRestaurantAsync(CurrentUserRestaurantId, ct);
            return own is { IsActive: true } ? own : null;
        }

        // The restaurant named by ?slug=, only when the address is well formed and the restaurant is open.
        // Null otherwise, so a bad or stale value never sends the user to an unknown page.
        private async Task<Restaurant> ResolveRestaurantAsync(CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(Slug) || !RestaurantSlug.IsValid(Slug))
                return null;

            var restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            return restaurant is { IsActive: true } ? restaurant : null;
        }
    }
}