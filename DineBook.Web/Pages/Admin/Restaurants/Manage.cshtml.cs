using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Dtos;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    public class ManageModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IRestaurantAdminService _admin;

        public ManageModel(IReservationService reservations, IRestaurantAdminService admin)
        {
            _reservations = reservations;
            _admin = admin;
        }

        [BindProperty(SupportsGet = true)]
        public long Id { get; set; }

        // The location whose tables are shown. Set from the query string (?LocationId=) or from the form.
        [BindProperty(SupportsGet = true)]
        public long LocationId { get; set; }

        // Each form on this page has its own DTO. Their field names are prefixed by the property name.
        [BindProperty]
        public NewLocationDto NewLocation { get; set; } = new();

        [BindProperty]
        public NewTableDto NewTable { get; set; } = new();

        [BindProperty]
        public NewMenuItemDto NewItem { get; set; } = new();

        // Bill charges form. Range is checked by the domain (UpdateCharges), so a bad value shows as a toast.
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

            return Page();
        }

        public async Task<IActionResult> OnPostAddLocationAsync(CancellationToken ct)
        {
            ValidateOnly("NewLocation");

            if (!ModelState.IsValid)
            {
                ToastError("Please check the location details and try again.");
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
                ToastSuccess("Location contact saved.");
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
                ToastError("Phone is required.");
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
                ToastSuccess("Default location changed.");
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
                ToastError("Please check the table details and try again.");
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
                ToastError("Please check the menu item details and try again.");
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
                ToastError("Please enter both charges.");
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
                : Restaurant.TablesAt(SelectedLocation.Id).OrderBy(t => t.Label).ToList();

            Menu = SelectedLocation is null
                ? Array.Empty<MenuItem>()
                : await _admin.GetMenuAsync(Id, SelectedLocation.Id, ct);

            Categories = SelectedLocation is null
                ? Array.Empty<MenuCategory>()
                : await _admin.GetMenuCategoriesAsync(Id, SelectedLocation.Id, ct);
            return true;
        }
    }
}
