using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using System.Globalization;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Choices
{
    // Add choice popup: a choice group for one dish of the signed-in location
    public class AddModel : ManagerPageModel
    {
        private readonly IRestaurantAdminService _admin;
        private readonly ApplicationDbContext _applicationDbContext;

        public AddModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        // The dishes of the location, for the Dish dropdown
        public IEnumerable<SelectListItem> DishOptions { get; private set; } = new List<SelectListItem>();

        public class InputModel
        {
            [Required(ErrorMessage = "Choose a dish.")]
            public long MenuItemId { get; set; }

            [Required(ErrorMessage = "Enter a choice name.")]
            [StringLength(60, ErrorMessage = "The choice can be at most 60 characters.")]
            public string Name { get; set; }

            [Range(0, 40, ErrorMessage = "Min to pick must be 0 to 40.")]
            public int MinSelect { get; set; }

            [Range(1, 40, ErrorMessage = "Max to pick must be 1 to 40.")]
            public int MaxSelect { get; set; } = 1;
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            DishOptions = (await _applicationDbContext.MenuItems.AsNoTracking().Where(m => m.Location.RestaurantId == Workspace.Restaurant.Id && m.LocationId == Workspace.Current.Id).OrderBy(m => m.MenuCategoryId == null).ThenBy(m => m.MenuCategory.Name).ThenBy(m => m.Name).ToListAsync(ct))
                .Select(d => new SelectListItem(d.Name, d.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList();
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var menuItemId = Input.MenuItemId;
            var name = (Input.Name ?? string.Empty).Trim();
            var min = Input.MinSelect;
            var max = Input.MaxSelect;
            return RunJsonAsync(_applicationDbContext, async ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                await MenuChecks.EnsureOnMenuAsync(_admin, ws.Restaurant.Id, locationId, menuItemId, ct);
                await _admin.AddModifierGroupAsync(ws.Restaurant.Id, locationId, menuItemId, name, min, max, ct);
            }, "Choice added.", ct);
        }
    }
}
