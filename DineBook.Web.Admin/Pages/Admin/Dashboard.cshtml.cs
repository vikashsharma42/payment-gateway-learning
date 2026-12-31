using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // Platform-wide view for the SuperAdmin: counts, the revenue chart and the most recent activity table
    public class DashboardModel : AppPageModel
    {
        // One row of the recent activity table (JSON for DataTables)
        public sealed record ActivityRow(string Kind, string Title, string Detail, string Ago);

        private readonly IPlatformMonitorService _monitor;
        private readonly IReservationService _reservations;

        public DashboardModel(IPlatformMonitorService monitor, IReservationService reservations)
        {
            _monitor = monitor;
            _reservations = reservations;
        }

        public PlatformStats Stats { get; private set; }

        // Paid money per day, last 7 days, oldest first (Revenue overview chart)
        public IReadOnlyList<DailyRevenue> Revenue { get; private set; } = Array.Empty<DailyRevenue>();

        public decimal RevenueTotal => Revenue.Sum(d => d.Amount);

        // Display name of the signed-in admin, for the greeting
        public string GreetName => CurrentUser.DisplayName(User) ?? "Admin";

        // Line chart data for the revenue chart (paid money per day, last 7 days), as JSON for the page script
        public string RevenueChartJson => System.Text.Json.JsonSerializer.Serialize(new
        {
            labels = Revenue.Select(d => d.Day.ToString("dd MMM", System.Globalization.CultureInfo.InvariantCulture)).ToArray(),
            values = Revenue.Select(d => d.Amount).ToArray()
        });

        // Rows shown in each recent list. The query takes only these rows.
        private const int RecentRows = 10;

        // The activity table takes this many rows after merging the three lists, newest first
        private const int ActivityRows = 5;

        public async Task OnGetAsync(CancellationToken ct)
        {
            Stats = await _monitor.GetStatsAsync(_reservations.LocalNow(), ct);
            Revenue = await _monitor.GetDailyRevenueAsync(7, ct);
        }

        // Recent activity for the table (AJAX, called by the page script). Bookings, orders and payments merged, newest first.
        public async Task<IActionResult> OnPostActivityDataAsync(CancellationToken ct)
        {
            var bookings = await _monitor.GetRecentReservationsAsync(RecentRows, ct);
            var orders = await _monitor.GetRecentOrdersAsync(RecentRows, ct);
            var payments = await _monitor.GetRecentPaymentsAsync(RecentRows, ct);
            var now = DateTimeOffset.UtcNow;

            var activity = new List<(DateTimeOffset At, ActivityRow Row)>();
            foreach (var booking in bookings.Take(ActivityRows))
            {
                activity.Add((booking.CreatedDateTime, new ActivityRow("booking", "New booking at " + (booking.Restaurant?.Name ?? "a restaurant"), booking.Code, null)));
            }
            foreach (var order in orders.Take(ActivityRows))
            {
                activity.Add((order.CreatedDateTime, new ActivityRow("order", "Order " + order.OrderNo + " received", order.Restaurant?.Name ?? "", null)));
            }
            foreach (var payment in payments.Take(ActivityRows))
            {
                var isPaid = payment.Status == PaymentStatus.Paid;
                activity.Add((payment.CreatedDateTime, new ActivityRow(isPaid ? "paid" : "payment",
                    isPaid ? "Payment successful" : "Payment " + payment.Status.ToString().ToLowerInvariant(),
                    DineBook.Web.Helpers.Money.Inr(payment.Amount.Amount), null)));
            }

            var rows = activity
                .OrderByDescending(a => a.At)
                .Take(ActivityRows)
                .Select(a => a.Row with { Ago = AgoText(now - a.At) })
                .ToList();

            return new JsonResult(new { data = rows });
        }

        private static string AgoText(TimeSpan ago)
        {
            return ago.TotalMinutes < 1 ? "just now"
                : ago.TotalHours < 1 ? ((int)ago.TotalMinutes) + " min ago"
                : ago.TotalDays < 1 ? ((int)ago.TotalHours) + " hr ago"
                : ((int)ago.TotalDays) + " d ago";
        }
    }
}
