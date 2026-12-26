using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Menus
{
    // Rename menu popup
    public class EditModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly IRestaurantAdminService _admin;

        public EditModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            _staffLocations = staffLocations;
            _admin = admin;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            public long MenuId { get; set; }

            [Required(ErrorMessage = "Enter a menu name.")]
            [StringLength(60, ErrorMessage = "The name can be at most 60 characters.")]
            public string Name { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is null)
                return NotFound();

            var menu = (await _admin.GetMenuTablesAsync(Workspace.Restaurant.Id, Workspace.Current.Id, ct)).Menus.FirstOrDefault(m => m.Id == id);
            if (menu is null)
                return NotFound();

            Input = new InputModel { MenuId = menu.Id, Name = menu.Name };
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var menuId = Input.MenuId;
            var name = (Input.Name ?? string.Empty).Trim();
            return RunJsonAsync(_staffLocations, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.RenameMenuAsync(ws.Restaurant.Id, locationId, menuId, name, ct);
            }, "Menu saved.", ct);
        }
    }
}
