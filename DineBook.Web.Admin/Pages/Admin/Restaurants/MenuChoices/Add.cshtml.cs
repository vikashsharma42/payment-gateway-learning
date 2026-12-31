using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuChoices
{
    // Add choice popup: a choice group (for example Toppings) with its fewest and most picks, on one dish.
    public class AddModel(IReservationService reservations, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IReservationService _reservations = reservations;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        public IReadOnlyList<SelectListItem> DishOptions { get; private set; } = [];

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;

            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct);
            Location location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return NotFound();

            LocationName = location.Name;

            IReadOnlyList<MenuItem> items = await _admin.GetMenuAsync(id, locationId, ct);
            DishOptions = items.Select(i => new SelectListItem(i.Name, i.Id.ToString(CultureInfo.InvariantCulture))).ToList();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long menuItemId, string name, int minSelect, int maxSelect, CancellationToken ct)
        {
            await _admin.AddModifierGroupAsync(id, locationId, menuItemId, (name ?? string.Empty).Trim(), minSelect, maxSelect, ct);
            return Ok();
        }
    }
}
