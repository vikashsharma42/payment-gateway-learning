using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Options
{
    // Edit option popup: name and price of one option. The form posts with AJAX and gets OK back.
    public class EditModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public EditModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long OptionId { get; private set; }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter an option name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            public string Name { get; set; } = string.Empty;

            public decimal Price { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long optionId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            OptionId = optionId;

            var tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            var option = tables.ModifierOptions.FirstOrDefault(o => o.Id == optionId);
            if (option is null)
                return NotFound();

            Input = new InputModal
            {
                Name = option.Name,
                Price = option.Price.Amount
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long optionId, CancellationToken ct)
        {
            await _admin.UpdateModifierOptionAsync(id, locationId, optionId, (Input.Name ?? string.Empty).Trim(), Input.Price, ct);
            return Ok();
        }
    }
}
