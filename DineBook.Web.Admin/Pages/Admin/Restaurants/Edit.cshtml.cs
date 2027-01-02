using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using DineBook.Domain.ValueObjects;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    // Edits a restaurant and its first location. Same steps as Add, except the payment keys and the tables.
    public class EditModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public EditModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public long RestaurantId { get; private set; }

        // The address lists are filled by the page script. The server keeps a value it already has.
        public SelectList StateOptions => new SelectList(PostedOption(Input.State, "Select a state"), "Value", "Text");

        public SelectList CityOptions => new SelectList(PostedOption(Input.City, "Select a state first"), "Value", "Text");

        private static List<SelectListItem> PostedOption(string value, string placeholder)
        {
            List<SelectListItem> items = new() { new SelectListItem(placeholder, string.Empty) };
            if (!string.IsNullOrEmpty(value))
                items.Add(new SelectListItem(value, value, true));
            return items;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        // The step (1 to 4) that holds the first field with an error. The wizard reopens on it after a failed post.
        private static readonly (string Prefix, int Step)[] StepOfField =
        {
            ("Input.LocationName", 2), ("Input.LocationPhone", 2), ("Input.LocationEmail", 2), ("Input.Street", 2),
            ("Input.State", 2), ("Input.City", 2), ("Input.Country", 2), ("Input.ZipCode", 2),
            ("Input.Settings", 3),
            ("Input.Tables", 4),
        };

        public int ErrorStep
        {
            get
            {
                var step = int.MaxValue;
                foreach (var entry in ModelState)
                {
                    if (entry.Value.Errors.Count == 0) continue;
                    var owner = 1;
                    foreach (var field in StepOfField)
                    {
                        if (entry.Key.StartsWith(field.Prefix, StringComparison.Ordinal)) { owner = field.Step; break; }
                    }
                    step = Math.Min(step, owner);
                }
                return step == int.MaxValue ? 1 : step;
            }
        }

        public class InputModal : RestaurantEditDto
        {
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            var restaurant = await _reservations.GetRestaurantAsync(id, ct);
            var location = restaurant?.DefaultLocation ?? restaurant?.Locations.FirstOrDefault();
            if (restaurant is null || location is null)
                return NotFound();

            RestaurantId = id;
            Input = ToInput(restaurant, location);
            return Page();
        }

        // Remote check for the Name field (PageRemote). The restaurant itself is excluded from the check.
        [SkipValidation]
        public async Task<JsonResult> OnPostIsRestaurantNameAvailableAsync(long id, CancellationToken ct)
        {
            var available = await _admin.IsRestaurantNameAvailableAsync(Input.Name, id, ct);
            return new JsonResult(available);
        }

        public async Task<IActionResult> OnPostAsync(long id, CancellationToken ct)
        {
            RestaurantId = id;
            if (!ModelState.IsValid)
                return Page();

            var phone = Input.Phone;
            var locationPhone = Input.LocationPhone;
            if (!ModelState.IsValid)
                return Page();

            try
            {
                await _admin.UpdateRestaurantAsync(id, new UpdateRestaurantRequest(
                    Input.Name, Input.OpensAt, Input.ClosesAt, Input.OwnerName, phone, Input.Email, Input.Description,
                    Input.TaxType, Input.TaxPercent, Input.SystemAccessFee, Input.Cuisines, Input.Amenities, Input.IsOpen), ct);

                await _admin.UpdateLocationDetailsAsync(id, Input.LocationId, Input.LocationName, locationPhone,
                    Input.LocationEmail, Input.Street, Input.City, Input.State, Input.Country, Input.ZipCode, ct);

                await _admin.SetLocationBookingPolicyAsync(id, Input.LocationId, Input.Settings.ToPolicy(), ct);

                ToastSuccess("Restaurant saved.");
                return RedirectToPage("/Admin/Restaurants/Details", new { id });
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return Page();
            }
        }

        // Fills the form from the saved restaurant and its first location
        private static InputModal ToInput(Restaurant restaurant, DineBook.Domain.Entities.Location location)
        {
            var phone = restaurant.Phone;
            var locationPhone = location.Phone;
            var policy = location.TryGetBookingPolicy();

            return new InputModal
            {
                LocationId = location.Id,
                Name = restaurant.Name,
                TaxType = restaurant.TaxType,
                IsOpen = restaurant.IsActive,
                OwnerName = restaurant.OwnerName,
                Phone = phone,
                Email = restaurant.Email,
                Description = restaurant.Description,
                OpensAt = restaurant.OpensAt,
                ClosesAt = restaurant.ClosesAt,
                TaxPercent = restaurant.TaxPercent,
                SystemAccessFee = restaurant.SystemAccessFee,
                Cuisines = new Collection<string>(restaurant.Cuisine.Select(c => c.ToString()).ToList()),
                Amenities = new Collection<string>(restaurant.Amenity.Select(a => a.ToString()).ToList()),
                LocationName = location.Name,
                LocationPhone = locationPhone,
                LocationEmail = location.Email,
                Street = location.Address?.Street,
                City = location.Address?.City,
                State = location.Address?.State,
                Country = location.Address?.Country,
                ZipCode = location.Address?.ZipCode,
                Settings = policy is null ? new LocationSettingsDto() : ToSettings(policy),
            };
        }

        private static LocationSettingsDto ToSettings(LocationBookingPolicy policy) => new()
        {
            MaxGuestsPerBooking = policy.MaxGuestsPerBooking,
            FamilyPartyMinGuests = policy.FamilyPartyMinGuests,
            MaxPartyGuests = policy.MaxPartyGuests,
            PrivateDiningMinSeats = policy.PrivateDiningMinSeats,
            PrivateDiningMaxSeats = policy.PrivateDiningMaxSeats,
            MaxCombinedTables = policy.MaxCombinedTables,
            PrivateDiningMinimumFoodOrder = policy.PrivateDiningMinimumFoodOrder,
            ChangeCutoffHours = policy.ChangeCutoffHours,
            DepositWindowMinutes = policy.DepositWindowMinutes,
            MaxDepositRetries = policy.MaxDepositRetries,
            TableSizes = string.Join("\n", policy.TableSizes.Select(t =>
                $"{t.Seats}: {t.MinimumFoodOrder.ToString(CultureInfo.InvariantCulture)}")),
            DepositRules = string.Join("\n", policy.DepositRules.Select(d =>
                $"{d.Kind}, {d.MinGuests}, {d.MaxGuests}, {d.BaseAmount.ToString(CultureInfo.InvariantCulture)}, " +
                $"{d.AdvancePercent.ToString(CultureInfo.InvariantCulture)}, {d.CancellationPercent.ToString(CultureInfo.InvariantCulture)}")),
        };


    }
}
