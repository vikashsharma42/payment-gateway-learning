using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuSizes
{
    // Edit size popup: name, price and availability of one size. The form posts with AJAX and gets OK back.
    public class EditModel(IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long VariantId { get; private set; }

        public string DishName { get; private set; } = string.Empty;

        public string Name { get; private set; } = string.Empty;

        public decimal PriceAmount { get; private set; }

        public bool IsAvailable { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long variantId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            VariantId = variantId;

            MenuTables tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            MenuItemVariant variant = tables.Variants.FirstOrDefault(v => v.Id == variantId);
            if (variant is null)
                return NotFound();

            DishName = variant.MenuItem.Name;
            Name = variant.Name;
            PriceAmount = variant.Price.Amount;
            IsAvailable = variant.IsAvailable;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long variantId, string name, decimal price, bool isAvailable, CancellationToken ct)
        {
            await _admin.UpdateVariantAsync(id, locationId, variantId, (name ?? string.Empty).Trim(), price, isAvailable, ct);
            return Ok();
        }
    }
}
