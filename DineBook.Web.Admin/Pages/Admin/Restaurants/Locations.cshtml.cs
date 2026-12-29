using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    // Locations of one restaurant. Adding one is a popup page (Locations/Add).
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

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            return Restaurant is null ? NotFound() : Page();
        }

        // Location rows for the table (AJAX). A restaurant has a few locations, so the table is not paged on the server.
        public async Task<IActionResult> OnPostLocationsDataAsync(long id, CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (restaurant is null)
                return NotFound();

            var rows = restaurant.Locations.OrderBy(l => l.Id).Select(location => new
            {
                id = location.Id,
                name = location.IsDefault ? location.Name + " (default)" : location.Name,
                address = location.Address is null
                    ? "—"
                    : $"{location.Address.Street}, {location.Address.City}, {location.Address.State} {location.Address.ZipCode}",
                contact = string.Join(" · ", new[] { location.Phone, location.Email }.Where(v => !string.IsNullOrWhiteSpace(v))),
                isOpen = location.Status == Status.Active
            }).ToArray();

            return new JsonResult(new { data = rows });
        }

        // Closes or reopens one location. The service refuses to close the last open location (a DomainException).
        // Returns JSON for a toastr message; the table reloads on success.
        public async Task<IActionResult> OnPostSetActiveAsync(long id, long locationId, bool active, CancellationToken ct)
        {
            try
            {
                await _admin.SetLocationActiveAsync(id, locationId, active, ct);
                return new JsonResult(new { ok = true, type = "success", message = active ? "Location is open." : "Location is closed." });
            }
            catch (DomainException ex)
            {
                return new JsonResult(new { ok = false, type = "error", message = ex.Message }) { StatusCode = 400 };
            }
        }

    }
}
