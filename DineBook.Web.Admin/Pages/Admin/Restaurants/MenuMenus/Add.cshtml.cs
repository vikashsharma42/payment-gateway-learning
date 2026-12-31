using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuMenus
{
    // Add menu popup: a menu name (for example Lunch) on one location.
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

        // A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, string name, CancellationToken ct)
        {
            await _admin.AddMenuAsync(id, locationId, (name ?? string.Empty).Trim(), ct);
            return Ok();
        }
    }
}
