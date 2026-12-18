using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using DineBook.Domain.ValueObjects;
using DineBook.Web.Helpers;
using DineBook.Web.Infrastructure;
using DineBook.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    public class EditModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public EditModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        [BindProperty(SupportsGet = true)]
        public long Id { get; set; }

        // The location whose tables are shown. Set from the query string (?LocationId=) or from the form.
        [BindProperty(SupportsGet = true)]
        public long LocationId { get; set; }

        // The restaurant and its first location, bound to the wizard form (same fields as Add). Filled on GET.
        [BindProperty]
        public RestaurantCreateDto Input { get; set; } = new();

        // Each form on this page has its own DTO. Their field names are prefixed by the property name.
        [BindProperty]
        public NewLocationDto NewLocation { get; set; } = new();

        [BindProperty]
        public NewTableDto NewTable { get; set; } = new();

        [BindProperty]
        public NewMenuItemDto NewItem { get; set; } = new();

        // Bill charges form. Range is checked by the domain (Restaurant.Update), so a bad value shows as a toast.
        [BindProperty]
        public RestaurantChargesDto Rates { get; set; } = new();

        public Restaurant Restaurant { get; private set; }

        // The location shown below. Always one of the restaurant's locations once loaded.
        public Location SelectedLocation { get; private set; }

        public IReadOnlyList<Table> SelectedTables { get; private set; } = Array.Empty<Table>();

        public IReadOnlyList<MenuItem> Menu { get; private set; } = Array.Empty<MenuItem>();

        public IReadOnlyList<MenuCategory> Categories { get; private set; } = Array.Empty<MenuCategory>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return NotFound();

            FillInput();

            return Page();
        }

        public async Task<IActionResult> OnPostAddLocationAsync(CancellationToken ct)
        {
            ValidateOnly("NewLocation");

            if (!ModelState.IsValid)
            {
                ToastError("Check the location details, then try again.");
                return await ReloadAsync(ct);
            }

            try
            {
                var location = await _admin.AddLocationAsync(Id, new AddLocationRequest(
                    NewLocation.Name, NewLocation.Street, NewLocation.City, NewLocation.State,
                    NewLocation.Country, NewLocation.ZipCode, NewLocation.Phone, NewLocation.Email,
                    NewLocation.Settings.ToPolicy()), ct);

                ToastSuccess($"{location.Name} added. Add its tables next.");
                return RedirectToPage(new { id = Id, locationId = location.Id });
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return await ReloadAsync(ct);
            }
        }

        public async Task<IActionResult> OnPostSetRestaurantActiveAsync(bool active, CancellationToken ct)
        {
            try
            {
                await _admin.SetRestaurantActiveAsync(Id, active, ct);
                ToastSuccess(active ? "Restaurant is open." : "Restaurant is closed. Guests cannot book until it is reopened.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage(new { id = Id });
        }

        public async Task<IActionResult> OnPostUpdateLocationContactAsync(long targetLocationId, string phone, string email, CancellationToken ct)
        {
            try
            {
                await _admin.UpdateLocationContactAsync(Id, targetLocationId, phone, email, ct);
                ToastSuccess("Location contact details saved.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage(new { id = Id, locationId = targetLocationId });
        }

        // Phone and description shown to guests (admin only)
        public async Task<IActionResult> OnPostSaveDetailsAsync(string phone, string description, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                ToastError("Enter a phone number.");
                return RedirectToPage(new { id = Id });
            }

            try
            {
                await _admin.UpdateDetailsAsync(Id, phone, description ?? string.Empty, ct);
                ToastSuccess("Restaurant details saved.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }
            return RedirectToPage(new { id = Id });
        }

        // The restaurant's sandbox and production Cashfree keys, and which one takes payments.
        public async Task<IActionResult> OnPostSetPaymentAccountAsync(
            string cashfreeEnvironment, string sandboxAppId, string sandboxSecretKey,
            string productionAppId, string productionSecretKey, CancellationToken ct)
        {
            try
            {
                await _admin.SetPaymentAccountAsync(Id, new PaymentAccountRequest(
                    cashfreeEnvironment, sandboxAppId, sandboxSecretKey, productionAppId, productionSecretKey), ct);
                ToastSuccess("Payment account saved. Secret keys are stored encrypted and are not shown again.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }
            return RedirectToPage(new { id = Id });
        }

        public async Task<IActionResult> OnPostSetOwnerAsync(string ownerName, CancellationToken ct)
        {
            try
            {
                await _admin.SetOwnerNameAsync(Id, ownerName, ct);
                ToastSuccess("Owner name saved.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage(new { id = Id });
        }

        public async Task<IActionResult> OnPostSetDefaultLocationAsync(long targetLocationId, CancellationToken ct)
        {
            try
            {
                await _admin.SetDefaultLocationAsync(Id, targetLocationId, ct);
                ToastSuccess("Default location updated.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage(new { id = Id, locationId = targetLocationId });
        }

        public async Task<IActionResult> OnPostChangeLocationSlugAsync(long targetLocationId, string slug, CancellationToken ct)
        {
            try
            {
                await _admin.ChangeLocationSlugAsync(Id, targetLocationId, (slug ?? string.Empty).Trim().ToLowerInvariant(), ct);
                ToastSuccess("Web address saved.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage(new { id = Id, locationId = targetLocationId });
        }

        public async Task<IActionResult> OnPostSetLocationActiveAsync(long targetLocationId, bool active, CancellationToken ct)
        {
            await _admin.SetLocationActiveAsync(Id, targetLocationId, active, ct);
            ToastSuccess(active ? "Location reopened." : "Location closed for staff and new bookings.");

            return RedirectToPage(new { id = Id, locationId = targetLocationId });
        }

        public async Task<IActionResult> OnPostAddTableAsync(CancellationToken ct)
        {
            ValidateOnly("NewTable");

            if (!ModelState.IsValid)
            {
                ToastError("Check the table details, then try again.");
                return await ReloadAsync(ct);
            }

            await _admin.AddTableAsync(Id, LocationId, NewTable.TableLabel.Trim(), NewTable.TableCapacity, ct);
            ToastSuccess($"Table {NewTable.TableLabel.Trim()} added.");

            return RedirectToPage(new { id = Id, locationId = LocationId });
        }

        public async Task<IActionResult> OnPostAddItemAsync(CancellationToken ct)
        {
            ValidateOnly("NewItem");

            if (!ModelState.IsValid)
            {
                ToastError("Check the menu item details, then try again.");
                return await ReloadAsync(ct);
            }

            await _admin.AddMenuItemAsync(Id, LocationId, NewItem.ItemName, NewItem.ItemDescription, NewItem.ItemCategory, NewItem.ItemPrice, ct);
            ToastSuccess($"{NewItem.ItemName.Trim()} added to the menu.");

            return RedirectToPage(new { id = Id, locationId = LocationId });
        }

        public async Task<IActionResult> OnPostChargesAsync(CancellationToken ct)
        {
            ValidateOnly("Rates");

            // An empty box would otherwise be saved as zero
            if (!ModelState.IsValid)
            {
                ToastError("Enter both charges.");
                return await ReloadAsync(ct);
            }

            await _admin.UpdateChargesAsync(Id, Rates.TaxPercent, Rates.SystemAccessFee, ct);
            ToastSuccess("Charges saved. New bills at this restaurant use these rates.");

            return RedirectToPage(new { id = Id, locationId = LocationId });
        }

        public async Task<IActionResult> OnPostAddCategoryAsync(string categoryName, CancellationToken ct)
        {
            ModelState.Clear();
            await _admin.AddMenuCategoryAsync(Id, LocationId, categoryName, ct);
            ToastSuccess("Category added.");

            return RedirectToPage(new { id = Id, locationId = LocationId });
        }

        public async Task<IActionResult> OnPostRenameCategoryAsync(long categoryId, string categoryName, CancellationToken ct)
        {
            ModelState.Clear();
            await _admin.RenameMenuCategoryAsync(Id, categoryId, categoryName, ct);
            ToastSuccess("Category renamed.");

            return RedirectToPage(new { id = Id, locationId = LocationId });
        }

        // Name, description and price of a dish, and optionally another category. The photo is kept.
        public async Task<IActionResult> OnPostUpdateItemAsync(long itemId, string name, string description, decimal price, long? categoryId, CancellationToken ct)
        {
            // A price that is not a number binds as zero, which the domain refuses
            ModelState.Clear();

            var item = (await _admin.GetMenuAsync(Id, LocationId, ct)).FirstOrDefault(i => i.Id == itemId)
                ?? throw new DomainException("That dish is not on this location's menu.");

            await _admin.UpdateMenuItemAsync(Id, itemId, (name ?? string.Empty).Trim(), (description ?? string.Empty).Trim(), price, item.ImageUrl, ct);

            if (categoryId is long target && target != item.MenuCategoryId)
                await _admin.MoveMenuItemAsync(Id, itemId, target, ct);

            ToastSuccess("Dish saved.");
            return RedirectToPage(new { id = Id, locationId = LocationId });
        }

        public async Task<IActionResult> OnPostToggleItemAsync(long itemId, bool available, CancellationToken ct)
        {
            await _admin.SetMenuItemAvailabilityAsync(itemId, available, ct);
            ToastSuccess(available ? "Item is available again." : "Item hidden from customers.");

            return RedirectToPage(new { id = Id, locationId = LocationId });
        }

        // The wizard form: saves the restaurant, its first location and its booking settings in one go
        public async Task<IActionResult> OnPostSaveRestaurantAsync(CancellationToken ct)
        {
            // Tables and menu are managed in the sections below, so their text boxes are not part of this form
            ModelState.Remove("Input.TablesText");
            ModelState.Remove("Input.MenuText");
            ValidateOnly("Input");

            // Stored with the dial code, for example +919876543210
            var phone = ResolvePhone(Input.PhoneCountry, Input.Phone, "Input.Phone");
            var locationPhone = ResolvePhone(Input.LocationPhoneCountry, Input.LocationPhone, "Input.LocationPhone");
            if (!ModelState.IsValid)
            {
                ToastError("Check the details, then try again.");
                return await ReloadAsync(ct);
            }

            try
            {
                await _admin.UpdateRestaurantAsync(Id, new UpdateRestaurantRequest(
                    Input.Name, Input.OpensAt, Input.ClosesAt, Input.OwnerName, phone, Input.Email, Input.Description,
                    Input.TaxType, Input.TaxPercent, Input.SystemAccessFee, Input.Cuisines, Input.Amenities, Input.IsOpen,
                    new PaymentAccountRequest(Input.CashfreeEnvironment,
                        Input.CashfreeSandboxAppId, Input.CashfreeSandboxSecretKey,
                        Input.CashfreeProductionAppId, Input.CashfreeProductionSecretKey)), ct);

                await _admin.UpdateLocationDetailsAsync(Id, LocationId, Input.LocationName, Input.Street, Input.City,
                    Input.State, Input.Country, Input.ZipCode, locationPhone, Input.LocationEmail, ct);

                await _admin.SetLocationBookingPolicyAsync(Id, LocationId, Input.Settings.ToPolicy(), ct);

                ToastSuccess("Restaurant saved.");
                return RedirectToPage(new { id = Id, locationId = LocationId });
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return await ReloadAsync(ct);
            }
        }

        // Fills the wizard from the saved restaurant and its first location. Secrets are never shown: a blank box keeps the stored key.
        private void FillInput()
        {
            var r = Restaurant;
            var location = SelectedLocation;
            var policy = location?.TryGetBookingPolicy();

            Input = new RestaurantCreateDto
            {
                Name = r.Name,
                TaxType = r.TaxType,
                IsOpen = r.IsActive,
                OwnerName = r.OwnerName,
                Phone = WithoutIndianCode(r.Phone),
                PhoneCountry = CountryRules.Default,
                Email = r.Email,
                Description = r.Description,
                OpensAt = r.OpensAt,
                ClosesAt = r.ClosesAt,
                TaxPercent = r.TaxPercent,
                SystemAccessFee = r.SystemAccessFee,
                //  Cuisines = new System.Collections.ObjectModel.Collection<string>(SplitStored(r.Cuisine)),
                //  Amenities = new System.Collections.ObjectModel.Collection<string>(SplitStored(r.Amenity)),
                // Open item: the Restaurant does not store which environment is active, so the form starts on sandbox
                CashfreeEnvironment = "sandbox",
                CashfreeSandboxAppId = r.SandboxAppId,
                CashfreeProductionAppId = r.ProductionAppId,

                LocationName = location?.Name,
                LocationPhone = WithoutIndianCode(location?.Phone),
                LocationPhoneCountry = CountryRules.Default,
                LocationEmail = location?.Email,
                Street = location?.Address?.Street,
                City = location?.Address?.City,
                State = location?.Address?.State,
                Country = location?.Address?.Country,
                ZipCode = location?.Address?.ZipCode,

                Settings = policy is null ? new LocationSettingsDto() : ToSettings(policy),
            };
        }

        private static LocationSettingsDto ToSettings(LocationBookingPolicy p) => new()
        {
            MaxGuestsPerBooking = p.MaxGuestsPerBooking,
            FamilyPartyMinGuests = p.FamilyPartyMinGuests,
            MaxPartyGuests = p.MaxPartyGuests,
            PrivateDiningMinSeats = p.PrivateDiningMinSeats,
            PrivateDiningMaxSeats = p.PrivateDiningMaxSeats,
            MaxCombinedTables = p.MaxCombinedTables,
            PrivateDiningMinimumFoodOrder = p.PrivateDiningMinimumFoodOrder,
            TableSizes = string.Join("\n", p.TableSizes.Select(t => $"{t.Seats}: {t.MinimumFoodOrder:0.##}")),
            DepositRules = string.Join("\n", p.DepositRules.Select(d =>
                $"{d.Kind}, {d.MinGuests}, {d.MaxGuests}, {d.BaseAmount:0.##}, {d.AdvancePercent:0.##}, {d.CancellationPercent:0.##}")),
            ChangeCutoffHours = p.ChangeCutoffHours,
            DepositWindowMinutes = p.DepositWindowMinutes,
            MaxDepositRetries = p.MaxDepositRetries,
        };

        // The phone is stored with +91; the form takes the number without it
        private static string WithoutIndianCode(string phone) =>
            string.IsNullOrWhiteSpace(phone) ? null
            : phone.StartsWith("+91", StringComparison.Ordinal) ? phone.Substring(3)
            : phone;

        private static List<string> SplitStored(string text) =>
            string.IsNullOrWhiteSpace(text)
                ? new List<string>()
                : text.Split(RestaurantFeatures.Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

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

        // Only the submitted form is validated. The other forms are bound too, but their errors must not block this one.
        private void ValidateOnly(string form)
        {
            foreach (var key in ModelState.Keys.Where(k => !k.StartsWith(form + ".", StringComparison.Ordinal)).ToList())
                ModelState.Remove(key);
        }

        private async Task<IActionResult> ReloadAsync(CancellationToken ct)
        {
            return await LoadAsync(ct) ? Page() : NotFound();
        }

        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(Id, ct);
            if (Restaurant is null)
                return false;

            // Show the requested location, or the first open one when none is asked for
            SelectedLocation = Restaurant.Locations.FirstOrDefault(l => l.Id == LocationId)
                ?? Restaurant.Locations.OrderBy(l => l.Id).FirstOrDefault(l => l.IsActive)
                ?? Restaurant.Locations.OrderBy(l => l.Id).FirstOrDefault();
            LocationId = SelectedLocation?.Id ?? 0;

            SelectedTables = SelectedLocation is null
                ? Array.Empty<Table>()
                : Restaurant.TablesAt(SelectedLocation).OrderBy(t => t.Label).ToList();

            Menu = SelectedLocation is null
                ? Array.Empty<MenuItem>()
                : await _admin.GetMenuAsync(Id, SelectedLocation.Id, ct);

            Categories = SelectedLocation is null
                ? Array.Empty<MenuCategory>()
                : await _admin.GetMenuCategoriesAsync(Id, SelectedLocation.Id, ct);
            return true;
        }

        public class NewLocationDto
        {
            [Required(ErrorMessage = "Location name is required.")]
            [StringLength(100)]
            [Display(Name = "Name")]
            public string Name { get; set; }

            [Required(ErrorMessage = "Street is required.")]
            [StringLength(200)]
            [Display(Name = "Street")]
            public string Street { get; set; }

            [Required(ErrorMessage = "City is required.")]
            [StringLength(100)]
            [Display(Name = "City")]
            public string City { get; set; }

            [Required(ErrorMessage = "State is required.")]
            [StringLength(100)]
            [Display(Name = "State")]
            public string State { get; set; }

            [Required(ErrorMessage = "Country is required.")]
            [StringLength(100)]
            [Display(Name = "Country")]
            public string Country { get; set; } = "India";

            [Required(ErrorMessage = "Zip code is required.")]
            [StringLength(20)]
            [Display(Name = "Zip code")]
            public string ZipCode { get; set; }

            [StringLength(15)]
            [Display(Name = "Phone (optional)")]
            public string Phone { get; set; }

            [Required(ErrorMessage = "Location email is required.")]
            [EmailAddress(ErrorMessage = "Enter a valid location email.")]
            [StringLength(254)]
            [Display(Name = "Email")]
            public string Email { get; set; }

            public LocationSettingsDto Settings { get; set; } = new();
        }

        // Add-menu-item form on the restaurant admin page
        public class NewMenuItemDto
        {
            [Required(ErrorMessage = "Item name is required.")]
            [StringLength(100)]
            [Display(Name = "Name")]
            public string ItemName { get; set; }

            [StringLength(300)]
            [Display(Name = "Description")]
            public string ItemDescription { get; set; }

            // Optional: a dish without a category is listed under "Other"
            [StringLength(50)]
            [Display(Name = "Category (optional)")]
            public string ItemCategory { get; set; }

            [Range(0.01, 100000, ErrorMessage = "Price must be between 0.01 and 100000.")]
            [Display(Name = "Price")]
            public decimal ItemPrice { get; set; }
        }

        // Add-table form on the restaurant admin page
        public class NewTableDto
        {
            [Required(ErrorMessage = "Table label is required.")]
            [StringLength(20)]
            [Display(Name = "Table label")]
            public string TableLabel { get; set; }

            [Range(1, int.MaxValue, ErrorMessage = "Seats must be at least 1.")]
            [Display(Name = "Seats")]
            public int TableCapacity { get; set; } = 2;
        }

        public class RestaurantChargesDto
        {
            [Range(0, 100, ErrorMessage = "GST must be between 0 and 100 percent.")]
            [Display(Name = "GST (percent)")]
            public decimal TaxPercent { get; set; }

            [Range(0, 10000, ErrorMessage = "The access fee must be between 0 and 10,000.")]
            [Display(Name = "System access fee per order")]
            public decimal SystemAccessFee { get; set; }
        }
    }
}
