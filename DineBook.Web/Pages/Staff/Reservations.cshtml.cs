using DineBook.Application.Paging;
using DineBook.Web.Models;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff
{
    // Today's and upcoming bookings at the staff member's current location
    [Authorize(Roles = "Staff,Manager")]
    public class ReservationsModel : AppPageModel
    {
        private readonly IStaffLocationService _staffLocations;
        private readonly IStaffWorkService _work;
        private readonly IReservationService _reservations;

        public ReservationsModel(IStaffLocationService staffLocations, IStaffWorkService work, IReservationService reservations)
        {
            _staffLocations = staffLocations;
            _work = work;
            _reservations = reservations;
        }

        public StaffWorkspace Workspace { get; private set; }

        // Page number and size from the query string. Action redirects keep them.
        [BindProperty(SupportsGet = true)]
        public PageQuery Query { get; set; } = new();

        public PagedResult<Reservation> Bookings { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Workspace = await _staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct);
            if (Workspace is not null)
            {
                var today = _reservations.LocalNow().Date;
                Bookings = await _work.GetReservationsPageAsync(Workspace.Restaurant.Id, Workspace.Current.Id, today, Query.Page, Query.PageSize, ct);
            }

            return Page();
        }

        public Task<IActionResult> OnPostSeatAsync(long reservationId, CancellationToken ct) =>
            ActAsync(reservationId, restaurantId => _reservations.SeatAsync(restaurantId, reservationId, ct), "Guests are seated.", ct);

        public Task<IActionResult> OnPostCompleteAsync(long reservationId, CancellationToken ct) =>
            ActAsync(reservationId, restaurantId => _reservations.CompleteAsync(restaurantId, reservationId, ct), "Booking completed. The table is free.", ct);

        public Task<IActionResult> OnPostNoShowAsync(long reservationId, CancellationToken ct) =>
            ActAsync(reservationId, restaurantId => _reservations.MarkNoShowAsync(restaurantId, reservationId, ct), "Marked as no-show.", ct);

        // Managers only: a party that asked for confirmation at this location
        public Task<IActionResult> OnPostConfirmPartyAsync(long reservationId, CancellationToken ct) =>
            ManagerActAsync(reservationId, restaurantId => _reservations.ConfirmPartyRequestAsync(restaurantId, reservationId, ct), "Party confirmed. The guest has been emailed.", ct);

        public Task<IActionResult> OnPostDeclinePartyAsync(long reservationId, CancellationToken ct) =>
            ManagerActAsync(reservationId, restaurantId => _reservations.DeclinePartyRequestAsync(restaurantId, reservationId, ct), "Party declined. Its tables are released.", ct);

        // Checks the booking is at this location, runs the action, then shows the result
        private async Task<IActionResult> ActAsync(long reservationId, Func<long, Task> action, string success, CancellationToken ct)
        {
            var workspace = await _staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct)
                ?? throw new DomainException("You are not assigned to a restaurant. Ask an admin to assign you.");

            await _work.EnsureReservationAtLocationAsync(workspace.Restaurant.Id, workspace.Current.Id, reservationId, ct);
            await action(workspace.Restaurant.Id);
            ToastSuccess(success);

            return RedirectToPage(new { Query.Page, Query.PageSize });
        }

        // Same check as ActAsync, for changes only a manager may make
        private async Task<IActionResult> ManagerActAsync(long reservationId, Func<long, Task> action, string success, CancellationToken ct)
        {
            if (!User.IsInRole(nameof(DineBook.Domain.Enums.UserRole.Manager)))
                return Forbid();

            return await ActAsync(reservationId, action, success, ct);
        }
    }
}
