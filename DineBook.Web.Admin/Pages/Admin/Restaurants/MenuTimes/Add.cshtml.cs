using DineBook.Application.Services.Interface;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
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

        [BindProperty]
        public InputModal Input { get; set; }
        public class InputModal
        {
            public long RestaurantId { get; set; }

            public long LocationId { get; set; }

            public SelectList DishOptions { get; set; }

            public SelectList DayOptions { get; set; }
        }


        public string LocationName { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            var location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);

            if (location is null)
                return NotFound();
            LocationName = location.Name;

            var items = await _admin.GetMenuAsync(id, locationId, ct);


            Input = new InputModal
            {
                RestaurantId = id,
                LocationId = locationId,
                DishOptions = new SelectList(items, "Id", "Name"),
                DayOptions = new SelectList(
                     Enum.GetValues<DayOfWeek>()
                     .Select(d => new
                     {
                         Value = (int)d,
                         Text = d.ToString()
                     }), "Value", "Text")
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(long menuItemId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct)
        {
            await _admin.AddAvailabilityWindowAsync(Input.RestaurantId, Input.LocationId, menuItemId, day, startTime, endTime, ct);
            return Ok();
        }
    }
}
