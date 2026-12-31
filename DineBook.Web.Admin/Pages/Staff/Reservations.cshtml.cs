using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff
{
    // Today's and upcoming bookings at the staff member's current location. Rows load from IndexData into DataTables.
    // Seat, Complete, No-show and the party actions are called by the page script and answer with Ok().
    [Authorize(Roles = "Staff,Manager")]
    public class ReservationsModel : AppPageModel
    {
        private readonly IStaffWorkService _work;
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IReservationService _reservations;

        public ReservationsModel(ApplicationDbContext applicationDbContext, IStaffWorkService work, IReservationService reservations)
        {
            _applicationDbContext = applicationDbContext;
            _work = work;
            _reservations = reservations;
        }

        public StaffWorkspace Workspace { get; private set; }

        // Booking counts for the summary cards: today and later, for this location
        public IReadOnlyDictionary<ReservationStatus, int> Counts { get; private set; } = new Dictionary<ReservationStatus, int>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is not null)
            {
                var today = _reservations.LocalNow().Date;
                var grouped = await BookingsAtLocation(Workspace)
                    .Where(r => r.StartsAt >= today)
                    .GroupBy(r => r.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync(ct);
                Counts = grouped.ToDictionary(g => g.Status, g => g.Count);
            }

            return Page();
        }

        // Server-side DataTables: the query is built here from the DbContext.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                throw new DomainException("The list request is missing.");

            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
            if (workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()), true);

            var today = _reservations.LocalNow().Date;
            IQueryable<dynamic> query = BookingsAtLocation(workspace)
                .Where(r => r.StartsAt >= today)
                .Select(r => new
                {
                    id = r.Id,
                    startsAt = r.StartsAt,
                    guest = r.Customer.FirstName + " " + r.Customer.LastName,
                    countryCode = r.Customer.CountryCode,
                    phone = r.Customer.Phone,
                    requests = r.SpecialRequests,
                    table = r.Table.Label,
                    guests = r.Guests,
                    status = r.Status
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "guest,table");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }

        public Task<IActionResult> OnPostSeatAsync(long reservationId, CancellationToken ct) =>
            ActAsync(reservationId, restaurantId => _reservations.SeatAsync(restaurantId, reservationId, ct), ct);

        public Task<IActionResult> OnPostCompleteAsync(long reservationId, CancellationToken ct) =>
            ActAsync(reservationId, restaurantId => _reservations.CompleteAsync(restaurantId, reservationId, ct), ct);

        public Task<IActionResult> OnPostNoShowAsync(long reservationId, CancellationToken ct) =>
            ActAsync(reservationId, restaurantId => _reservations.MarkNoShowAsync(restaurantId, reservationId, ct), ct);

        // Managers only: a party that asked for confirmation at this location
        public Task<IActionResult> OnPostConfirmPartyAsync(long reservationId, CancellationToken ct) =>
            ManagerActAsync(reservationId, restaurantId => _reservations.ConfirmPartyRequestAsync(restaurantId, reservationId, ct), ct);

        public Task<IActionResult> OnPostDeclinePartyAsync(long reservationId, CancellationToken ct) =>
            ManagerActAsync(reservationId, restaurantId => _reservations.DeclinePartyRequestAsync(restaurantId, reservationId, ct), ct);

        // Bookings whose table is at this location
        private IQueryable<Reservation> BookingsAtLocation(StaffWorkspace workspace)
        {
            var tableIds = _applicationDbContext.Tables.IgnoreQueryFilters()
                .Where(t => t.LocationId == workspace.Current.Id).Select(t => t.Id);
            return _applicationDbContext.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Where(r => r.RestaurantId == workspace.Restaurant.Id && tableIds.Contains(r.TableId));
        }

        // Checks the booking is at this location, runs the action, then answers Ok() for the page script
        private async Task<IActionResult> ActAsync(long reservationId, Func<long, Task> action, CancellationToken ct)
        {
            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct)
                ?? throw new DomainException("You are not assigned to a restaurant. Ask an admin to assign you.");

            await _work.EnsureReservationAtLocationAsync(workspace.Restaurant.Id, workspace.Current.Id, reservationId, ct);
            await action(workspace.Restaurant.Id);
            return Ok();
        }

        // Same check as ActAsync, for changes only a manager may make
        private async Task<IActionResult> ManagerActAsync(long reservationId, Func<long, Task> action, CancellationToken ct)
        {
            if (!User.IsInRole(nameof(UserRole.Manager)))
                throw new DomainException("Only a manager can change this booking.");

            return await ActAsync(reservationId, action, ct);
        }
    }
}
