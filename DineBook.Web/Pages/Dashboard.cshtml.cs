using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using DineBook.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages
{
    // One page for staff and managers at /{restaurant}/{location}. Each account works at one location, so the figures are for that location.
    // A manager also sees the menu count. Anyone else who opens the address sees the restaurant's public location page.
    public class DashboardModel : AppPageModel
    {
        public sealed record BookingDay(DateTime Day, int Count);
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IReservationService _reservations;

        public DashboardModel(
            ApplicationDbContext applicationDbContext,
            IReservationService reservations)
        {
            _applicationDbContext = applicationDbContext;
            _reservations = reservations;
            AllowedRoles = AppRoles.StaffAreaUserRoles;
        }

        public StaffWorkspace Workspace { get; private set; }

        public bool IsManager => User.IsInRole(nameof(UserRole.Manager));

        public int TodayBookingCount { get; private set; }

        public int PlacedOrderCount { get; private set; }

        public int TableCount { get; private set; }

        public int SeatCount { get; private set; }

        public int DishCount { get; private set; }

        public async Task<IActionResult> OnGetAsync(string slug, string locationSlug, CancellationToken ct)
        {
            // Only the page's allowed roles (staff and manager) may use it. Anyone else gets a 403, not a redirect.
            if (!HasAllowedRole())
                return Forbidden();

            Workspace = await FindWorkspaceAsync(_applicationDbContext, ct);

            // No restaurant or no open location assigned: the page explains that
            if (Workspace is null)
                return Page();

            // A location without a web address cannot have a dashboard address: say so, and show the page without redirecting
            if (string.IsNullOrWhiteSpace(Workspace.Restaurant.Slug) || string.IsNullOrWhiteSpace(Workspace.Current.Slug))
            {
                ToastError("This location has no web address yet. Ask an admin to set one.");
                return Page();
            }

            // The address must name this user's own restaurant and location. Any other address goes to the right one.
            if (!string.Equals(slug, Workspace.Restaurant.Slug, StringComparison.Ordinal)
                || !string.Equals(locationSlug, Workspace.Current.Slug, StringComparison.Ordinal))
            {
                return LocalRedirect(DashboardAddress.For(Workspace));
            }

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;
            var today = _reservations.LocalNow().Date;

            var tableIds = _applicationDbContext.Tables.IgnoreQueryFilters().Where(t => t.LocationId == locationId).Select(t => t.Id);

            TodayBookingCount = await _applicationDbContext.Reservations.AsNoTracking().IgnoreQueryFilters()
                .CountAsync(r => r.RestaurantId == restaurantId && tableIds.Contains(r.TableId) && r.StartsAt >= today && r.StartsAt < today.AddDays(1), ct);

            PlacedOrderCount = await _applicationDbContext.Orders.AsNoTracking().IgnoreQueryFilters()
                .CountAsync(o => o.RestaurantId == restaurantId && tableIds.Contains(o.Reservation.TableId) && o.Status == OrderStatus.Placed, ct);

            var tables = Workspace.Restaurant.Tables.Where(t => t.LocationId == locationId).ToList();
            TableCount = tables.Count;
            SeatCount = tables.Sum(t => t.Capacity);

            if (IsManager)
                DishCount = await _applicationDbContext.MenuItems.AsNoTracking().CountAsync(m => m.Location.RestaurantId == restaurantId && m.LocationId == locationId, ct);

            return Page();
        }

        // Charts (AJAX, called by the page script). Each returns JSON: labels and values.

        // Bookings per day at this location, last 7 days, oldest first
        public async Task<IActionResult> OnPostBookingsChartAsync(CancellationToken ct)
        {
            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
            if (workspace is null)
                return new JsonResult(new { labels = Array.Empty<string>(), values = Array.Empty<int>(), total = 0 });

            var today = _reservations.LocalNow().Date;
            var weekStart = today.AddDays(-6);
            var chartTableIds = _applicationDbContext.Tables.IgnoreQueryFilters().Where(t => t.LocationId == workspace.Current.Id).Select(t => t.Id);
            var starts = await _applicationDbContext.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Where(r => r.RestaurantId == workspace.Restaurant.Id && chartTableIds.Contains(r.TableId)
                    && r.StartsAt >= weekStart && r.StartsAt < today.AddDays(1)
                    && r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.PendingPayment)
                .Select(r => r.StartsAt)
                .ToListAsync(ct);
            var countsByDay = starts.GroupBy(s => s.Date).ToDictionary(g => g.Key, g => g.Count());

            var days = Enumerable.Range(0, 7).Select(i => weekStart.AddDays(i)).ToList();
            var values = days.Select(day => countsByDay.TryGetValue(day, out var count) ? count : 0).ToArray();

            return new JsonResult(new
            {
                labels = days.Select(day => day.ToString("dd MMM", CultureInfo.InvariantCulture)).ToArray(),
                values,
                total = values.Sum()
            });
        }

        // Orders placed at this location for one period: day, week, month or year
        public async Task<IActionResult> OnPostOrdersChartAsync(string period, CancellationToken ct)
        {
            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
            if (workspace is null)
                return new JsonResult(new { labels = Array.Empty<string>(), values = Array.Empty<int>() });

            var now = _reservations.LocalNow();
            var since = OrderChartBuilder.Since(now);
            var orderTableIds = _applicationDbContext.Tables.IgnoreQueryFilters().Where(t => t.LocationId == workspace.Current.Id).Select(t => t.Id);
            var times = await _applicationDbContext.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.RestaurantId == workspace.Restaurant.Id && o.CreatedDateTime >= since && orderTableIds.Contains(o.Reservation.TableId))
                .Select(o => o.CreatedDateTime)
                .ToListAsync(ct);
            var chart = OrderChartBuilder.Build(times, now);

            var series = period switch
            {
                "week" => chart.Week,
                "month" => chart.Month,
                "year" => chart.Year,
                _ => chart.Day
            };
            return new JsonResult(new { labels = series.Labels, values = series.Values });
        }
    }
}
