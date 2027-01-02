using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Common.Filters;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Menus
{
    // Add menu popup: a menu name (for example Lunch) on one location.
    public class AddModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public AddModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter a menu name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            [PageRemote(PageHandler = "IsMenuNameAvailable", HttpMethod = "POST", ErrorMessage = "This location already has a menu with that name.")]
            public string Name { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;

            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            var location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return NotFound();

            LocationName = location.Name;
            return Page();
        }

        // A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, CancellationToken ct)
        {
            await _admin.AddMenuAsync(id, locationId, (Input.Name ?? string.Empty).Trim(), ct);
            return Ok();
        }

        // Remote check for the Name field (PageRemote). Returns true when the name is free.
        [SkipValidation]
        public async Task<JsonResult> OnPostIsMenuNameAvailableAsync(long id, long locationId, CancellationToken ct)
        {
            var available = await _admin.IsMenuNameAvailableAsync(id, locationId, (Input.Name ?? string.Empty).Trim(), null, ct);
            return new JsonResult(available);
        }
    }
}
