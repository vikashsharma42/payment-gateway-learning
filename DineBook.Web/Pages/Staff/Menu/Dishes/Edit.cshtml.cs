using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Dishes
{
    // Edit dish popup: name, description, price and photo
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
            public long MenuItemId { get; set; }

            [Required(ErrorMessage = "Enter a dish name.")]
            [StringLength(100, ErrorMessage = "The name can be at most 100 characters.")]
            public string Name { get; set; }

            [StringLength(300, ErrorMessage = "The description can be at most 300 characters.")]
            public string Description { get; set; }

            [Required(ErrorMessage = "Enter a price.")]
            public decimal Price { get; set; }

            [StringLength(500, ErrorMessage = "The photo address can be at most 500 characters.")]
            public string ImageUrl { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            var item = (await _applicationDbContext.MenuItems.AsNoTracking().Where(m => m.Location.RestaurantId == Workspace.Restaurant.Id && m.LocationId == Workspace.Current.Id).OrderBy(m => m.MenuCategoryId == null).ThenBy(m => m.MenuCategory.Name).ThenBy(m => m.Name).ToListAsync(ct)).FirstOrDefault(i => i.Id == id);
            if (item is null)
                return NotFound();

            Input = new InputModel
            {
                MenuItemId = item.Id,
                Name = item.Name,
                Description = item.Description,
                Price = item.Price.Amount,
                ImageUrl = item.ImageUrl
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidFormResult();

        var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            var name = (Input.Name ?? string.Empty).Trim();
            var description = (Input.Description ?? string.Empty).Trim();
            var imageUrl = (Input.ImageUrl ?? string.Empty).Trim();
            await MenuChecks.EnsureOnMenuAsync(_admin, workspace.Restaurant.Id, workspace.Current.Id, Input.MenuItemId, ct);
            await _admin.UpdateMenuItemAsync(workspace.Restaurant.Id, Input.MenuItemId, name, description, Input.Price, imageUrl, ct);
            return Ok();
        }
    }
}
