using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuDishes
{
    // Edit dish popup: name, price, photo URL and description of one dish. The form posts with AJAX and gets OK back.
    public class EditModel(IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long MenuItemId { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public decimal PriceAmount { get; private set; }

        public string ImageUrl { get; private set; } = string.Empty;

        public string Description { get; private set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long menuItemId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            MenuItemId = menuItemId;

            IReadOnlyList<MenuItem> items = await _admin.GetMenuAsync(id, locationId, ct);
            MenuItem item = items.FirstOrDefault(i => i.Id == menuItemId);
            if (item is null)
                return NotFound();

            Name = item.Name;
            PriceAmount = item.Price.Amount;
            ImageUrl = item.ImageUrl ?? string.Empty;
            Description = item.Description ?? string.Empty;
            return Page();
        }

        // Saves the dish after checking it is on this location's menu, because the service looks dishes up by id.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct)
        {
            IReadOnlyList<MenuItem> items = await _admin.GetMenuAsync(id, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("This dish is not on this location's menu.");

            await _admin.UpdateMenuItemAsync(id, menuItemId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(),
                price, (imageUrl ?? string.Empty).Trim(), ct);
            return Ok();
        }
    }
}
