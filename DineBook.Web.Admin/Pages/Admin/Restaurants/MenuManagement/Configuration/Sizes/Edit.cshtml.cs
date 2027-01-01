using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Sizes
{
    // Edit size popup: name, price and availability of one size. The form posts with AJAX and gets OK back.
    public class EditModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public EditModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long VariantId { get; private set; }

        public string DishName { get; private set; } = string.Empty;

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter a size name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "Enter a price.")]
            public decimal Price { get; set; }

            [Display(Name = "Available to order")]
            public bool IsAvailable { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long variantId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            VariantId = variantId;

            var tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            var variant = tables.Variants.FirstOrDefault(v => v.Id == variantId);
            if (variant is null)
                return NotFound();

            DishName = variant.MenuItem.Name;
            Input = new InputModal
            {
                Name = variant.Name,
                Price = variant.Price.Amount,
                IsAvailable = variant.IsAvailable
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long variantId, CancellationToken ct)
        {
            await _admin.UpdateVariantAsync(id, locationId, variantId, (Input.Name ?? string.Empty).Trim(), Input.Price, Input.IsAvailable, ct);
            return Ok();
        }
    }
}
