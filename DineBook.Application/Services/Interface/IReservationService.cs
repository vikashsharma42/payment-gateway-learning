using DineBook.Application.Paging;
using DineBook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DineBook.Domain.Helpers;

namespace DineBook.Application.Services.Interface
{
    public interface IReservationService
    {
        /// <summary>Current time in the restaurant time zone.</summary>
        DateTime LocalNow();

        Task<IReadOnlyList<Restaurant>> GetRestaurantsAsync(CancellationToken ct = default);

        /// <summary>One page of restaurants ordered by name. openOnly keeps those with an open location (the public directory).</summary>
        Task<PagedResult<Restaurant>> GetRestaurantsPageAsync(int page, int pageSize, bool openOnly, CancellationToken ct = default);

        /// <summary>Restaurant with its tables. Null when it does not exist.</summary>
        Task<Restaurant> GetRestaurantAsync(long restaurantId, CancellationToken ct = default);

        /// <summary>Restaurant with its tables, found by its web address (slug). Null when no restaurant has this slug.</summary>
        Task<Restaurant> GetRestaurantBySlugAsync(string slug, CancellationToken ct = default);

        /// <summary>Start times on a day that still have a free table for the party size.</summary>

        Task<LocationBookingPolicy> GetBookingPolicyAsync(long restaurantId, long? locationId, CancellationToken ct = default);

        Task<IReadOnlyList<DateTime>> GetAvailableSlotsAsync(Restaurant restaurant, DateOnly date, int guests, long? locationId = null, CancellationToken ct = default);

        /// <summary>Books the best-fit free table for a registered customer. Throws DomainException when the request breaks a rule.</summary>
        Task<Reservation> BookAsync(BookingRequest request, CancellationToken ct = default);

        /// <summary>Null when no booking has this code.</summary>
        Task<Reservation> FindByCodeAsync(string code, CancellationToken ct = default);

        /// <summary>
        /// The booking with this code, only when the signed-in account owns it. Null when the code is unknown or belongs to someone else.
        /// </summary>
        Task<Reservation> FindOwnBookingAsync(long customerId, string code, CancellationToken ct = default);

        /// <summary>Signed-in customer cancels their own booking up to the cutoff. The booking must belong to this account.</summary>
        Task<Reservation> CancelOwnBookingAsync(long customerId, string code, CancellationToken ct = default);

        /// <summary>Releases bookings still waiting for their deposit after the deposit window has closed. Returns how many were released.</summary>
        Task<int> ReleaseExpiredDepositHoldsAsync(CancellationToken ct = default);

        /// <summary>Signed-in customer changes the party size and/or special requests of their own booking, up to the cutoff.</summary>
        Task<Reservation> UpdateOwnBookingAsync(long customerId, string code, int guests, string specialRequests, CancellationToken ct = default);

        /// <summary>Staff: guests have arrived. The table becomes occupied.</summary>
        /// <summary>Manager: confirms a party of 11 or more. Its tables are already held.</summary>
        Task ConfirmPartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct = default);

        /// <summary>Manager: declines a party of 11 or more and releases its tables.</summary>
        Task DeclinePartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct = default);

        Task SeatAsync(long restaurantId, long reservationId, CancellationToken ct = default);

        /// <summary>Staff: the visit is over. The table is released.</summary>
        Task CompleteAsync(long restaurantId, long reservationId, CancellationToken ct = default);

        /// <summary>Staff: the guests did not arrive.</summary>
        Task MarkNoShowAsync(long restaurantId, long reservationId, CancellationToken ct = default);
    }

    /// <summary>
    /// CustomerId is the ApplicationUser (Customer role) who is booking.
    /// LocationId limits the table to one open location. Null means any location of the restaurant.
    /// A booking's location is the location of its table, so no extra column is stored.
    /// </summary>
    public sealed record BookingRequest(
        long RestaurantId,
        long CustomerId,
        DateTime StartsAt,
        int Guests,
        string SpecialRequests,
        long LocationId,
        string ClientRequestId = null);
}