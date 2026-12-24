using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using DineBook.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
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

        private readonly IStaffLocationService _staffLocations;
        private readonly IStaffWorkService _work;
        private readonly IRestaurantAdminService _admin;
        private readonly IReservationService _reservations;

        public DashboardModel(
            IStaffLocationService staffLocations,
            IStaffWorkService work,
            IRestaurantAdminService admin,
            IReservationService reservations)
        {
            _staffLocations = staffLocations;
            _work = work;
            _admin = admin;
            _reservations = reservations;
        }

        public StaffWorkspace Workspace { get; private set; }

        public bool IsManager => User.IsInRole(nameof(UserRole.Manager));

        public int TodayBookingCount { get; private set; }

        public int PlacedOrderCount { get; private set; }

        public int TableCount { get; private set; }

        public int SeatCount { get; private set; }

        public int DishCount { get; private set; }

        // Bookings per day at this location, last 7 days, oldest first (Bookings per day chart)
        public IReadOnlyList<BookingDay> BookingsLastWeek { get; private set; } = Array.Empty<BookingDay>();

        public OrderChart Chart { get; private set; } = new(OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData);

        public async Task<IActionResult> OnGetAsync(string slug, string locationSlug, CancellationToken ct)
        {
            if (!User.IsInRole(nameof(UserRole.Staff)) && !User.IsInRole(nameof(UserRole.Manager)))
                return RedirectToPage("/Restaurants/Location", new { slug, locationSlug });

            Workspace = await _staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct);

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

            var bookings = await _work.GetReservationsAsync(restaurantId, locationId, today, ct);
            TodayBookingCount = bookings.Count(b => b.StartsAt.Date == today);

            var orders = await _work.GetOrdersAsync(restaurantId, locationId, ct);
            PlacedOrderCount = orders.Count(o => o.Status == OrderStatus.Placed);

            var tables = Workspace.Restaurant.Tables.Where(t => t.LocationId == locationId).ToList();
            TableCount = tables.Count;
            SeatCount = tables.Sum(t => t.Capacity);

            if (IsManager)
                DishCount = (await _admin.GetMenuAsync(restaurantId, locationId, ct)).Count;

            var now = _reservations.LocalNow();
            var times = await _work.GetOrderTimesAsync(restaurantId, locationId, OrderChartBuilder.Since(now), ct);
            Chart = OrderChartBuilder.Build(times, now);

            var weekStart = today.AddDays(-6);
            var starts = await _work.GetBookingStartTimesAsync(restaurantId, locationId, weekStart, today.AddDays(1), ct);
            var countsByDay = starts.GroupBy(s => s.Date).ToDictionary(g => g.Key, g => g.Count());
            BookingsLastWeek = Enumerable.Range(0, 7)
                .Select(i =>
                {
                    var day = weekStart.AddDays(i);
                    return new BookingDay(day, countsByDay.TryGetValue(day, out var count) ? count : 0);
                })
                .ToList();

            return Page();
        }
    }
}
