using DineBook.Application.Services.Interface;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Catalog.Categories
{
    // Add category popup for one location of one restaurant.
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

        public class InputModel
        {
            public long RestaurantId { get; set; }

            public long LocationId { get; set; }

            [Required(ErrorMessage = "Enter a category name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            public string Name { get; set; }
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
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            await _admin.AddMenuCategoryAsync(Input.RestaurantId, Input.LocationId, Input.Name.Trim(), ct);
            return Ok();
        }
    }
}
