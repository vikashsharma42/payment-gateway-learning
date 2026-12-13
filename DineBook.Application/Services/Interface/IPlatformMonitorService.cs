using DineBook.Application.Paging;
using DineBook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    /// <summary>SuperAdmin view across every restaurant: counts and the most recent bookings, orders and payments.</summary>
    public interface IPlatformMonitorService
    {
        /// <summary>Platform-wide counts. "Bookings today" counts bookings that start on the given day.</summary>
        Task<PlatformStats> GetStatsAsync(DateTime day, CancellationToken ct = default);

        /// <summary>Most recent bookings across all restaurants, at most `take` rows (capped at 50). Restaurant is loaded.</summary>
        Task<IReadOnlyList<Reservation>> GetRecentReservationsAsync(int take, CancellationToken ct = default);

        /// <summary>Most recent food orders across all restaurants, at most `take` rows (capped at 50). Restaurant, items and payments are loaded.</summary>
        Task<IReadOnlyList<Orders>> GetRecentOrdersAsync(int take, CancellationToken ct = default);

        /// <summary>Most recent payments and refunds across all restaurants, at most `take` rows (capped at 50). Order and restaurant are loaded.</summary>
        Task<IReadOnlyList<Payment>> GetRecentPaymentsAsync(int take, CancellationToken ct = default);

        /// <summary>One page of every payment and refund, newest first.</summary>
        Task<PagedResult<Payment>> GetPaymentsPageAsync(int page, int pageSize, CancellationToken ct = default);

        /// <summary>Paid money per UTC day for the last `days` days (1 to 31), oldest first. Days with no payments show 0.</summary>
        Task<IReadOnlyList<DailyRevenue>> GetDailyRevenueAsync(int days, CancellationToken ct = default);
    }

    public sealed record DailyRevenue(DateTime Day, decimal Amount);

    public sealed record PlatformStats(
        int Restaurants,
        int ActiveRestaurants,
        int Users,
        int Customers,
        int BookingsToday,
        int PlacedOrders);
}
