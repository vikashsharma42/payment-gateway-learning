using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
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

namespace DineBook.Web.Admin.Pages.Customer
{
    // One reservation with its food orders and the consolidated bill
    public sealed record DiningReservation(Reservation Reservation, ReservationBill Bill, string AdvanceStatus, decimal BookingAdvance);

    // Display values for one food item. The server formats them; the view only prints them.
    public sealed class ItemView
    {
        public string Name { get; init; } = string.Empty;
        public string Description { get; init; }
        public string Initial { get; init; } = string.Empty;
        public string ImageUrl { get; init; }
        public string Qty { get; init; } = string.Empty;
        public string Unit { get; init; } = string.Empty;
        public string Subtotal { get; init; } = string.Empty;
    }

    // Display values for one food order of a booking
    public sealed class OrderView
    {
        public string OrderId { get; init; } = string.Empty;
        public string CollapseId { get; init; } = string.Empty;
        public string OrderNo { get; init; } = string.Empty;
        public string Created { get; init; } = string.Empty;
        public string ItemCount { get; init; } = string.Empty;
        public string Total { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string StatusClass { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string LabelClass { get; init; } = string.Empty;
        public bool Payable { get; init; }
        public string PayNow { get; init; }
        public string CheckoutUrl { get; init; }
        public bool CoveredByAdvance { get; init; }
        public IReadOnlyList<ItemView> Items { get; init; } = Array.Empty<ItemView>();
    }

    // Display values for one booking card: the booking, its deposit and its bill, all formatted on the server
    public sealed class StayView
    {
        public DiningReservation Stay { get; init; }
        public bool IsUpcoming { get; init; }
        public bool CanCancel { get; init; }
        public bool NeedsDeposit { get; init; }
        public bool CanRetryDeposit { get; init; }
        public bool RetriesExhausted { get; init; }
        public string DepositButton { get; init; } = string.Empty;
        public string DepositBadge { get; init; }
        public string DepositBadgeClass { get; init; } = string.Empty;
        public string Code { get; init; } = string.Empty;
        public string Restaurant { get; init; } = string.Empty;
        public string Month { get; init; } = string.Empty;
        public string Day { get; init; } = string.Empty;
        public string Weekday { get; init; } = string.Empty;
        public string LongDate { get; init; } = string.Empty;
        public string Time { get; init; } = string.Empty;
        public string ModalWhen { get; init; } = string.Empty;
        public string GuestsText { get; init; } = string.Empty;
        public string Table { get; init; } = string.Empty;
        public string StatusText { get; init; } = string.Empty;
        public string StatusClass { get; init; } = string.Empty;
        public bool PastConfirmed { get; init; }
        public string AdvanceNote { get; init; }
        public string DetailsUrl { get; init; } = string.Empty;
        public string DetailsLabel { get; init; } = string.Empty;
        public string SettledLabel { get; init; } = string.Empty;
        public string SettledWidth { get; init; } = string.Empty;
        public bool SettledComplete { get; init; }
        public string BillSubtotal { get; init; } = string.Empty;
        public string BillTax { get; init; } = string.Empty;
        public string BillFees { get; init; } = string.Empty;
        public string BillTotal { get; init; } = string.Empty;
        public string BillAdvance { get; init; } = string.Empty;
        public string BillPrevious { get; init; } = string.Empty;
        public string BillPdfUrl { get; init; }
        public bool AllFoodPaid { get; init; }
        public IReadOnlyList<OrderView> Orders { get; init; } = Array.Empty<OrderView>();
    }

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

        public IReadOnlyList<DiningReservation> Stays { get; private set; } = Array.Empty<DiningReservation>();

        // Booking cards for the page: upcoming soonest first, then the past and cancelled ones
        public IReadOnlyList<StayView> Upcoming { get; private set; } = Array.Empty<StayView>();
        public IReadOnlyList<StayView> Earlier { get; private set; } = Array.Empty<StayView>();
        public int DepositsDue { get; private set; }
        public StayView NextStay { get; private set; }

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

            // The server builds every value the page shows. The view only prints them.
            var views = stays.Select(BuildView).ToList();
            Upcoming = views.Where(v => v.IsUpcoming).OrderBy(v => v.Stay.Reservation.StartsAt).ToList();
            Earlier = views.Where(v => !v.IsUpcoming).ToList();
            DepositsDue = Upcoming.Count(v => v.NeedsDeposit);
            NextStay = Upcoming.FirstOrDefault();
            return Page();
        }

        private static string Inr(decimal amount) => DineBook.Web.Admin.Helpers.Money.Inr(amount);

