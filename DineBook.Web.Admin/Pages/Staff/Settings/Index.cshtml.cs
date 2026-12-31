using DineBook.Domain.Exceptions;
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

namespace DineBook.Web.Admin.Pages.Staff.Settings
{
    // Booking settings of one location, read-only. The Edit settings page changes them.
    // The two tables load through server-side DataTables, queried here from the DbContext.
    public class BookingSettingsModel : ManagerPageModel
    {
        private readonly ApplicationDbContext _applicationDbContext;

        public BookingSettingsModel(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        public LocationBookingPolicy CurrentPolicy { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is not null)
                CurrentPolicy = Workspace.Current.TryGetBookingPolicy();

            return Page();
        }

        // Server-side DataTables rows: deposit rules
        public async Task<IActionResult> OnPostRulesDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                throw new DomainException("The list request is missing.");

            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()), true);

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;

            IQueryable<dynamic> query = _applicationDbContext.Set<LocationDepositRule>().AsNoTracking()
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

            var totalRecords = await query.CountAsync(ct);
            var totalRecordsFiltered = totalRecords;
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }

        // Server-side DataTables rows: table sizes
        public async Task<IActionResult> OnPostSizesDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                throw new DomainException("The list request is missing.");

            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()), true);

            var restaurantId = Workspace.Restaurant.Id;
            var locationId = Workspace.Current.Id;

            IQueryable<dynamic> query = _applicationDbContext.Set<LocationTableSize>().AsNoTracking()
                .Where(s => s.LocationSetting.Location.RestaurantId == restaurantId && s.LocationSetting.LocationId == locationId)
                .Select(s => new
                {
                    id = s.Id,
                    seats = s.Seats,
                    minimumFoodOrder = s.MinimumFoodOrder
                });

            var totalRecords = await query.CountAsync(ct);
            var totalRecordsFiltered = totalRecords;
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }
    }
}
