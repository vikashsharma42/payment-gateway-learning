using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.Tables
{
    // Tables of one location of a restaurant, and adding, editing and switching them in or out of service
    public class TablesModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public TablesModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        public Restaurant Restaurant { get; private set; }

        // The tab strip reads the restaurant id and the active tab from here.
        public RestaurantTabsModel Tabs => new(Restaurant, "tables");

        public Domain.Entities.Location Location { get; private set; }

        // Every location of the restaurant for the location select. The location shown is selected.
        public SelectList LocationOptions => new SelectList(Restaurant.Locations
                .OrderBy(l => l.Id)
                .Select(l => new SelectListItem(l.Name + (l.IsDefault ? " (default)" : ""), l.Id.ToString(CultureInfo.InvariantCulture), Location?.Id == l.Id)), "Value", "Text");

        public async Task<IActionResult> OnGetAsync(long id, long? locationId, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            Location = Restaurant.Locations.FirstOrDefault(l => l.Id == locationId)
                ?? Restaurant.DefaultLocation
                ?? Restaurant.Locations.FirstOrDefault();

            return Page();
        }

        // Rows of one location's tables for the table (AJAX). A location has few tables, so it loads in one go.
        public async Task<IActionResult> OnPostTablesDataAsync(long id, long locationId, CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            var location = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location is null)
                return NotFound();

            var rows = location.Tables.OrderBy(t => t.Label).Select(table => new
            {
                id = table.Id,
                label = table.Label,
                capacity = table.Capacity,
                isPrivateDining = table.IsPrivateDining,
                available = table.Status != TableStatus.OutOfService,
                status = table.Status switch
                {
                    TableStatus.Available => "Available",
                    TableStatus.Occupied => "Occupied",
                    _ => "Out of service"
                }
            }).ToArray();

            return new JsonResult(new { data = rows });
        }

        // Puts a table in or out of service. Returns JSON for a toastr message.
        public async Task<IActionResult> OnPostToggleAvailabilityAsync(long id, long locationId, long tableId, bool available, CancellationToken ct)
        {
            try
            {
                await FindTableAsync(id, locationId, tableId, ct);
                await _admin.SetTableAvailabilityAsync(id, tableId, available, ct);

                return new JsonResult(new { ok = true, type = "success", message = available ? "Table is back in service." : "Table taken out of service." });
            }
            catch (DomainException ex)
            {
                return new JsonResult(new { ok = false, type = "error", message = ex.Message }) { StatusCode = 400 };
            }
        }

        // Confirms the table is on this location of this restaurant, and returns it
        private async Task<Table> FindTableAsync(long id, long locationId, long tableId, CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantAsync(id, ct)
                ?? throw new DomainException("Restaurant not found.");

            return restaurant.Locations.FirstOrDefault(l => l.Id == locationId)?.Tables.FirstOrDefault(t => t.Id == tableId)
                ?? throw new DomainException("Table not found at this location.");
        }
    }
}
