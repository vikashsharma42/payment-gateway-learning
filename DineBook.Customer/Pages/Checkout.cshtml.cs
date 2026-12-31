using PhoneNumbers;
using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.ValueObjects;
using DineBook.Payments.Gateway;
using DineBook.Web.Admin.Models;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages
{
    // Paying a bill needs the signed-in account that owns the booking (checked in LoadOrderAsync)
    [Authorize]
    [EnableRateLimiting("checkout")]
    public class CheckoutModel : AppPageModel
    {
        private const string PendingKey = "PendingPayment";

        private readonly TimeSpan _sessionLifetime;

        private readonly ICustomerService _customers;
        private readonly IPaymentService _payments;
        private readonly IConfiguration _configuration;
        private readonly SiteOptions _site;
        private readonly ILogger<CheckoutModel> _logger;

        public CheckoutModel(
            IPaymentService payments,
            ICustomerService customers,
            IConfiguration configuration,
            IOptions<SiteOptions> site,
            IOptions<DiningOptions> dining,
            ILogger<CheckoutModel> logger)
        {
            _payments = payments;
            _sessionLifetime = TimeSpan.FromMinutes(dining.Value.PaymentSessionMinutes);
            _customers = customers;
            _configuration = configuration;
            _site = site.Value;
            _logger = logger;
        }

        // The restaurant's web address. An order is paid only under its own restaurant.
        [BindProperty(SupportsGet = true)]
        public string Slug { get; set; }

        // The location in the address. The booking's own location is the one that counts (see OnGetAsync).
        [BindProperty(SupportsGet = true)]
        public string LocationSlug { get; set; } = string.Empty;

        // The location of this order's booking, used for links back to the booking
        public string BookingLocationSlug { get; private set; } = string.Empty;

        // Set when the cart sent the guest here after placing an order: the payment starts without another click
        [BindProperty(SupportsGet = true, Name = "autopay")]
        public int AutoPayFlag { get; set; }

        public bool AutoPay => AutoPayFlag == 1;

        // The idempotency key (see CheckoutDto). The payer details come from the account.
        [BindProperty]
        public CheckoutDto Input { get; set; } = new();

        // The food order being paid. Its items, categories and prices are shown as the bill.
        public Orders Order { get; private set; }

        // The signed-in account. Its email and phone are used for the payment, and shown on the form.
        public ApplicationUser Account { get; private set; }

        // The account's phone, formatted by the phone number library for display (for example +91 98765 43210)
        public string AccountPhone
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Account?.Phone))
                    return string.Empty;

                var phoneNumberUtil = PhoneNumberUtil.GetInstance();
                return phoneNumberUtil.Format(phoneNumberUtil.Parse(Account.Phone, "IN"), PhoneNumberFormat.INTERNATIONAL);
            }
        }

        public string ReservationCode { get; private set; } = string.Empty;

        public string RestaurantName { get; private set; } = string.Empty;

        // What the guest pays for this order: food, tax and the access fee. The bill is what the payment is checked against.
        public Bill Bill { get; private set; }

        // The least food per food order for this booking. The food subtotal of this order must reach it.
        public decimal FoodMinimum { get; private set; }

        // True when the food subtotal of this order reaches the booking's minimum (checked by the domain)
        public bool FoodMinimumMet => Order is not null && Order.Reservation.RemainingFoodAmount(Order.Total().Amount) == 0m;

        // The booking advance applied to this order, and what is still due after it
        public decimal Credit { get; private set; }

        public decimal AmountDue { get; private set; }

        // Null when there is no live payment session for this order
        public PendingPayment Pending { get; private set; }

        // "sandbox" or "production": where the live payment session was made
        public string CashfreeMode { get; private set; }

        public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
        {
            if (!await LoadOrderAsync(id, ct))
                return NotFound();

            // The booking's own location decides the address of this order: a wrong location in the URL is corrected
            if (!string.IsNullOrEmpty(BookingLocationSlug)
                && !string.Equals(BookingLocationSlug, LocationSlug, StringComparison.OrdinalIgnoreCase))
                return RedirectToPage(new { slug = Slug, locationSlug = BookingLocationSlug, id });

            if (Order.Status == OrderStatus.Cancelled || Order.IsPaid)
                return RedirectToSettled();

            Pending = ReadPending(Order.Id);
            if (Pending is not null)
                CashfreeMode = await _payments.EnvironmentForGatewayOrderAsync(Pending.OrderId, ct);
            Input.IdempotencyKey = Guid.NewGuid().ToString("N");
            Account = await _customers.FindProfileAsync(CurrentUserId, ct);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken ct)
        {
            if (!await LoadOrderAsync(id, ct))
                return NotFound();

            // Loaded first so the form still shows the account details if the payment fails to start
            Account = await _customers.FindProfileAsync(CurrentUserId, ct);

            if (Order.Status == OrderStatus.Cancelled || Order.IsPaid)
                return RedirectToSettled();

            if (!ModelState.IsValid)
            {
                ToastError("Check your details, then try again.");
                return Page();
            }

            if (string.IsNullOrWhiteSpace(Input.IdempotencyKey))
                Input.IdempotencyKey = Guid.NewGuid().ToString("N");

            try
            {
                var session = await StartOrderPaymentAsync(Input.IdempotencyKey, ct);

                if (session is null)
                    return NotFound();

                // The booking deposit covers the whole bill: nothing to pay, and the payment is already recorded as paid
                if (session.Amount <= 0m)
                    return RedirectToPage("/Customer/Reservations", new { order_id = session.OrderId });

                var pending = new PendingPayment(
                    Order.Id, session.OrderId, session.PaymentSessionId, session.Amount, DateTimeOffset.UtcNow);

                // Post/Redirect/Get: a refresh shows this session instead of creating another payment
                TempData[PendingKey] = JsonSerializer.Serialize(pending);
                return RedirectToPage(new
                {
                    slug = Slug,
                    locationSlug = string.IsNullOrEmpty(BookingLocationSlug) ? LocationSlug : BookingLocationSlug,
                    id,
                    autopay = AutoPay ? (int?)1 : null
                });
            }
            catch (DomainException ex)
            {
                // A refused rule has a message the customer can act on. It shows above the button, and the form keeps its values.
                ModelState.AddModelError(string.Empty, ex.Message);
                return Page();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Log the error, but never the email or phone
                _logger.LogError(ex, "Failed to start payment for order {OrderPublicId}", id);
                ToastError("We could not start your payment. Try again shortly.");
                return Page();
            }
        }

        // "Pay" buttons outside this page (see _PayDepositScript). Answers JSON { sessionId, mode } to open Cashfree's
        // checkout where the customer is, { redirect } when nothing is left to pay, or { error }.
        public async Task<IActionResult> OnPostStartAsync(Guid id, CancellationToken ct)
        {
            if (!await LoadOrderAsync(id, ct))
                return JsonError("We couldn't find that order.", StatusCodes.Status404NotFound);

            if (Order.Status == OrderStatus.Cancelled || Order.IsPaid)
                return JsonError("This order has already been paid or cancelled.", StatusCodes.Status422UnprocessableEntity);

            try
            {
                Account = await _customers.FindProfileAsync(CurrentUserId, ct);
                var session = await StartOrderPaymentAsync(Guid.NewGuid().ToString("N"), ct);
                if (session is null)
                    return JsonError("We couldn't find that order.", StatusCodes.Status404NotFound);

                // The booking deposit covers the whole bill: the payment is already recorded as paid
                if (session.Amount <= 0m)
                    return new JsonResult(new { redirect = Url.Page("/Customer/Reservations", new { order_id = session.OrderId }) });

                return new JsonResult(new { sessionId = session.PaymentSessionId, mode = await _payments.EnvironmentForGatewayOrderAsync(session.OrderId, ct) });
            }
            catch (DomainException ex)
            {
                return JsonError(ex.Message, StatusCodes.Status422UnprocessableEntity);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Failed to start payment for order {OrderPublicId}", id);
                return JsonError("We could not start your payment. Try again shortly.", StatusCodes.Status500InternalServerError);
            }
        }

        private Task<PaymentOrderResult> StartOrderPaymentAsync(string idempotencyKey, CancellationToken ct)
        {
            // Built from configuration, never from the Host header
            var returnUrl = $"{_site.PublicBaseUrl.TrimEnd('/')}/Customer/Reservations";

            // The food subtotal must reach the booking's minimum
            Order.Reservation.EnsureFoodOrderMeetsMinimum(Order.Total().Amount);

            // The payer is the signed-in account, never typed values. The amount is read from the order inside PaymentService.
            var account = Account ?? throw new DomainException("Please sign in again.");

            return _payments.CreateOrderAsync(Order.Id, account.Email, account.Phone, returnUrl, idempotencyKey, ct);
        }

        private static JsonResult JsonError(string message, int statusCode) =>
            new(new { error = message }) { StatusCode = statusCode };

        private PendingPayment ReadPending(long orderId)
        {
            if (TempData.Peek(PendingKey) is not string json)
                return null;

            var pending = JsonSerializer.Deserialize<PendingPayment>(json);
            if (pending is null || pending.FoodOrderId != orderId)
                return null;

            if (DateTimeOffset.UtcNow - pending.CreatedUtc > _sessionLifetime)
                return null;

            return pending;
        }

        private async Task<bool> LoadOrderAsync(Guid id, CancellationToken ct)
        {
            // The service checks that the order belongs to this restaurant and this customer.
            // Anything else comes back as null, which the page shows as "not found".
            Order = await _payments.GetOrderForCustomerAsync(id, Slug, CurrentUserId, ct);
            if (Order is null)
                return false;

            ReservationCode = Order.Reservation?.Code ?? string.Empty;
            BookingLocationSlug = Order.Reservation.Table?.Location?.Slug ?? string.Empty;
            RestaurantName = Order.Restaurant?.Name ?? string.Empty;

            Bill = Order.CalculateBill();
            FoodMinimum = Order.Reservation.MinimumFoodOrder;

            Credit = await _payments.AdvanceCreditAsync(Order, ct);
            AmountDue = Bill.Total.Amount - Credit;
            return true;
        }

        // A paid or cancelled order needs no checkout: show the booking instead
        private RedirectToPageResult RedirectToSettled()
        {
            ToastSuccess("This order has already been paid or cancelled.");
            return string.IsNullOrEmpty(ReservationCode)
                ? RedirectToPage("/Restaurants/Index", new { slug = Slug })
                : RedirectToPage("/Reservations/Details", new { slug = Slug, locationSlug = BookingLocationSlug, code = ReservationCode });
        }

        // The checkout form. The payer's email and phone come from the signed-in account, never from the form.
        public class CheckoutDto
        {
            // One key per checkout form. A double submit or a "back" resubmit sends the same key,
            // so the customer gets the same payment instead of a new one.
            public string IdempotencyKey { get; set; } = string.Empty;
        }
    }

    public sealed record PendingPayment(
        long FoodOrderId,
        string OrderId,
        string SessionId,
        decimal Amount,
        DateTimeOffset CreatedUtc);
}