        // Builds one booking card from its booking and bill (the rules the old view script used, now on the server)
        private StayView BuildView(DiningReservation stay)
        {
            var booking = stay.Reservation;
            var bill = stay.Bill;
            var isUpcoming = IsUpcoming(booking);
            var locationSlug = booking.Table?.Location?.Slug ?? string.Empty;
            var inv = System.Globalization.CultureInfo.InvariantCulture;

            // A failed deposit can be tried again while retries are left (the domain enforces the same limit)
            var retriesLeft = DineBook.Domain.Helpers.ReservationRules.DepositRetriesLeft(bill.FailedDepositAttempts, booking.MaxDepositRetries);
            var hasDeposit = isUpcoming && stay.BookingAdvance > 0m;
            var needsDeposit = hasDeposit && stay.AdvanceStatus == "Not paid";
            var canRetryDeposit = hasDeposit && stay.AdvanceStatus == "Failed" && retriesLeft > 0;
            var canAddFood = isUpcoming && (booking.Status == ReservationStatus.Confirmed || booking.Status == ReservationStatus.Seated);

            var statusText = booking.Status == ReservationStatus.PendingPayment ? "Awaiting deposit"
                : booking.Status == ReservationStatus.AwaitingManagerConfirmation ? "Awaiting confirmation"
                : booking.Status.ToString();

            var settledShare = bill.Total > 0m ? Math.Min(100m, (bill.AdvanceApplied + bill.PreviousPayments) / bill.Total * 100m) : 0m;

            string depositBadge = needsDeposit ? "Deposit due"
                : (stay.AdvanceStatus == "Paid" || stay.AdvanceStatus == "Refunded") ? "Deposit " + stay.AdvanceStatus.ToLowerInvariant()
                : stay.AdvanceStatus == "Failed" ? "Deposit not paid: " + DepositFailureLabel(bill.DepositFailure)
                : null;
            string depositBadgeClass = needsDeposit ? "badge badge-warning"
                : stay.AdvanceStatus == "Failed" ? "badge badge-danger"
                : "badge badge-light border";

            var orders = booking.FoodOrders.OrderBy(o => o.CreatedDateTime)
                .Select(order => BuildOrder(order, bill, booking, locationSlug)).ToList();

            return new StayView
            {
                Stay = stay,
                IsUpcoming = isUpcoming,
                CanCancel = CanCancel(booking),
                NeedsDeposit = needsDeposit,
                CanRetryDeposit = canRetryDeposit,
                RetriesExhausted = hasDeposit && stay.AdvanceStatus == "Failed" && retriesLeft == 0,
                DepositButton = canRetryDeposit ? "Try deposit again (" + retriesLeft + " left)" : "Pay " + Inr(stay.BookingAdvance) + " deposit",
                DepositBadge = depositBadge,
                DepositBadgeClass = depositBadgeClass,
                Code = booking.Code,
                Restaurant = booking.Restaurant.Name,
                Month = booking.StartsAt.ToString("MMM"),
                Day = booking.StartsAt.ToString("dd"),
                Weekday = booking.StartsAt.ToString("ddd"),
                LongDate = booking.StartsAt.ToString("dddd, dd MMMM yyyy"),
                Time = booking.StartsAt.ToString("h:mm tt"),
                ModalWhen = booking.StartsAt.ToString("ddd, dd MMM yyyy") + " at " + booking.StartsAt.ToString("h:mm tt"),
                GuestsText = booking.Guests + " guest" + (booking.Guests == 1 ? "" : "s"),
                Table = booking.Table?.Label ?? "Not yet assigned",
                StatusText = statusText,
                StatusClass = DineBook.Web.Admin.Helpers.StatusBadge.For(booking.Status),
                PastConfirmed = !isUpcoming && booking.Status == ReservationStatus.Confirmed,
                AdvanceNote = bill.BookingAdvancePaid > 0m ? "Advance " + Inr(bill.BookingAdvancePaid) + " paid, " + Inr(bill.AdvanceRemaining) + " credit left" : null,
                DetailsUrl = Url.Page("/Reservations/Details", new { slug = booking.Restaurant.Slug, locationSlug, code = booking.Code }),
                DetailsLabel = canAddFood ? "Add food" : "View details",
                SettledLabel = settledShare.ToString("0", inv),
                SettledWidth = settledShare.ToString(inv),
                SettledComplete = settledShare >= 100m,
                BillSubtotal = Inr(bill.FoodSubtotal),
                BillTax = Inr(bill.Tax),
                BillFees = Inr(bill.AccessFees),
                BillTotal = Inr(bill.Total),
                BillAdvance = "-" + Inr(bill.AdvanceApplied),
                BillPrevious = "-" + Inr(bill.PreviousPayments),
                BillPdfUrl = bill.Orders.Any() ? Url.Page("/Customer/Reservations", "Bill", new { code = booking.Code }) : null,
                AllFoodPaid = bill.Total > 0m && bill.Orders.All(o => o.IsPaid),
                Orders = orders
            };
        }

