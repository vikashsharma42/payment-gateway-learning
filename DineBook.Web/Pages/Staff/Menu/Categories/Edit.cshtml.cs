using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Categories
{
    // Rename category popup
    public class EditModel : ManagerPageModel
    {
        private readonly IRestaurantAdminService _admin;
        private readonly ApplicationDbContext _applicationDbContext;

        public EditModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            public long CategoryId { get; set; }

            [Required(ErrorMessage = "Enter a category name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            public string Name { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            var category = (await _applicationDbContext.MenuCategories.AsNoTracking().Where(c => c.Location.RestaurantId == Workspace.Restaurant.Id && c.LocationId == Workspace.Current.Id).OrderBy(c => c.Name).ToListAsync(ct)).FirstOrDefault(c => c.Id == id);
            if (category is null)
                return NotFound();

            Input = new InputModel { CategoryId = category.Id, Name = category.Name };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidFormResult();

        var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            var categoryId = Input.CategoryId;
            var name = (Input.Name ?? string.Empty).Trim();
            await MenuChecks.EnsureCategoryAsync(_admin, workspace.Restaurant.Id, workspace.Current.Id, categoryId, ct);
            await _admin.RenameMenuCategoryAsync(workspace.Restaurant.Id, categoryId, name, ct);
            return Ok();
        }
    }
}
