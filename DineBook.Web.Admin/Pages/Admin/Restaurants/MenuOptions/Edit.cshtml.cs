using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuOptions
{
    // Edit option popup: name and price of one option. The form posts with AJAX and gets OK back.
    public class EditModel(IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long OptionId { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public decimal PriceAmount { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long optionId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            OptionId = optionId;

            MenuTables tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            MenuModifierOption option = tables.ModifierOptions.FirstOrDefault(o => o.Id == optionId);
            if (option is null)
                return NotFound();

            Name = option.Name;
            PriceAmount = option.Price.Amount;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long optionId, string name, decimal price, CancellationToken ct)
        {
            await _admin.UpdateModifierOptionAsync(id, locationId, optionId, (name ?? string.Empty).Trim(), price, ct);
            return Ok();
        }
    }
}
