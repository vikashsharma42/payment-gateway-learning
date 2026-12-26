using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Choices
{
    // Edit choice popup: name and how many can be picked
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
            public long GroupId { get; set; }

            [Required(ErrorMessage = "Enter a choice name.")]
            [StringLength(60, ErrorMessage = "The choice can be at most 60 characters.")]
            public string Name { get; set; }

            [Range(0, 40, ErrorMessage = "Min to pick must be 0 to 40.")]
            public int MinSelect { get; set; }

            [Range(1, 40, ErrorMessage = "Max to pick must be 1 to 40.")]
            public int MaxSelect { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is null)
                return NotFound();

            var group = (await _admin.GetMenuTablesAsync(Workspace.Restaurant.Id, Workspace.Current.Id, ct)).ModifierGroups.FirstOrDefault(g => g.Id == id);
            if (group is null)
                return NotFound();

            Input = new InputModel { GroupId = group.Id, Name = group.Name, MinSelect = group.MinSelect, MaxSelect = group.MaxSelect };
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var groupId = Input.GroupId;
            var name = (Input.Name ?? string.Empty).Trim();
            var min = Input.MinSelect;
            var max = Input.MaxSelect;
            return RunJsonAsync(_staffLocations, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.UpdateModifierGroupAsync(ws.Restaurant.Id, locationId, groupId, name, min, max, ct);
            }, "Choice saved.", ct);
        }
    }
}
