using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Helpers;
using DineBook.Web.Infrastructure;

namespace DineBook.Web.Pages.Customer
{
    [EnableRateLimiting("checkout")]
    public class ReservationsModel : AppPageModel
    {
        private readonly ICustomerService _customers;
        private readonly IReservationService _reservations;
        private readonly IPaymentService _payments;

        public ReservationsModel(ICustomerService customers, IReservationService reservations, IPaymentService payments)
        {
            _customers = customers;
            _reservations = reservations;
            _payments = payments;
        }

        public IReadOnlyList<Reservation> Bookings { get; private set; } = Array.Empty<Reservation>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Bookings = await _customers.GetReservationsAsync(UserId, ct);
            return Page();
        }

        // Whether the Cancel button is offered: confirmed and before the cutoff. The domain makes the final check.
        public bool CanCancel(Reservation booking) => booking.CanCustomerChange(_reservations.LocalNow());

        // Cancels one of the signed-in customer's bookings, then returns any deposit (less the cancellation fee)
        public async Task<IActionResult> OnPostCancelAsync(string code, CancellationToken ct)
        {
            try
            {
                await _reservations.CancelOwnBookingAsync(UserId, code, ct);

                var refund = await _payments.RefundCancelledBookingAsync(code, ct);
                ToastSuccess(refund > 0
                    ? $"Your booking has been cancelled. {Money.Inr(refund)} will be refunded."
                    : "Your booking has been cancelled.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage();
        }
    }
}
