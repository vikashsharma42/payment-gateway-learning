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

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Catalog.Dishes
{
    // Edit dish popup for one dish of one location of one restaurant.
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

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long menuItemId, CancellationToken ct)
        {
            var item = await _applicationDbContext.MenuItems.AsNoTracking()
                 .FirstOrDefaultAsync(i => i.Id == menuItemId && i.LocationId == locationId && i.Location.RestaurantId == id, ct);
            if (item is null)
            {
                return NotFound();
            }

            Input.RestaurantId = id;
            Input.LocationId = locationId;
            Input.MenuItemId = menuItemId;
            Input.Name = item.Name;
            Input.Description = item.Description;
            Input.Price = item.Price.Amount;
            Input.ImageUrl = item.ImageUrl;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            await MenuChecks.EnsureOnMenuAsync(_admin, Input.RestaurantId, Input.LocationId, Input.MenuItemId, ct);
            var name = (Input.Name ?? string.Empty).Trim();
            var description = (Input.Description ?? string.Empty).Trim();
            var imageUrl = (Input.ImageUrl ?? string.Empty).Trim();
            await _admin.UpdateMenuItemAsync(Input.RestaurantId, Input.MenuItemId, name, description, Input.Price, imageUrl, ct);
            return Ok();
        }
    }
}
