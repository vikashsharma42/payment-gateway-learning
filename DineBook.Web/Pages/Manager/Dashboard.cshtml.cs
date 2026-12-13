using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Manager
{
    public class DashboardModel : ManagerPageModel
    {
        private readonly IStaffWorkService _work;
        private readonly IReservationService _reservations;

        public DashboardModel(
            IStaffLocationService staffLocations,
            IRestaurantAdminService admin,
            IStaffWorkService work,
            IReservationService reservations)
            : base(staffLocations, admin)
        {
            _work = work;
            _reservations = reservations;
        }

        public int OpenLocationCount { get; private set; }
        public int TableCount { get; private set; }
        public int DishCount { get; private set; }
        public int TodayBookingCount { get; private set; }
        public int PlacedOrderCount { get; private set; }
        
        // Orders placed per day, week, month and year, for this view
        public OrderChart Chart { get; private set; } = new(OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData);

        // Today's bookings counted by the hour they start (index 0 = midnight)
        public int[] BookingsPerHour { get; private set; } = new int[24];

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(null, ct);
            if (Workspace is null)
                return Page();

            var restaurantId = Workspace.Restaurant.Id;
            var today = _reservations.LocalNow().Date;

            OpenLocationCount = Workspace.Locations.Count;
            TableCount = Workspace.Restaurant.Tables.Count;
            // Each location has its own menu: the count is for the location being worked on
            DishCount = (await Admin.GetMenuAsync(restaurantId, Workspace.Current.Id, ct)).Count;

            var bookings = await _work.GetRestaurantReservationsAsync(restaurantId, today, ct);
            foreach (var booking in bookings.Where(b => b.StartsAt.Date == today))
            {
                TodayBookingCount++;
                BookingsPerHour[booking.StartsAt.Hour]++;
            }

            var orders = await _work.GetRestaurantOrdersAsync(restaurantId, ct);
            PlacedOrderCount = orders.Count(o => o.Status == OrderStatus.Placed);
            
            var now = _reservations.LocalNow();
            var times = await _work.GetOrderTimesAsync(restaurantId, null, OrderChartBuilder.Since(now), ct);
            Chart = OrderChartBuilder.Build(times, now);

            return Page();
        }
    }
}
