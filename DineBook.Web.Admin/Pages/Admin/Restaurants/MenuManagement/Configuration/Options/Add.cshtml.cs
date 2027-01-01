using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Options
{
    // Add option popup: an option (for example Extra cheese) and its price, in one choice group.
    public class AddModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public AddModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        public SelectList GroupOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Display(Name = "Choice group")]
            public long GroupId { get; set; }

            [Required(ErrorMessage = "Enter an option name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            public string Name { get; set; } = string.Empty;

            public decimal Price { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;

            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            var location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return NotFound();

            LocationName = location.Name;

            var tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            GroupOptions = new SelectList(tables.ModifierGroups
                .Select(g => new SelectListItem(g.MenuItem.Name + " · " + g.Name, g.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList(), "Value", "Text");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, CancellationToken ct)
        {
            await _admin.AddModifierOptionAsync(id, locationId, Input.GroupId, (Input.Name ?? string.Empty).Trim(), Input.Price, ct);
            return Ok();
        }
    }
}
