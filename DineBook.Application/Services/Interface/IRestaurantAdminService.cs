using DineBook.Application.Paging;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Helpers;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    /// <summary>
    /// Admin use cases: create restaurants, manage locations, tables and the menu. Callers must be authorized.
    /// </summary>
    public interface IRestaurantAdminService
    {
        /// <summary>
        /// One page of all restaurants, open and closed, for the admin table. Search matches the name, owner, email or phone.
        /// Sort is "name", "owner", "status" or "environment"; anything else sorts by name.
        /// </summary>
        Task<PagedResult<Restaurant>> SearchRestaurantsAsync(string search, string sort, bool descending, int page, int pageSize, CancellationToken ct = default);

        Task UpdateHoursAsync(long restaurantId, TimeOnly opensAt, TimeOnly closesAt, CancellationToken ct = default);

        /// <summary>Saves the restaurant's own details. The payment keys are not changed here.</summary>
        Task UpdateRestaurantAsync(long restaurantId, UpdateRestaurantRequest request, CancellationToken ct = default);

        /// <summary>Saves one location's name, phone, email and address.</summary>
        Task UpdateLocationDetailsAsync(long restaurantId, long locationId, string name, string phone, string email, string street, string city, string state, string country, string zipCode, CancellationToken ct = default);

        /// <summary>Creates the restaurant and its first location (the address is stored on the location).</summary>
        Task<Restaurant> CreateRestaurantAsync(CreateRestaurantRequest request, CancellationToken ct = default);

        /// <summary>Activates or deactivates a restaurant. An inactive restaurant takes no new bookings or sign-ups.</summary>
        Task SetRestaurantActiveAsync(long restaurantId, bool active, CancellationToken ct = default);

        Task<Location> AddLocationAsync(long restaurantId, AddLocationRequest request, CancellationToken ct = default);

        /// <summary>Closes or reopens a location for staff. The last open location cannot be closed.</summary>
        Task SetLocationActiveAsync(long restaurantId, long locationId, bool active, CancellationToken ct = default);

        /// <summary>Changes a staff member's first and last name. The email and restaurant are not changed here.</summary>
        Task UpdateStaffAsync(long restaurantId, long userId, string firstName, string lastName, long locationId, CancellationToken ct = default);

        /// <summary>Makes a location the default one. The restaurant's web address opens its default location.</summary>
        Task SetDefaultLocationAsync(long restaurantId, long locationId, CancellationToken ct = default);

        Task<Table> AddTableAsync(long restaurantId, long locationId, string label, int capacity, CancellationToken ct = default);

        Task RenameTableAsync(long restaurantId, long tableId, string label, CancellationToken ct = default);

        /// <summary>Adds a private dining room. It can seat any number up to 40 and is offered to family parties.</summary>
        Task<Table> AddPrivateDiningRoomAsync(long restaurantId, long locationId, string label, int capacity, CancellationToken ct = default);

        /// <summary>Replaces the standard table sizes of one location, for example 1, 2, 4, 6, 8, 10.</summary>
        Task SetLocationBookingPolicyAsync(long restaurantId, long locationId, LocationBookingPolicy policy, CancellationToken ct = default);

        /// <summary>Turns a table into a private dining room, or back into a standard table.</summary>
        Task SetTablePrivateDiningAsync(long restaurantId, long tableId, bool isPrivateDining, CancellationToken ct = default);

        /// <summary>Changes how many guests a table seats. A standard table must keep one of its location's sizes.</summary>
        Task ChangeTableCapacityAsync(long restaurantId, long tableId, int capacity, CancellationToken ct = default);

        // Label and seats in one save. Used by the staff table edit form. Private dining is changed by SetTablePrivateDiningAsync.
        Task UpdateTableAsync(long restaurantId, long tableId, string label, int capacity, CancellationToken ct = default);

        /// <summary>Soft-deletes a table. Past bookings keep it; new bookings no longer use it.</summary>
        Task RemoveTableAsync(long restaurantId, long tableId, CancellationToken ct = default);

        Task SetTableAvailabilityAsync(long restaurantId, long tableId, bool available, CancellationToken ct = default);

        /// <summary>The categories of one location's menu, by name.</summary>
        Task<IReadOnlyList<MenuCategory>> GetMenuCategoriesAsync(long restaurantId, long locationId, CancellationToken ct = default);

        /// <summary>Adds an empty category to one location's menu.</summary>
        Task AddMenuCategoryAsync(long restaurantId, long locationId, string name, CancellationToken ct = default);

        /// <summary>Renames a category. Its dishes show the new name.</summary>
        Task RenameMenuCategoryAsync(long restaurantId, long categoryId, string name, CancellationToken ct = default);

        /// <summary>Moves a dish to another category of the same location.</summary>
        Task MoveMenuItemAsync(long restaurantId, long menuItemId, long categoryId, CancellationToken ct = default);

        /// <summary>All active items on one location's menu, including unavailable ones.</summary>
        Task<IReadOnlyList<MenuItem>> GetMenuAsync(long restaurantId, long locationId, CancellationToken ct = default);

        /// <summary>Adds a dish to one location's menu. The location must belong to the restaurant.</summary>
        Task<MenuItem> AddMenuItemAsync(
            long restaurantId, long locationId, string name, string description, string category, decimal price,
            CancellationToken ct = default);

        /// <summary>Adds a dish to a category of one location. The category is required and must belong to that location.</summary>
        Task<MenuItem> AddMenuItemToCategoryAsync(
            long restaurantId, long locationId, long categoryId, string name, string description, decimal price,
            CancellationToken ct = default);

        Task SetMenuItemAvailabilityAsync(long menuItemId, bool available, CancellationToken ct = default);

        Task UpdateVariantAsync(long restaurantId, long locationId, long variantId, string name, decimal price, bool isAvailable, CancellationToken ct = default);

        Task UpdateModifierGroupAsync(long restaurantId, long locationId, long groupId, string name, int minSelect, int maxSelect, CancellationToken ct = default);

        Task UpdateModifierOptionAsync(long restaurantId, long locationId, long optionId, string name, decimal price, CancellationToken ct = default);

        Task UpdateAvailabilityWindowAsync(long restaurantId, long locationId, long windowId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct = default);

        /// <summary>Adds a named menu (such as Lunch) to one location.</summary>
        Task AddMenuAsync(long restaurantId, long locationId, string name, CancellationToken ct = default);

        Task RenameMenuAsync(long restaurantId, long locationId, long menuId, string name, CancellationToken ct = default);

        Task<bool> IsRestaurantNameAvailableAsync(string name, long? exceptRestaurantId, CancellationToken ct = default);

        Task<bool> IsMenuNameAvailableAsync(long restaurantId, long locationId, string name, long? exceptMenuId, CancellationToken ct = default);

        Task<bool> IsMenuCategoryNameAvailableAsync(long restaurantId, long locationId, string name, long? exceptCategoryId, CancellationToken ct = default);

        /// <summary>Adds a size (such as Half or Full) with its own price to a dish of this location.</summary>
        Task AddVariantAsync(long restaurantId, long locationId, long menuItemId, string name, decimal price, CancellationToken ct = default);

        /// <summary>Adds a choice (such as Toppings) to a dish of this location.</summary>
        Task AddModifierGroupAsync(long restaurantId, long locationId, long menuItemId, string name, int minSelect, int maxSelect, CancellationToken ct = default);

        /// <summary>Adds an option (such as Extra cheese) to a choice of this location.</summary>
        Task AddModifierOptionAsync(long restaurantId, long locationId, long groupId, string name, decimal price, CancellationToken ct = default);

        /// <summary>Adds a day and time window in which a dish of this location is served.</summary>
        Task AddAvailabilityWindowAsync(long restaurantId, long locationId, long menuItemId, DayOfWeek day, TimeOnly startTime, TimeOnly endTime, CancellationToken ct = default);

        /// <summary>Menus, variants, modifier groups and options, and availability windows of one location (read only).</summary>
        Task<MenuTables> GetMenuTablesAsync(long restaurantId, long locationId, CancellationToken ct = default);

        /// <summary>Makes a category active or inactive.</summary>
        Task SetMenuCategoryStatusAsync(long restaurantId, long categoryId, DineBook.Domain.Enums.Status status, CancellationToken ct = default);

        /// <summary>Deletes a category. Refused while it still has dishes.</summary>
        Task DeleteMenuCategoryAsync(long restaurantId, long categoryId, CancellationToken ct = default);

        Task SetOwnerNameAsync(long restaurantId, string ownerName, CancellationToken ct = default);

        Task UpdateDetailsAsync(long restaurantId, string phone, string description, CancellationToken ct = default);

        Task UpdateChargesAsync(long restaurantId, decimal taxPercent, decimal systemAccessFee, CancellationToken ct = default);

        /// <summary>Changes a dish's name, description, price and photo. The dish must belong to the restaurant.</summary>
        Task UpdateMenuItemAsync(long restaurantId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct = default);
    }

    // One location of a new restaurant: address, booking policy and tables. The first location also gets the menu.
    public sealed record NewLocationRequest(
        string LocationName,
        string LocationPhone,
        string LocationEmail,
        string Street,
        string City,
        string State,
        string Country,
        string ZipCode,
        LocationBookingPolicy Policy,
        IReadOnlyList<NewTableRequest> Tables);

    public sealed record CreateRestaurantRequest(
        string Name,
        TimeOnly OpensAt,
        TimeOnly ClosesAt,
        string OwnerName,
        string TaxType,
        string Phone,
        string Email,
        IReadOnlyList<NewLocationRequest> Locations,
        decimal? TaxPercent = null,
        decimal? SystemAccessFee = null,
        string Description = null,
        bool IsOpen = true,
        IReadOnlyList<NewMenuDishRequest> Menu = null,
        IList<Cuisine> Cuisines = null,
        IList<Amenity> Amenities = null,
        PaymentAccountRequest PaymentAccount = null);

    // Environment is the one that takes new payments: "sandbox" or "production"
    public sealed record PaymentAccountRequest(
        string Environment,
        string SandboxAppId = null,
        string SandboxSecretKey = null,
        string ProductionAppId = null,
        string ProductionSecretKey = null);

    // A table of the first location, saved with it
    public sealed record NewTableRequest(string Label, int Capacity, bool IsPrivateDining);

    // A dish of the first location's menu. An empty category lists it under "Other".
    public sealed record NewMenuDishRequest(string Category, string Name, decimal Price, string Description);

    // The menu tables of one location, read together for the admin Menu tabs
    public sealed record MenuTables(
        IReadOnlyList<Menu> Menus,
        IReadOnlyList<MenuItemVariant> Variants,
        IReadOnlyList<MenuModifierGroup> ModifierGroups,
        IReadOnlyList<MenuModifierOption> ModifierOptions,
        IReadOnlyList<MenuItemAvailability> Availability);

    public sealed record AddLocationRequest(
        string Name,
        string Street,
        string City,
        string State,
        string Country,
        string ZipCode,
        string Phone,
        string Email,
        LocationBookingPolicy Policy = null);
}
