using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Pages.Staff.Menu;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Catalog.Categories
{
    // Edit category popup for one category of one location of one restaurant.
    public class EditModel : AppPageModel
    {
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IRestaurantAdminService _admin;

        public EditModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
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

            public long CategoryId { get; set; }

            [Required(ErrorMessage = "Enter a category name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            public string Name { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            var category = await _applicationDbContext.MenuCategories.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.LocationId == locationId && c.Location.RestaurantId == id, ct);
            if (category is null)
            {
                return NotFound();
            }

            Input.RestaurantId = id;
            Input.LocationId = locationId;
            Input.CategoryId = categoryId;
            Input.Name = category.Name;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            await MenuChecks.EnsureCategoryAsync(_admin, Input.RestaurantId, Input.LocationId, Input.CategoryId, ct);
            await _admin.RenameMenuCategoryAsync(Input.RestaurantId, Input.CategoryId, Input.Name.Trim(), ct);
            return Ok();
        }
    }
}
