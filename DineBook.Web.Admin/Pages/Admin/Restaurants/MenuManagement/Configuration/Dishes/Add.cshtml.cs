using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Dishes
{
    // Add dish popup: name, category, price and description of a dish on one location's menu.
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

        // Category names of the location's menu; the dish stores the name
        public SelectList CategoryOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter a dish name.")]
            [StringLength(100, ErrorMessage = "The name can be at most 100 characters.")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "Choose a category.")]
            public string Category { get; set; } = string.Empty;

            [Required(ErrorMessage = "Enter a price.")]
            public decimal Price { get; set; }

            [StringLength(300, ErrorMessage = "The description can be at most 300 characters.")]
            public string Description { get; set; } = string.Empty;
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

            var categories = await _admin.GetMenuCategoriesAsync(id, locationId, ct);
            CategoryOptions = new SelectList(categories.Select(c => new SelectListItem(c.Name, c.Name)).ToList(), "Value", "Text");
            return Page();
        }

        // Adds the dish to the location's menu. A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, CancellationToken ct)
        {
            await _admin.AddMenuItemAsync(id, locationId, (Input.Name ?? string.Empty).Trim(), (Input.Description ?? string.Empty).Trim(),
                (Input.Category ?? string.Empty).Trim(), Input.Price, ct);
            return Ok();
        }
    }
}
