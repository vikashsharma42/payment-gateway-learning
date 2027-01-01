using DineBook.Application.Services.Interface;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Times
{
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
        public long RestaurantId { get; set; }

        public long LocationId { get; set; }

        public string LocationName { get; set; }

        public SelectList DishOption { get; set; }

        public SelectList DayOption { get; set; }

        [BindProperty]
        public InputModal Input { get; set; }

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
            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            var location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);

            if (location is null)
                return NotFound();

            RestaurantId = id;
            LocationId = locationId;
            LocationName = location.Name;

            var items = await _admin.GetMenuAsync(id, locationId, ct);
            var dishes = items
                 .Select(i => new SelectListItem
                 {
                     Value = i.Id.ToString(CultureInfo.InvariantCulture),
                     Text = i.Name
                 })
                 .ToList();

            var days = Enum.GetValues<DayOfWeek>()
                .Select(d => new SelectListItem
                {
                    Value = ((int)d).ToString(CultureInfo.InvariantCulture),
                    Text = d.ToString()
                })
                .ToList();

            DishOption = new SelectList(dishes, "Value", "Text");
            DayOption = new SelectList(days, "Value", "Text");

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
