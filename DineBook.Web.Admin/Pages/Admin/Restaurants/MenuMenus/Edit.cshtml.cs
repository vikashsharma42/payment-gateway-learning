using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuMenus
{
    // Edit menu popup: the name of one menu on one location.
    public class EditModel(IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long MenuId { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long menuId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            MenuId = menuId;

            MenuTables tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            Menu menu = tables.Menus.FirstOrDefault(m => m.Id == menuId);
            if (menu is null)
                return NotFound();

            Name = menu.Name;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long menuId, string name, CancellationToken ct)
        {
            await _admin.RenameMenuAsync(id, locationId, menuId, (name ?? string.Empty).Trim(), ct);
            return Ok();
        }
    }
}
