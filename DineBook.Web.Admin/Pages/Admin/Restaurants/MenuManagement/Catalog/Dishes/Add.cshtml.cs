using DineBook.Application.Services.Interface;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Catalog.Dishes
{
    // Add dish popup. The dish is filed under an active category of the location.
    public class AddModel : AppPageModel
    {
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IRestaurantAdminService _admin;

        public AddModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public SelectList CategoryOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        public class InputModel
        {
            public long RestaurantId { get; set; }

            public long LocationId { get; set; }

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

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            var exists = await _applicationDbContext.Locations.AnyAsync(l => l.Id == locationId && l.RestaurantId == id, ct);
            if (!exists)
            {
                return NotFound();
            }

            Input.RestaurantId = id;
            Input.LocationId = locationId;
            CategoryOptions = new SelectList(await _applicationDbContext.MenuCategories.AsNoTracking()
                .Where(c => c.LocationId == locationId && c.Status == DineBook.Domain.Enums.Status.Active)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(CultureInfo.InvariantCulture)))
                .ToListAsync(ct), "Value", "Text");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            var name = (Input.Name ?? string.Empty).Trim();
            var description = (Input.Description ?? string.Empty).Trim();
            await _admin.AddMenuItemToCategoryAsync(Input.RestaurantId, Input.LocationId, Input.CategoryId, name, description, Input.Price, ct);
            return Ok();
        }
    }
}
