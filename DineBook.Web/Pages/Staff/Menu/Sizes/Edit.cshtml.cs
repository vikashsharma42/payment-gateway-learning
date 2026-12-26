using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Sizes
{
    // Edit size popup: name, price and whether it can be ordered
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
            public long VariantId { get; set; }

            [Required(ErrorMessage = "Enter a size name.")]
            [StringLength(60, ErrorMessage = "The size can be at most 60 characters.")]
            public string Name { get; set; }

            [Required(ErrorMessage = "Enter a price.")]
            public decimal Price { get; set; }

            public bool IsAvailable { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            var variant = (await _applicationDbContext.MenuItemVariants.AsNoTracking().Include(v => v.MenuItem).Where(v => v.MenuItem.Location.RestaurantId == Workspace.Restaurant.Id && v.MenuItem.LocationId == Workspace.Current.Id).OrderBy(v => v.MenuItem.Name).ThenBy(v => v.Name).ToListAsync(ct)).FirstOrDefault(v => v.Id == id);
            if (variant is null)
                return NotFound();

            Input = new InputModel { VariantId = variant.Id, Name = variant.Name, Price = variant.Price.Amount, IsAvailable = variant.IsAvailable };
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var variantId = Input.VariantId;
            var name = (Input.Name ?? string.Empty).Trim();
            var price = Input.Price;
            var isAvailable = Input.IsAvailable;
            return RunJsonAsync(_applicationDbContext, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.UpdateVariantAsync(ws.Restaurant.Id, locationId, variantId, name, price, isAvailable, ct);
            }, "Size saved.", ct);
        }
    }
}
