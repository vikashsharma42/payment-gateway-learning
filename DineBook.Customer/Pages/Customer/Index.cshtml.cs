using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Web.Admin.Infrastructure;

namespace DineBook.Web.Admin.Pages.Customer
{
    // /Customer: the customer home. Shows the next visit, how many visits are still to come, and quick links.
    public class IndexModel : AppPageModel
    {
        private readonly ICustomerService _customers;
        private readonly IReservationService _reservations;

        public IndexModel(ICustomerService customers, IReservationService reservations)
        {
            _customers = customers;
            _reservations = reservations;
        }

        public string Name { get; private set; } = string.Empty;
        public int UpcomingCount { get; private set; }
        public int TotalVisits { get; private set; }
        public int SeatedOrCompletedCount { get; private set; }
        public Reservation NextVisit { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var bookings = await _customers.GetReservationsAsync(CurrentUserId, ct);
            var now = _reservations.LocalNow();

            // Same rule as My dining: still to come or in progress, and not yet over
            var upcoming = bookings
                .Where(b => (b.Status == ReservationStatus.Confirmed || b.Status == ReservationStatus.Seated
                             || b.Status == ReservationStatus.PendingPayment || b.Status == ReservationStatus.AwaitingManagerConfirmation)
                            && b.EndsAt > now)
                .OrderBy(b => b.StartsAt)
                .ToList();

            Name = CurrentUser.DisplayName(User);
            UpcomingCount = upcoming.Count;
            TotalVisits = bookings.Count;
            SeatedOrCompletedCount = bookings.Count(b => b.Status == ReservationStatus.Completed);
            NextVisit = upcoming.FirstOrDefault();
            return Page();
        }
    }
}
