using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuTimes
{
    // Add time window popup: a day and a start and end time when one dish can be ordered.
    public class AddModel(IReservationService reservations, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IReservationService _reservations = reservations;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; } = string.Empty;

        public IReadOnlyList<SelectListItem> DishOptions { get; private set; } = [];

        public IReadOnlyList<SelectListItem> DayOptions { get; private set; } = [];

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
            DayOptions = Enum.GetValues<DayOfWeek>()
                .Select(d => new SelectListItem(d.ToString(), ((int)d).ToString(CultureInfo.InvariantCulture)))
                .ToList();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long menuItemId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            await _admin.AddAvailabilityWindowAsync(id, locationId, menuItemId, day, startTime, endTime, ct);
            return Ok();
        }
    }
}
