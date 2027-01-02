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
    // Edit menu popup: the name of one menu on one location.
    public class EditModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public EditModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long MenuId { get; private set; }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter a menu name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            [PageRemote(PageHandler = "IsMenuNameAvailable", HttpMethod = "POST", ErrorMessage = "This location already has a menu with that name.")]
            public string Name { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long menuId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            MenuId = menuId;

            var tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            var menu = tables.Menus.FirstOrDefault(m => m.Id == menuId);
            if (menu is null)
                return NotFound();

            Input = new InputModal { Name = menu.Name };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long menuId, CancellationToken ct)
        {
            await _admin.RenameMenuAsync(id, locationId, menuId, (Input.Name ?? string.Empty).Trim(), ct);
            return Ok();
        }

        // Remote check for the Name field (PageRemote). The menu itself is excluded from the check.
        [SkipValidation]
        public async Task<JsonResult> OnPostIsMenuNameAvailableAsync(long id, long locationId, long menuId, CancellationToken ct)
        {
            var available = await _admin.IsMenuNameAvailableAsync(id, locationId, (Input.Name ?? string.Empty).Trim(), menuId, ct);
            return new JsonResult(available);
        }
    }
}
