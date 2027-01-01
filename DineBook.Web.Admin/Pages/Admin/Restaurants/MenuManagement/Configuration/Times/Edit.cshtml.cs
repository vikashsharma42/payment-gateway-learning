using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Times
{
    // Edit time window popup: the day and start and end time of one window. The form posts with AJAX and gets OK back.
    public class EditModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public EditModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long WindowId { get; private set; }

        public string DishName { get; private set; } = string.Empty;

        public SelectList DayOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            public DayOfWeek Day { get; set; }

            [Display(Name = "From")]
            [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
            public TimeOnly StartTime { get; set; }

            [Display(Name = "To")]
            [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
            public TimeOnly EndTime { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long windowId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            WindowId = windowId;

            var tables = await _admin.GetMenuTablesAsync(id, locationId, ct);
            var window = tables.Availability.FirstOrDefault(w => w.Id == windowId);
            if (window is null)
                return NotFound();

            DishName = window.MenuItem.Name;
            DayOptions = new SelectList(Enum.GetValues<DayOfWeek>()
                .Select(d => new SelectListItem(d.ToString(), d.ToString()))
                .ToList(), "Value", "Text");
            Input = new InputModal
            {
                Day = window.Day,
                StartTime = window.StartTime,
                EndTime = window.EndTime
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, long windowId, CancellationToken ct)
        {
            await _admin.UpdateAvailabilityWindowAsync(id, locationId, windowId, Input.Day, Input.StartTime, Input.EndTime, ct);
            return Ok();
        }
    }
}
