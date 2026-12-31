using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;

namespace DineBook.Web.Admin.Pages.Restaurants
{
    // /{slug}/{locationSlug}/menu: the dishes available at this location (each location has its own menu)
    public class MenuModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IMenuService _menu;
        private readonly ApplicationDbContext _db;

        public MenuModel(IReservationService reservations, IMenuService menu, ApplicationDbContext db)
        {
            _reservations = reservations;
            _menu = menu;
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public string Slug { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string LocationSlug { get; set; } = string.Empty;

        public Restaurant Restaurant { get; private set; }

        public Location SelectedLocation { get; private set; }

        public IReadOnlyList<MenuItem> Menu { get; private set; } = Array.Empty<MenuItem>();

        // Sizes (with prices) and choices (toppings and their options) of each dish, read-only, for the dish cards
        public Dictionary<long, List<MenuItemVariant>> Sizes { get; private set; } = new();

        public Dictionary<long, List<MenuModifierGroup>> Choices { get; private set; } = new();

        // The days and times each dish can be ordered (none means all day), Monday first
        public Dictionary<long, List<MenuItemAvailability>> Times { get; private set; } = new();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return NotFoundWithToast(RestaurantNotFoundMessage);

            SelectedLocation = Restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active)
                .FirstOrDefault(l => string.Equals(l.Slug, LocationSlug, StringComparison.OrdinalIgnoreCase));
            if (SelectedLocation is null)
                return NotFoundWithToast(LocationNotFoundMessage);

            Menu = await _menu.GetAvailableItemsAsync(Restaurant.Id, SelectedLocation.Id, ct);

            // The service returns the dishes only. Sizes and choices are read here, for the dishes on this page.
            var ids = Menu.Select(m => m.Id).ToList();
            if (ids.Count > 0)
            {
                var sizes = await _db.MenuItemVariants.AsNoTracking()
                    .Where(v => ids.Contains(v.MenuItemId) && v.IsAvailable)
                    .ToListAsync(ct);
                Sizes = sizes.GroupBy(v => v.MenuItemId).ToDictionary(g => g.Key, g => g.OrderBy(v => v.Price.Amount).ToList());

                var groups = await _db.MenuModifierGroups.AsNoTracking()
                    .Include(g => g.Options)
                    .Where(g => ids.Contains(g.MenuItemId))
                    .ToListAsync(ct);
                Choices = groups.GroupBy(g => g.MenuItemId).ToDictionary(g => g.Key, g => g.OrderBy(x => x.Name).ToList());

                var windows = await _db.MenuItemAvailabilities.AsNoTracking()
                    .Where(a => ids.Contains(a.MenuItemId))
                    .ToListAsync(ct);
                // Monday first: Sunday (0) sorts last
                Times = windows.GroupBy(a => a.MenuItemId).ToDictionary(g => g.Key,
                    g => g.OrderBy(a => ((int)a.Day + 6) % 7).ThenBy(a => a.StartTime).ToList());
            }
            return Page();
        }
    }
}
