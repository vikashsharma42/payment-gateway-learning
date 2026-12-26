using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Entities;
using DineBook.Domain.Helpers;
using DineBook.Infrastructure.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Settings
{
    // Booking settings of one location, read-only. The Edit settings page changes them.
    // The two tables load through server-side DataTables, queried here from the DbContext.
    public class BookingSettingsModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly ApplicationDbContext _db;

        public BookingSettingsModel(IStaffLocationService staffLocations, ApplicationDbContext db)
        {
            _staffLocations = staffLocations;
            _db = db;
        }

        public LocationBookingPolicy CurrentPolicy { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is not null)
                CurrentPolicy = Workspace.Current.TryGetBookingPolicy();

            return Page();
        }

        // Server-side DataTables rows: deposit rules
        public async Task<IActionResult> OnPostRulesDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()));

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;

            IQueryable<dynamic> rows = _db.Set<LocationDepositRule>().AsNoTracking()
                .Where(r => r.LocationSetting.Location.RestaurantId == restaurantId && r.LocationSetting.LocationId == locationId)
                .Select(r => new
                {
                    id = r.Id,
                    kind = r.Kind,
                    minGuests = r.MinGuests,
                    maxGuests = r.MaxGuests,
                    baseAmount = r.BaseAmount,
                    advancePercent = r.AdvancePercent,
                    cancellationPercent = r.CancellationPercent
                });
            return new DataTablesJsonResult(await DataTablesPageAsync(rows, request, "", ct));
        }

        // Server-side DataTables rows: table sizes
        public async Task<IActionResult> OnPostSizesDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            await LoadWorkspaceAsync(_staffLocations, ct);
            if (Workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()));

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;

            IQueryable<dynamic> rows = _db.Set<LocationTableSize>().AsNoTracking()
                .Where(s => s.LocationSetting.Location.RestaurantId == restaurantId && s.LocationSetting.LocationId == locationId)
                .Select(s => new
                {
                    id = s.Id,
                    seats = s.Seats,
                    minimumFoodOrder = s.MinimumFoodOrder
                });
            return new DataTablesJsonResult(await DataTablesPageAsync(rows, request, "", ct));
        }
    }
}
