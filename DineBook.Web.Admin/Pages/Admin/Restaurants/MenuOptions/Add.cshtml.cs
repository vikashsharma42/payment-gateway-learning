using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuOptions
{
    // Add option popup: an option (for example Extra cheese) and its price, in one choice group.
    public class AddModel(IReservationService reservations, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IReservationService _reservations = reservations;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        public IReadOnlyList<SelectListItem> GroupOptions { get; private set; } = [];

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;

            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct);
            Location location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return NotFound();

            LocationName = location.Name;

            MenuTables tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            GroupOptions = tables.ModifierGroups
                .Select(g => new SelectListItem(g.MenuItem.Name + " · " + g.Name, g.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long groupId, string name, decimal price, CancellationToken ct)
        {
            await _admin.AddModifierOptionAsync(id, locationId, groupId, (name ?? string.Empty).Trim(), price, ct);
            return Ok();
        }
    }
}
