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

        // Old address: sends the manager to their dashboard at /{restaurant}/{location}/dashboard
        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var workspace = await StaffLocations.GetWorkspaceAsync(CurrentUserId, null, ct);
            // No assignment, or no web address on the location: the dashboard page itself explains which
            if (workspace is null || string.IsNullOrWhiteSpace(workspace.Restaurant.Slug) || string.IsNullOrWhiteSpace(workspace.Current.Slug))
                return RedirectToPage("/Dashboard");

            return LocalRedirect(DineBook.Web.Pages.DashboardModel.DashboardPath(workspace));
        }
    }
}
