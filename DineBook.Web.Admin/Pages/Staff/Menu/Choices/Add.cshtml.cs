using DineBook.Application.Services.Interface;
using DineBook.Infrastructure.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff.Menu.Choices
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
        public SelectList DishOption { get; private set; }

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

        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            await LoadWorkspaceAsync(_applicationDbContext, cancellationToken);
            if (Workspace is null)
                return NotFound();

            var industryType = await _applicationDbContext.MenuItems.AsNoTracking()
                .Where(m => m.Location.RestaurantId == Workspace.Restaurant.Id && m.LocationId == Workspace.Current.Id)
                .OrderBy(m => m.MenuCategoryId == null).ThenBy(m => m.MenuCategory.Name).ThenBy(m => m.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(CultureInfo.InvariantCulture),
                    Text = $"{x.Name}"
                })
             .ToListAsync(cancellationToken);
            DishOption = new SelectList(industryType, "Value", "Text");

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            var name = (Input.Name ?? string.Empty).Trim();
            await MenuChecks.EnsureOnMenuAsync(_admin, workspace.Restaurant.Id, workspace.Current.Id, Input.MenuItemId, ct);
            await _admin.AddModifierGroupAsync(workspace.Restaurant.Id, workspace.Current.Id, Input.MenuItemId, name, Input.MinSelect, Input.MaxSelect, ct);
            return Ok();
        }
    }
}
