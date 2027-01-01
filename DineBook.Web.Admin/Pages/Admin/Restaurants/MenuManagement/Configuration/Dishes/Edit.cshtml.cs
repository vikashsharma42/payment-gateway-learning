using DineBook.Application.Services.Interface;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Dishes
{
    // Edit dish popup: name, price, photo URL and description of one dish. The form posts with AJAX and gets OK back.
    public class EditModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public EditModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long MenuItemId { get; private set; }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter a dish name.")]
            [StringLength(100, ErrorMessage = "The name can be at most 100 characters.")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "Enter a price.")]
            public decimal Price { get; set; }

            [StringLength(500, ErrorMessage = "The photo address can be at most 500 characters.")]
            public string ImageUrl { get; set; } = string.Empty;

            [StringLength(300, ErrorMessage = "The description can be at most 300 characters.")]
            public string Description { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long menuItemId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            MenuItemId = menuItemId;

            var items = await _admin.GetMenuAsync(id, locationId, ct);
            var item = items.FirstOrDefault(i => i.Id == menuItemId);
            if (item is null)
                return NotFound();

            Input = new InputModal
            {
                Name = item.Name,
                Price = item.Price.Amount,
                ImageUrl = item.ImageUrl ?? string.Empty,
                Description = item.Description ?? string.Empty
            };
            return Page();
        }

        // Saves the dish after checking it is on this location's menu, because the service looks dishes up by id.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, long menuItemId, CancellationToken ct)
        {
            var items = await _admin.GetMenuAsync(id, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("This dish is not on this location's menu.");

            await _admin.UpdateMenuItemAsync(id, menuItemId, (Input.Name ?? string.Empty).Trim(), (Input.Description ?? string.Empty).Trim(),
                Input.Price, (Input.ImageUrl ?? string.Empty).Trim(), ct);
            return Ok();
        }
    }
}
