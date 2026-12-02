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

        /// <summary>Sets the GST percent and system access fee that the bills of this restaurant use.</summary>
        Task UpdateChargesAsync(long restaurantId, decimal taxPercent, decimal systemAccessFee, CancellationToken ct = default);

        Task<Table> AddTableAsync(long restaurantId, long locationId, string label, int capacity, CancellationToken ct = default);

        Task RenameTableAsync(long restaurantId, long tableId, string label, CancellationToken ct = default);

        /// <summary>Changes how many guests a table seats (1 to 20).</summary>
        Task ChangeTableCapacityAsync(long restaurantId, long tableId, int capacity, CancellationToken ct = default);

        /// <summary>Soft-deletes a table. Past bookings keep it; new bookings no longer use it.</summary>
        Task RemoveTableAsync(long restaurantId, long tableId, CancellationToken ct = default);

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
        string Phone);

    public sealed record AddLocationRequest(
        string Name,
        string Street,
        string City,
        string State,
        string Country,
        string ZipCode,
        string Phone);
}
