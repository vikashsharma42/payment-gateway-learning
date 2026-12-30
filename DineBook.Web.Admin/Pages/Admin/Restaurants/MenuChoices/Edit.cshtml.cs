using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuChoices
{
    // Edit choice popup: name and the fewest and most picks of one choice group. The form posts with AJAX and gets OK back.
    public class EditModel(IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long GroupId { get; private set; }

        public string DishName { get; private set; } = string.Empty;

        public string Name { get; private set; } = string.Empty;

        public int MinSelect { get; private set; }

        public int MaxSelect { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long groupId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            GroupId = groupId;

            MenuTables tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            MenuModifierGroup group = tables.ModifierGroups.FirstOrDefault(g => g.Id == groupId);
            if (group is null)
                return NotFound();

            DishName = group.MenuItem.Name;
            Name = group.Name;
            MinSelect = group.MinSelect;
            MaxSelect = group.MaxSelect;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long groupId, string name, int minSelect, int maxSelect, CancellationToken ct)
        {
            await _admin.UpdateModifierGroupAsync(id, locationId, groupId, (name ?? string.Empty).Trim(), minSelect, maxSelect, ct);
            return Ok();
        }
    }
}
