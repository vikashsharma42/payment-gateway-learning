using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // Platform-wide view for the SuperAdmin: counts and the most recent activity
    public class DashboardModel : AppPageModel
    {
        private readonly IPlatformMonitorService _monitor;
        private readonly IReservationService _reservations;

        public DashboardModel(IPlatformMonitorService monitor, IReservationService reservations)
        {
            _monitor = monitor;
            _reservations = reservations;
        }

        public PlatformStats Stats { get; private set; }

        public IReadOnlyList<Reservation> RecentBookings { get; private set; }

        public IReadOnlyList<Orders> RecentOrders { get; private set; }

        public IReadOnlyList<Payment> RecentPayments { get; private set; }

        // Paid money per day, last 7 days, oldest first (Revenue overview chart)
        public IReadOnlyList<DailyRevenue> Revenue { get; private set; } = Array.Empty<DailyRevenue>();

        // Rows shown in each recent list. The query takes only these rows (it used to load 50 and keep 10).
        private const int RecentRows = 10;

        public async Task OnGetAsync(CancellationToken ct)
        {
            Stats = await _monitor.GetStatsAsync(_reservations.LocalNow(), ct);
            RecentBookings = await _monitor.GetRecentReservationsAsync(RecentRows, ct);
            RecentOrders = await _monitor.GetRecentOrdersAsync(RecentRows, ct);
            RecentPayments = await _monitor.GetRecentPaymentsAsync(RecentRows, ct);
            Revenue = await _monitor.GetDailyRevenueAsync(7, ct);
        }
    }
}
