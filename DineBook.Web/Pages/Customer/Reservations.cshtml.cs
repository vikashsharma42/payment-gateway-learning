using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;

namespace DineBook.Web.Pages.Customer
{
    // One reservation with its food orders and the consolidated bill
    public sealed record DiningReservation(Reservation Reservation, ReservationBill Bill, string AdvanceStatus);

    // /Customer/Reservations: "My dining". Bookings, their food orders and the bill, on one page.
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

        public IReadOnlyList<DiningReservation> Stays { get; private set; } = Array.Empty<DiningReservation>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var bookings = await _customers.GetReservationsAsync(UserId, ct);

            var stays = new List<DiningReservation>();
            foreach (var booking in bookings)
            {
                var bill = await _payments.GetReservationBillAsync(booking.Id, ct);
                stays.Add(new DiningReservation(booking, bill, AdvanceStatus(booking, bill)));
            }

            Stays = stays;
            return Page();
        }

        // Whether the Cancel button is offered: confirmed and before the cutoff. The domain makes the final check.
        public bool CanCancel(Reservation booking) => booking.CanCustomerChange(_reservations.LocalNow());

        // The restaurant location slug for the links of this booking
        public string LocationSlugFor(Reservation booking) => booking.Restaurant?.LocationSlugFor(booking) ?? string.Empty;

        // The order to pay next: the oldest order that still has an amount due
        public ReservationOrderBill NextPayable(ReservationBill bill) =>
            bill.Orders.FirstOrDefault(o => !o.IsPaid && o.Due > 0m);

        // The bill line of one order (same totals the checkout charges)
        public ReservationOrderBill LineFor(ReservationBill bill, Orders order) =>
            bill.Orders.FirstOrDefault(l => l.OrderPublicId == order.PublicId);

        // Booking advance: paid, refunded (cancelled after the deposit), or not required
        private string AdvanceStatus(Reservation booking, ReservationBill bill)
        {
            if (bill.BookingAdvancePaid > 0m)
                return "Paid";

            if (booking.Status == ReservationStatus.Cancelled)
                return "Refunded";

            return _payments.BookingAdvance > 0m ? "Not paid" : "Not required";
        }

        // Cancels one of the signed-in customer's bookings, then returns any deposit (less the cancellation fee)
        public async Task<IActionResult> OnPostCancelAsync(string code, CancellationToken ct)
        {
            try
            {
                await _reservations.CancelOwnBookingAsync(UserId, code, ct);

                var refund = await _payments.RefundCancelledBookingAsync(code, ct);
                ToastSuccess(refund > 0
                    ? $"Your booking has been cancelled. {DineBook.Web.Helpers.Money.Inr(refund)} will be refunded."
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
