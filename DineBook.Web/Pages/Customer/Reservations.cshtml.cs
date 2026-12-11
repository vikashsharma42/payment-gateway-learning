using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Customer
{
    // One reservation with its food orders and the consolidated bill
    public sealed record DiningReservation(Reservation Reservation, ReservationBill Bill, string AdvanceStatus, decimal BookingAdvance);

    // /Customer/Reservations: "My dining". Bookings, their food orders and the bill, on one page.
    [EnableRateLimiting("checkout")]
    public class ReservationsModel : AppPageModel
    {
        private readonly ICustomerService _customers;
        private readonly IReservationService _reservations;
        private readonly IPaymentService _payments;
        private readonly IBillPdfService _bills;
        private readonly SiteOptions _site;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ReservationsModel> _logger;

        public ReservationsModel(
            ICustomerService customers,
            IReservationService reservations,
            IPaymentService payments,
            IBillPdfService bills,
            IOptions<SiteOptions> site,
            IConfiguration configuration,
            ILogger<ReservationsModel> logger)
        {
            _customers = customers;
            _reservations = reservations;
            _payments = payments;
            _bills = bills;
            _site = site.Value;
            _configuration = configuration;
            _logger = logger;
        }

        // "sandbox" or "production": the Cashfree SDK mode used to open checkout from this page
        public string CashfreeMode =>
            string.Equals(_configuration["Cashfree:Environment"], "production", StringComparison.OrdinalIgnoreCase)
                ? "production"
                : "sandbox";

        public IReadOnlyList<DiningReservation> Stays { get; private set; } = Array.Empty<DiningReservation>();

        // Cashfree returns the customer here with ?order_id=... (see Deposit and Checkout). Only then is this a payment return.
        [BindProperty(SupportsGet = true, Name = "order_id")]
        public string OrderId { get; set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!string.IsNullOrWhiteSpace(OrderId))
                return await HandlePaymentReturnAsync(ct);

            // Records any deposit Cashfree has paid before the bookings are listed
            await _payments.RefreshPendingDepositsAsync(CurrentUserId, ct);

            var bookings = await _customers.GetReservationsAsync(CurrentUserId, ct);

            // All bills in one batch. Calling the bill once per booking cost several queries for each booking.
            var bills = await _payments.GetReservationBillsAsync(bookings.Select(b => b.Id).ToList(), ct);

            // Each booking keeps the deposit it was made with
            var stays = new List<DiningReservation>();
            foreach (var booking in bookings)
            {
                var bill = bills[booking.Id];
                var advance = booking.DepositAmount;
                stays.Add(new DiningReservation(booking, bill, AdvanceStatus(booking, bill, advance), advance));
            }

            Stays = stays;
            return Page();
        }

        // Confirms the payment with Cashfree, then goes on. A paid deposit opens its booking. An unpaid payment ends its
        // Cashfree order and frees an unpaid deposit's booking, and the customer goes back to the booking page.
        private async Task<IActionResult> HandlePaymentReturnAsync(CancellationToken ct)
        {
            var payment = await _payments.GetOrderStatusAsync(OrderId, ct);
            if (payment is null)
                return NotFound();

            var links = await _payments.GetPaymentLinksAsync(payment.GatewayOrderId, ct);
            var isDeposit = payment.OrderId is null;
            var hasBooking = !string.IsNullOrEmpty(links?.RestaurantSlug);

            if (payment.Status == PaymentStatus.Paid)
            {
                if (isDeposit && hasBooking)
                {
                    ToastSuccess("Deposit paid. Check My dining for your booking status.");
                    return RedirectToPage("/Reservations/Details", new { slug = links.RestaurantSlug, locationSlug = links.LocationSlug, code = links.ReservationCode });
                }

                // Shown on the next page, so the bubbles play there
                ToastSuccess("Payment successful. Thank you for your order.");
                TempData["Celebrate"] = "1";
                return RedirectToPage("/Customer/Reservations");
            }

            // Still being confirmed (for example a bank that has not answered): nothing is ended. The webhook or the next status check decides.
            if (payment.Status == PaymentStatus.Pending)
            {
                ToastWarning("Your payment is still being confirmed. This page updates when it is done.");
                if (isDeposit && hasBooking)
                    return RedirectToPage("/Reservations/Details", new { slug = links.RestaurantSlug, locationSlug = links.LocationSlug, code = links.ReservationCode });

                return RedirectToPage("/Customer/Reservations");
            }

            // Failed or ended. A deposit keeps its booking and the customer stays on it, with the Pay button
            // still there, so the payment can be tried again (a retry starts a new deposit attempt).
            if (isDeposit && hasBooking)
            {
                ToastError("Payment was not completed, so your table is not booked yet. Please try the payment again.");
                return RedirectToPage("/Reservations/Details", new { slug = links.RestaurantSlug, locationSlug = links.LocationSlug, code = links.ReservationCode });
            }

            await _payments.ReleaseIfNotPaidAsync(payment.GatewayOrderId, ct);
            ToastError("Payment was not completed. Your order is still unpaid.");
            return RedirectToPage("/Customer/Reservations");
        }

        // Whether the Cancel button is offered: confirmed and before the cutoff, or still awaiting its deposit. The domain makes the final check.
        public bool CanCancel(Reservation booking) => booking.CanCustomerCancel(_reservations.LocalNow());

        // Still to come or in progress: confirmed, seated, or awaiting the deposit or the restaurant's confirmation, and not yet over
        public bool IsUpcoming(Reservation booking) =>
            (booking.Status == ReservationStatus.Confirmed || booking.Status == ReservationStatus.Seated
                || booking.Status == ReservationStatus.PendingPayment || booking.Status == ReservationStatus.AwaitingManagerConfirmation)
            && booking.EndsAt > _reservations.LocalNow();

        // The restaurant location slug for the links of this booking
        public string LocationSlugFor(Reservation booking) => booking.Restaurant?.LocationSlugFor(booking) ?? string.Empty;

        // The bill line of one order (same totals the checkout charges)
        public ReservationOrderBill LineFor(ReservationBill bill, Orders order) =>
            bill.Orders.FirstOrDefault(l => l.OrderPublicId == order.PublicId);

        // Booking advance: paid, refunded (cancelled after the deposit was paid), failed (the deposit payment ended
        // without money taken, see DepositFailureLabel), not paid, or not required
        private static string AdvanceStatus(Reservation booking, ReservationBill bill, decimal bookingAdvance)
        {
            if (bill.BookingAdvancePaid > 0m)
                return "Paid";

            if (bill.DepositRefunded)
                return "Refunded";

            if (bill.DepositFailure is not null)
                return "Failed";

            return bookingAdvance > 0m ? "Not paid" : "Not required";
        }

        // Customer-facing reason for a deposit that was not paid
        public static string DepositFailureLabel(PaymentFailureReason? reason) => reason switch
        {
            PaymentFailureReason.Declined => "declined by the bank or card",
            PaymentFailureReason.Abandoned => "payment page was closed",
            PaymentFailureReason.GatewayError => "network or gateway error, no money taken",
            PaymentFailureReason.Cancelled => "payment was cancelled",
            _ => "payment was not completed"
        };

        // Marks an order paid from the booking advance alone, when the advance covers all of it (no Cashfree payment)
        public async Task<IActionResult> OnPostSettleAdvanceAsync(Guid orderId, CancellationToken ct)
        {
            await _payments.SettleFromAdvanceAsync(orderId, CurrentUserId, ct);
            ToastSuccess("This order is covered by your booking advance. No payment needed.");

            return RedirectToPage();
        }

        // Cancels one of the signed-in customer's bookings, then returns any deposit (less the cancellation fee)
        // Downloads the PDF bill of one of the signed-in customer's own bookings. The service checks ownership.
        public async Task<IActionResult> OnGetBillAsync(string code, CancellationToken ct)
        {
            var bill = await _bills.GenerateReservationBillAsync(CurrentUserId, code, ct);
            if (bill is null)
                return NotFound();

            return File(bill.Content, "application/pdf", bill.FileName);
        }

        // Starts the deposit payment of one of the signed-in customer's own bookings. Answers JSON { sessionId, mode }
        // for this page to open Cashfree's checkout, or { error } when no deposit can be paid.
        public async Task<IActionResult> OnPostPayDepositAsync(string code, CancellationToken ct)
        {
            var booking = await _reservations.FindByCodeAsync(code, ct);
            if (booking is null || booking.ApplicationUserId != CurrentUserId)
                return JsonError("We couldn't find that booking.", StatusCodes.Status404NotFound);

            if (booking.Status == ReservationStatus.Cancelled || booking.Status == ReservationStatus.NoShow || booking.DepositAmount <= 0m)
                return JsonError("This booking has no deposit to pay.", StatusCodes.Status422UnprocessableEntity);

            if (await _payments.DepositHeldAsync(booking.Id, ct) > 0m)
                return JsonError("This deposit is already paid.", StatusCodes.Status422UnprocessableEntity);

            try
            {
                // The payer is the signed-in account, never typed values. The amount is decided on the server.
                var account = await _customers.FindProfileAsync(CurrentUserId, ct)
                    ?? throw new DomainException("Please sign in again.");

                var returnUrl = $"{_site.PublicBaseUrl.TrimEnd('/')}/Customer/Reservations";
                var session = await _payments.CreateDepositAsync(
                    booking.Code, account.Email, account.Phone, returnUrl, Guid.NewGuid().ToString("N"), ct);

                return new JsonResult(new { sessionId = session.PaymentSessionId, mode = CashfreeMode });
            }
            catch (DomainException ex)
            {
                return JsonError(ex.Message, StatusCodes.Status422UnprocessableEntity);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Log the error, but never the email or phone
                _logger.LogError(ex, "Failed to start deposit payment for booking {Code}", booking.Code);
                return JsonError("We couldn't start your payment. Please try again in a moment.", StatusCodes.Status500InternalServerError);
            }
        }

        private static JsonResult JsonError(string message, int statusCode) =>
            new(new { error = message }) { StatusCode = statusCode };

        public async Task<IActionResult> OnPostCancelAsync(string code, CancellationToken ct)
        {
            await _reservations.CancelOwnBookingAsync(CurrentUserId, code, ct);

            var refund = await _payments.RefundCancelledBookingAsync(code, ct);
            ToastSuccess(refund > 0
                ? $"Your booking has been cancelled. {DineBook.Web.Helpers.Money.Inr(refund)} will be refunded."
                : "Your booking has been cancelled.");

            return RedirectToPage();
        }
    }
}
