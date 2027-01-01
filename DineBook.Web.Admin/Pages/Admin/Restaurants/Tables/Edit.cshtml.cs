using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.Tables
{
    // Edit table popup: label, seats and private dining of one table. The form posts with AJAX and gets JSON back.
    public class EditModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public EditModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long TableId { get; private set; }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            [Required(ErrorMessage = "Table label is required.")]
            [StringLength(20)]
            public string Label { get; set; } = string.Empty;

            [Range(1, 40, ErrorMessage = "Seats must be 1 to 40.")]
            public int Capacity { get; set; } = 2;

            public bool IsPrivateDining { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long tableId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            TableId = tableId;

            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            var table = restaurant?.Locations.FirstOrDefault(l => l.Id == locationId)?.Tables.FirstOrDefault(t => t.Id == tableId);
            if (table is null)
                return NotFound();

            Input = new InputModal
            {
                Label = table.Label,
                Capacity = table.Capacity,
                IsPrivateDining = table.IsPrivateDining
            };
            return Page();
        }

        // Saves label, seats and private dining of one table. A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, long tableId, CancellationToken ct)
        {
            var table = await FindTableAsync(id, locationId, tableId, ct);
            var newLabel = (Input.Label ?? string.Empty).Trim();

            if (Input.Capacity < 1 || Input.Capacity > 40)
                throw new DomainException("Seats must be 1 to 40.");

            if (table.Label != newLabel)
                await _admin.RenameTableAsync(id, tableId, newLabel, ct);

            if (table.Capacity != Input.Capacity)
                await _admin.ChangeTableCapacityAsync(id, tableId, Input.Capacity, ct);

            if (table.IsPrivateDining != Input.IsPrivateDining)
                await _admin.SetTablePrivateDiningAsync(id, tableId, Input.IsPrivateDining, ct);

            return Ok();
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
