using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuCategories
{
    // Add category popup: a name for the menu of one location. The form posts with AJAX and gets OK back; the Menu page reloads its list on the form's event.
    public class AddModel(IReservationService reservations, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IReservationService _reservations = reservations;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;

            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct);
            Location location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return NotFound();

            LocationName = location.Name;
            return Page();
        }

        // Adds the category to the menu of the location. A duplicate or invalid name throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, string name, CancellationToken ct)
        {
            await _admin.AddMenuCategoryAsync(id, locationId, (name ?? string.Empty).Trim(), ct);
            return Ok();
        }
    }
}
