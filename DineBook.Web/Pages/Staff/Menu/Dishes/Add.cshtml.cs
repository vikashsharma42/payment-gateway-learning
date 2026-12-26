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

namespace DineBook.Web.Pages.Staff.Menu.Dishes
{
    // Add dish popup. The dish is filed under an active category of the signed-in location.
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

        // Active categories of the location, for the Category dropdown
        public IEnumerable<SelectListItem> CategoryOptions { get; private set; } = new List<SelectListItem>();

        public class InputModel
        {
            [Required(ErrorMessage = "Choose a category.")]
            public long CategoryId { get; set; }

            [Required(ErrorMessage = "Enter a dish name.")]
            [StringLength(100, ErrorMessage = "The name can be at most 100 characters.")]
            public string Name { get; set; }

            [StringLength(300, ErrorMessage = "The description can be at most 300 characters.")]
            public string Description { get; set; }

            [Required(ErrorMessage = "Enter a price.")]
            public decimal Price { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            CategoryOptions = (await _applicationDbContext.MenuCategories.AsNoTracking().Where(c => c.Location.RestaurantId == Workspace.Restaurant.Id && c.LocationId == Workspace.Current.Id).OrderBy(c => c.Name).ToListAsync(ct))
                .Where(c => c.Status == DineBook.Domain.Enums.Status.Active)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList();
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var categoryId = Input.CategoryId;
            var name = (Input.Name ?? string.Empty).Trim();
            var description = (Input.Description ?? string.Empty).Trim();
            var price = Input.Price;
            return RunJsonAsync(_applicationDbContext, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.AddMenuItemToCategoryAsync(ws.Restaurant.Id, locationId, categoryId, name, description, price, ct);
            }, "Dish added to this location's menu.", ct);
        }
    }
}
