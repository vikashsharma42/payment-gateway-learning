using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuTimes
{
    // Add time window popup: a day and a start and end time when one dish can be ordered.
    public class AddModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public AddModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        // Restaurant and location come from the route, never from the form, so a client cannot change them
        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public string LocationName { get; private set; }

        public IEnumerable<SelectListItem> DishOptions { get; private set; } = new List<SelectListItem>();

        public IEnumerable<SelectListItem> DayOptions { get; private set; } = new List<SelectListItem>();

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Range(1, long.MaxValue, ErrorMessage = "Choose a dish.")]
            [Display(Name = "Dish")]
            public long MenuItemId { get; set; }

            [Display(Name = "Day")]
            public DayOfWeek Day { get; set; }

            [Display(Name = "From")]
            public TimeOnly StartTime { get; set; }

            [Display(Name = "To")]
            public TimeOnly EndTime { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct);
            Location location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);

            if (location is null)
                return NotFound();

            RestaurantId = id;
            LocationId = locationId;
            LocationName = location.Name;

            IReadOnlyList<MenuItem> items = await _admin.GetMenuAsync(id, locationId, ct);

            DishOptions = items
                .Select(item => new SelectListItem { Value = item.Id.ToString(CultureInfo.InvariantCulture), Text = item.Name })
                .ToList();

            DayOptions = Enum.GetValues<DayOfWeek>()
                .Select(day => new SelectListItem { Value = ((int)day).ToString(CultureInfo.InvariantCulture), Text = day.ToString() })
                .ToList();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long id, long locationId, CancellationToken ct)
        {
            // Invalid input is answered by the AJAX validation filter; the service checks that the location belongs to the restaurant
            await _admin.AddAvailabilityWindowAsync(id, locationId, Input.MenuItemId, Input.Day, Input.StartTime, Input.EndTime, ct);
            return Ok();
        }
    }
}
