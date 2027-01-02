using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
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

        public DineBook.Domain.Entities.Location Location { get; private set; }

        // Every location of the restaurant for the location select. The location shown is selected.
        public SelectList LocationOptions => new SelectList(Restaurant.Locations
                .OrderBy(l => l.Id)
                .Select(l => new SelectListItem(l.Name + (l.IsDefault ? " (default)" : ""), l.Id.ToString(CultureInfo.InvariantCulture), Location?.Id == l.Id)), "Value", "Text");

        [BindProperty]
        public InputModal Input { get; set; } = new();

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            public long LocationId { get; set; }

            [Required(ErrorMessage = "Table label is required.")]
            [StringLength(20)]
            public string Label { get; set; }

            [Range(1, 40, ErrorMessage = "Seats must be 1 to 40.")]
            public int Capacity { get; set; } = 2;

            public bool IsPrivateDining { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long? locationId, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            Location = Restaurant.Locations.FirstOrDefault(l => l.Id == locationId)
                ?? Restaurant.DefaultLocation
                ?? Restaurant.Locations.FirstOrDefault();

            Input.LocationId = Location?.Id ?? 0;
            return Page();
        }

        public async Task<IActionResult> OnPostAddAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            Location = Restaurant.Locations.FirstOrDefault(l => l.Id == Input.LocationId);
            if (Location is null)
                ModelState.AddModelError(string.Empty, "Choose a location first.");

            if (!ModelState.IsValid)
                return Page();

            try
            {
                if (Input.IsPrivateDining)
                    await _admin.AddPrivateDiningRoomAsync(id, Input.LocationId, Input.Label, Input.Capacity, ct);
                else
                    await _admin.AddTableAsync(id, Input.LocationId, Input.Label, Input.Capacity, ct);

                ToastSuccess(Input.IsPrivateDining ? "Private dining room added." : "Table added.");
                return RedirectToTables(id, Input.LocationId);
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return Page();
            }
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

        // Saves label, seats and private dining of one table. Returns JSON for a toastr message; the table reloads on success.
        public async Task<IActionResult> OnPostEditTableAsync(long id, long locationId, long tableId, string label, int capacity, bool isPrivateDining, CancellationToken ct)
        {
            try
            {
                var table = await FindTableAsync(id, locationId, tableId, ct);
                var newLabel = (label ?? string.Empty).Trim();

                if (capacity < 1 || capacity > 40)
                    throw new DomainException("Seats must be 1 to 40.");

                if (table.Label != newLabel)
                    await _admin.RenameTableAsync(id, tableId, newLabel, ct);

                if (table.Capacity != capacity)
                    await _admin.ChangeTableCapacityAsync(id, tableId, capacity, ct);

                if (table.IsPrivateDining != isPrivateDining)
                    await _admin.SetTablePrivateDiningAsync(id, tableId, isPrivateDining, ct);

                return new JsonResult(new { ok = true, type = "success", message = "Table saved." });
            }
            catch (DomainException ex)
            {
                return new JsonResult(new { ok = false, type = "error", message = ex.Message }) { StatusCode = 400 };
            }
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

        private RedirectToPageResult RedirectToTables(long id, long locationId) =>
            RedirectToPage("/Admin/Restaurants/Tables", new { id, locationId });
    }
}
