using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Choices
{
    // Edit choice popup: name and the fewest and most picks of one choice group. The form posts with AJAX and gets OK back.
    public class EditModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public EditModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long GroupId { get; private set; }

        public string DishName { get; private set; } = string.Empty;

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter a choice name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            public string Name { get; set; } = string.Empty;

            [Display(Name = "Fewest choices")]
            public int MinSelect { get; set; }

            [Display(Name = "Most choices")]
            public int MaxSelect { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long groupId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            GroupId = groupId;

            var tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            var group = tables.ModifierGroups.FirstOrDefault(g => g.Id == groupId);
            if (group is null)
                return NotFound();

            DishName = group.MenuItem.Name;
            Input = new InputModal
            {
                Name = group.Name,
                MinSelect = group.MinSelect,
                MaxSelect = group.MaxSelect
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long groupId, CancellationToken ct)
        {
            await _admin.UpdateModifierGroupAsync(id, locationId, groupId, (Input.Name ?? string.Empty).Trim(), Input.MinSelect, Input.MaxSelect, ct);
            return Ok();
        }
    }
}
