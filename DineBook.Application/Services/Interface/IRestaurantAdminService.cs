using DineBook.Application.Paging;
using DineBook.Domain.Entities;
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

        /// <summary>Creates the restaurant and its first location (the address is stored on the location).</summary>
        Task<Restaurant> CreateRestaurantAsync(CreateRestaurantRequest request, CancellationToken ct = default);

        /// <summary>Activates or deactivates a restaurant. An inactive restaurant takes no new bookings or sign-ups.</summary>
        Task SetRestaurantActiveAsync(long restaurantId, bool active, CancellationToken ct = default);

        Task<Location> AddLocationAsync(long restaurantId, AddLocationRequest request, CancellationToken ct = default);

        /// <summary>Closes or reopens a location for staff. The last open location cannot be closed.</summary>
        Task SetLocationActiveAsync(long restaurantId, long locationId, bool active, CancellationToken ct = default);

        /// <summary>Makes a location the default one. The restaurant's web address opens its default location.</summary>
        Task SetDefaultLocationAsync(long restaurantId, long locationId, CancellationToken ct = default);

        /// <summary>Changes a location's web address. It must be unique within the restaurant.</summary>
        Task ChangeLocationSlugAsync(long restaurantId, long locationId, string slug, CancellationToken ct = default);

        /// <summary>Contact phone and description shown to customers.</summary>
        Task UpdateDetailsAsync(long restaurantId, string phone, string description, CancellationToken ct = default);

        /// <summary>The owner's full name, shown to admin.</summary>
        Task SetOwnerNameAsync(long restaurantId, string ownerName, CancellationToken ct = default);

        /// <summary>A location's phone and email. Its address does not change here.</summary>
        Task UpdateLocationContactAsync(long restaurantId, long locationId, string phone, string email, CancellationToken ct = default);

        /// <summary>Sets the GST percent and system access fee that the bills of this restaurant use.</summary>
        Task UpdateChargesAsync(long restaurantId, decimal taxPercent, decimal systemAccessFee, CancellationToken ct = default);

        /// <summary>Saves the restaurant's own details (name, hours, owner, contact, cuisines, amenities, open flag, Cashfree account).</summary>
        Task UpdateRestaurantAsync(long restaurantId, UpdateRestaurantRequest request, CancellationToken ct = default);

        /// <summary>Saves the name, address and contact of one location.</summary>
        Task UpdateLocationDetailsAsync(long restaurantId, long locationId, string name, string street, string city, string state, string country, string zipCode, string phone, string email, CancellationToken ct = default);

        /// <summary>
        /// Saves the restaurant's sandbox and production Cashfree keys and chooses which one takes payments.
        /// A blank secret keeps the saved one. Secrets are encrypted before they are stored and are never returned.
        /// </summary>
        Task SetPaymentAccountAsync(long restaurantId, PaymentAccountRequest account, CancellationToken ct = default);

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

        /// <summary>Soft-deletes a table. Past bookings keep it; new bookings no longer use it.</summary>
        Task RemoveTableAsync(long restaurantId, long tableId, CancellationToken ct = default);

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

        Task SetMenuItemAvailabilityAsync(long menuItemId, bool available, CancellationToken ct = default);

        /// <summary>Changes a dish's name, description, price and photo. The dish must belong to the restaurant.</summary>
        Task UpdateMenuItemAsync(long restaurantId, long menuItemId, string name, string description, decimal price, string imageUrl, CancellationToken ct = default);

        /// <summary>Soft-deletes a menu item. Past orders keep it.</summary>
        Task RemoveMenuItemAsync(long menuItemId, CancellationToken ct = default);
    }

    public sealed record CreateRestaurantRequest(
        string Name,
        TimeOnly OpensAt,
        TimeOnly ClosesAt,
        string LocationName,
        string Street,
        string City,
        string State,
        string Country,
        string ZipCode,
        string Phone,
        string Email = null,
        string LocationEmail = null,
        LocationBookingPolicy LocationPolicy = null,
        string OwnerName = null,
        string Description = null,
        decimal? TaxPercent = null,
        decimal? SystemAccessFee = null,
        string LocationPhone = null,
        string Slug = null,
        string LocationSlug = null,
        string TaxType = null,
        bool IsOpen = true,
        System.Collections.Generic.IReadOnlyList<NewTableRequest> Tables = null,
        System.Collections.Generic.IReadOnlyList<NewMenuDishRequest> Menu = null,
        System.Collections.Generic.IReadOnlyList<string> Cuisines = null,
        System.Collections.Generic.IReadOnlyList<string> Amenities = null,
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
