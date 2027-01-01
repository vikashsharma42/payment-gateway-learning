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

namespace DineBook.Web.Admin.Pages.Staff.Menu.Dishes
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
        public InputModal Input { get; set; } = new();

        // Active categories of the location, for the Category dropdown
        public SelectList CategoryOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        public class InputModal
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

            CategoryOptions = new SelectList((await _applicationDbContext.MenuCategories.AsNoTracking().Where(c => c.Location.RestaurantId == Workspace.Restaurant.Id && c.LocationId == Workspace.Current.Id).OrderBy(c => c.Name).ToListAsync(ct))
                .Where(c => c.Status == DineBook.Domain.Enums.Status.Active)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList(), "Value", "Text");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            StaffWorkspace workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            string name = (Input.Name ?? string.Empty).Trim();
            string description = (Input.Description ?? string.Empty).Trim();
            await _admin.AddMenuItemToCategoryAsync(workspace.Restaurant.Id, workspace.Current.Id, Input.CategoryId, name, description, Input.Price, ct);
            return Ok();
        }
    }
}