        // Builds one food order row, with its items, for a booking card
        private OrderView BuildOrder(Orders order, ReservationBill bill, Reservation booking, string locationSlug)
        {
            var line = LineFor(bill, order);
            var label = line is not null && !line.IsPaid && line.AdvanceApplied > 0m && line.Due > 0m
                ? "Partially paid"
                : DineBook.Web.Admin.Helpers.OrderPaymentStatus.Label(order);
            var payable = line is not null && !line.IsPaid && line.Due > 0m;
            var coveredByAdvance = line is not null && !line.IsPaid && line.Due == 0m && line.AdvanceApplied > 0m;

            return new OrderView
            {
                OrderId = order.PublicId.ToString(),
                CollapseId = "order-" + order.PublicId.ToString("N"),
                OrderNo = $"{order.OrderNo}",
                Created = order.CreatedDateTime.LocalDateTime.ToString("dd MMM yyyy, HH:mm"),
                ItemCount = $"{order.Items.Sum(i => i.Quantity)}",
                Total = Inr(line?.Total ?? 0m),
                Status = order.Status.ToString(),
                StatusClass = DineBook.Web.Admin.Helpers.StatusBadge.For(order.Status),
                Label = label,
                LabelClass = DineBook.Web.Admin.Helpers.StatusBadge.For(label),
                Payable = payable,
                PayNow = payable ? Inr(line.Due) : null,
                CheckoutUrl = payable ? Url.Page("/Checkout", "Start", new { slug = booking.Restaurant.Slug, locationSlug, id = order.PublicId }) : null,
                CoveredByAdvance = coveredByAdvance,
                Items = order.Items.Select(item => new ItemView
                {
                    Name = item.MenuItem?.Name ?? string.Empty,
                    Description = item.MenuItem?.Description,
                    Initial = string.IsNullOrEmpty(item.MenuItem?.Name) ? string.Empty : item.MenuItem.Name.Substring(0, 1).ToUpperInvariant(),
                    ImageUrl = string.IsNullOrWhiteSpace(item.MenuItem?.ImageUrl) ? null : DineBook.Web.Admin.Helpers.RealPhotos.Dish(item.MenuItem.ImageUrl),
                    Qty = $"{item.Quantity}",
                    Unit = Inr(item.UnitPrice.Amount),
                    Subtotal = Inr(item.LineTotal().Amount)
                }).ToList()
            };
        }

        // Confirms the payment with Cashfree, then goes on. A paid deposit opens its booking. An unpaid payment ends its
        // Cashfree order and frees an unpaid deposit's booking, and the customer goes back to the booking page.
        private async Task<IActionResult> HandlePaymentReturnAsync(CancellationToken ct)
        {
            // Only the account that made the payment may look at it or end it
            var owner = await _payments.GetPaymentLinksAsync(OrderId, ct);
            if (owner?.CustomerId != CurrentUserId)
                return NotFound();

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
                ToastWarning("Your payment is still being confirmed. This page updates when it is complete.");
                if (isDeposit && hasBooking)
                    return RedirectToPage("/Reservations/Details", new { slug = links.RestaurantSlug, locationSlug = links.LocationSlug, code = links.ReservationCode });

                return RedirectToPage("/Customer/Reservations");
            }

            // Failed or ended. A deposit keeps its booking and the customer stays on it, with the Pay button
            // still there, so the payment can be tried again (a retry starts a new deposit attempt).
            if (isDeposit && hasBooking)
            {
                ToastError("Payment was not completed, so your table is not booked yet. Try the payment again.");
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
            ToastSuccess("This order is covered by your booking advance. No payment is needed.");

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

                return new JsonResult(new { sessionId = session.PaymentSessionId, mode = await _payments.EnvironmentForGatewayOrderAsync(session.OrderId, ct) });
            }
            catch (DomainException ex)
            {
                return JsonError(ex.Message, StatusCodes.Status422UnprocessableEntity);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Log the error, but never the email or phone
                _logger.LogError(ex, "Failed to start deposit payment for booking {Code}", booking.Code);
                return JsonError("We could not start your payment. Try again shortly.", StatusCodes.Status500InternalServerError);
            }
        }

        private static JsonResult JsonError(string message, int statusCode) =>
            new(new { error = message }) { StatusCode = statusCode };

        public async Task<IActionResult> OnPostCancelAsync(string code, CancellationToken ct)
        {
            await _reservations.CancelOwnBookingAsync(CurrentUserId, code, ct);

            var refund = await _payments.RefundCancelledBookingAsync(code, ct);
            ToastSuccess(refund > 0
                ? $"Your booking has been cancelled. {DineBook.Web.Admin.Helpers.Money.Inr(refund)} will be refunded."
                : "Your booking has been cancelled.");

            return RedirectToPage();
        }
    }
}
