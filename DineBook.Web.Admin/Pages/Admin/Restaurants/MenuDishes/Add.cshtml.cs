using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuDishes
{
    // Add dish popup: name, category, price and description of a dish on one location's menu.
    public class AddModel(IReservationService reservations, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IReservationService _reservations = reservations;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        // Category names of the location's menu; the dish stores the name
        public IReadOnlyList<SelectListItem> CategoryOptions { get; private set; } = [];

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;

            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct);
            Location location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return NotFound();

            LocationName = location.Name;

            IReadOnlyList<MenuCategory> categories = await _admin.GetMenuCategoriesAsync(id, locationId, ct);
            CategoryOptions = categories.Select(c => new SelectListItem(c.Name, c.Name)).ToList();
            return Page();
        }

        // Adds the dish to the location's menu. A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, string name, string description, string category, decimal price, CancellationToken ct)
        {
            await _admin.AddMenuItemAsync(id, locationId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                (category ?? string.Empty).Trim(), price, ct);
            return Ok();
        }
    }
}
