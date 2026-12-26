using System.Globalization;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Options
{
    // Add option popup: an option inside one choice of the signed-in location
    public class AddModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly IRestaurantAdminService _admin;

        public AddModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            _staffLocations = staffLocations;
            _admin = admin;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        // The choices of the location, for the Choice dropdown
        public IEnumerable<SelectListItem> GroupOptions { get; private set; } = new List<SelectListItem>();

        public class InputModel
        {
            [Required(ErrorMessage = "Choose a choice.")]
            public long GroupId { get; set; }

            [Required(ErrorMessage = "Enter an option name.")]
            [StringLength(60, ErrorMessage = "The option can be at most 60 characters.")]
            public string Name { get; set; }

            public decimal Price { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is null)
                return NotFound();

            GroupOptions = (await _admin.GetMenuTablesAsync(Workspace.Restaurant.Id, Workspace.Current.Id, ct)).ModifierGroups
                .Select(g => new SelectListItem(g.Name, g.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList();
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var groupId = Input.GroupId;
            var name = (Input.Name ?? string.Empty).Trim();
            var price = Input.Price;
            return RunJsonAsync(_staffLocations, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.AddModifierOptionAsync(ws.Restaurant.Id, locationId, groupId, name, price, ct);
            }, "Option added.", ct);
        }
    }
}
