using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.MenuTimes
{
    // Edit time window popup: the day and start and end time of one window. The form posts with AJAX and gets OK back.
    public class EditModel(IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long WindowId { get; private set; }

        public string DishName { get; private set; } = string.Empty;

        public IReadOnlyList<SelectListItem> DayOptions { get; private set; } = [];

        public string StartText { get; private set; } = string.Empty;

        public string EndText { get; private set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long windowId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            WindowId = windowId;

            MenuTables tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            MenuItemAvailability window = tables.Availability.FirstOrDefault(w => w.Id == windowId);
            if (window is null)
                return NotFound();

            DishName = window.MenuItem.Name;
            DayOptions = Enum.GetValues<DayOfWeek>()
                .Select(d => new SelectListItem(d.ToString(), ((int)d).ToString(CultureInfo.InvariantCulture), d == window.Day))
                .ToList();
            StartText = window.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture);
            EndText = window.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long windowId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            await _admin.UpdateAvailabilityWindowAsync(id, locationId, windowId, day, startTime, endTime, ct);
            return Ok();
        }
    }
}
