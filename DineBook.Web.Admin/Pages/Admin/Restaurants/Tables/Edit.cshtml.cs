using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.Tables
{
    // Edit table popup: label, seats and private dining of one table. The form posts with AJAX and gets JSON back.
    public class EditModel(IReservationService reservations, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IReservationService _reservations = reservations;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long TableId { get; private set; }

        public string Label { get; private set; } = string.Empty;

        public int Capacity { get; private set; }

        public bool IsPrivateDining { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long tableId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            TableId = tableId;

            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct);
            Table table = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId)?.Tables.FirstOrDefault(t => t.Id == tableId);
            if (table is null)
                return NotFound();

            Label = table.Label;
            Capacity = table.Capacity;
            IsPrivateDining = table.IsPrivateDining;
            return Page();
        }

        // Saves label, seats and private dining of one table. A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, long tableId, string label, int capacity, bool isPrivateDining, CancellationToken ct)
        {
            Table table = await FindTableAsync(id, locationId, tableId, ct);
            string newLabel = (label ?? string.Empty).Trim();

            if (capacity < 1 || capacity > 40)
                throw new DomainException("Seats must be 1 to 40.");

            if (table.Label != newLabel)
                await _admin.RenameTableAsync(id, tableId, newLabel, ct);

            if (table.Capacity != capacity)
                await _admin.ChangeTableCapacityAsync(id, tableId, capacity, ct);

            if (table.IsPrivateDining != isPrivateDining)
                await _admin.SetTablePrivateDiningAsync(id, tableId, isPrivateDining, ct);

            return Ok();
        }

        // Confirms the table is on this location of this restaurant, and returns it
        private async Task<Table> FindTableAsync(long id, long locationId, long tableId, CancellationToken ct)
        {
            Restaurant restaurant = await _reservations.GetRestaurantAsync(id, ct)
                ?? throw new DomainException("Restaurant not found.");

            return restaurant.Locations.FirstOrDefault(l => l.Id == locationId)?.Tables.FirstOrDefault(t => t.Id == tableId)
                ?? throw new DomainException("Table not found at this location.");
        }
    }
}
