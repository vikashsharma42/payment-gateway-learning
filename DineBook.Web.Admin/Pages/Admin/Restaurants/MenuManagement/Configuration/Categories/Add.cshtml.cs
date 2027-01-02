using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Common.Filters;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Categories
{
    // Add category popup: a name for the menu of one location. The form posts with AJAX and gets OK back; the Menu page reloads its list on the form's event.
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
            [Required(ErrorMessage = "Enter a category name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            [PageRemote(PageHandler = "IsCategoryNameAvailable", HttpMethod = "POST", ErrorMessage = "This location already has a category with this name.")]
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

        // Adds the category to the menu of the location. A duplicate or invalid name throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, CancellationToken ct)
        {
            await _admin.AddMenuCategoryAsync(id, locationId, (Input.Name ?? string.Empty).Trim(), ct);
            return Ok();
        }

        // Remote check for the Name field (PageRemote). Returns true when the name is free.
        [SkipValidation]
        public async Task<JsonResult> OnPostIsCategoryNameAvailableAsync(long id, long locationId, CancellationToken ct)
        {
            var available = await _admin.IsMenuCategoryNameAvailableAsync(id, locationId, (Input.Name ?? string.Empty).Trim(), null, ct);
            return new JsonResult(available);
        }
    }
}
