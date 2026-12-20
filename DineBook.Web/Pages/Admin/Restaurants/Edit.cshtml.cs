using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Helpers;
using DineBook.Domain.Exceptions;
using DineBook.Domain.ValueObjects;
using DineBook.Web.Infrastructure;
using DineBook.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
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

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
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

        public async Task<IActionResult> OnPostAsync(long id, CancellationToken ct)
        {
            RestaurantId = id;
            if (!ModelState.IsValid)
                return Page();

            var phone = ResolvePhone(Input.PhoneCountry, Input.Phone, "Input.Phone");
            var locationPhone = ResolvePhone(Input.LocationPhoneCountry, Input.LocationPhone, "Input.LocationPhone");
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
        private static InputModal ToInput(Restaurant restaurant, Location location)
        {
            var (phoneCountry, phone) = SplitPhone(restaurant.Phone);
            var (locationCountry, locationPhone) = SplitPhone(location.Phone);
            var policy = location.TryGetBookingPolicy();

            return new InputModal
            {
                LocationId = location.Id,
                Name = restaurant.Name,
                TaxType = restaurant.TaxType,
                IsOpen = restaurant.IsActive,
                OwnerName = restaurant.OwnerName,
                Phone = phone,
                PhoneCountry = phoneCountry,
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
                LocationPhoneCountry = locationCountry,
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

        // A stored number is "+" and the dial code, then the national number. The country is the one whose dial code it starts with.
        private static (Country Country, string National) SplitPhone(string stored)
        {
            var digits = new string((stored ?? string.Empty).Where(char.IsDigit).ToArray());
            foreach (var country in CountryRules.All)
            {
                if (digits.StartsWith(country.Rules().Dial, System.StringComparison.Ordinal))
                    return (country, PhoneNumbers.National(country, digits));
            }

            return (CountryRules.Default, digits);
        }

        // A wrong number is shown under its own field, so the wizard opens that step
        private string ResolvePhone(Country country, string typed, string field)
        {
            try
            {
                return "+" + PhoneNumbers.Resolve(country, typed);
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(field, ex.Message);
                return null;
            }
        }
    }
}
