using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Web.Dtos;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages
{
    // Paying a bill needs the signed-in account that owns the booking (checked in LoadOrderAsync)
    [Authorize]
    [EnableRateLimiting("checkout")]
    public class CheckoutModel : AppPageModel
    {
        private const string PendingKey = "PendingPayment";

        // Cashfree payment sessions expire. Confirm the lifetime in the Cashfree docs.
        private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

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
            ILogger<CheckoutModel> logger)
        {
            _payments = payments;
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

        // Email, phone and the idempotency key (see CheckoutDto)
        [BindProperty]
        public CheckoutDto Input { get; set; } = new();

        // The food order being paid. Its items, categories and prices are shown as the bill.
        public Orders Order { get; private set; }

        public string ReservationCode { get; private set; } = string.Empty;

        public string RestaurantName { get; private set; } = string.Empty;

        // The booking advance applied to this order, and what is still due after it
        public decimal Credit { get; private set; }

        public decimal AmountDue { get; private set; }

        // Null when there is no live payment session for this order
        public PendingPayment Pending { get; private set; }

        public string CashfreeMode =>
            string.Equals(_configuration["Cashfree:Environment"], "production", StringComparison.OrdinalIgnoreCase)
                ? "production"
                : "sandbox";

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
            Input.IdempotencyKey = Guid.NewGuid().ToString("N");
            await PrefillFromAccountAsync(ct);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken ct)
        {
            if (!await LoadOrderAsync(id, ct))
                return NotFound();

            if (Order.Status == OrderStatus.Cancelled || Order.IsPaid)
                return RedirectToSettled();

            if (!ModelState.IsValid)
            {
                ToastError("Please check your details and try again.");
                return Page();
            }

            if (string.IsNullOrWhiteSpace(Input.IdempotencyKey))
                Input.IdempotencyKey = Guid.NewGuid().ToString("N");

            try
            {
                // Built from configuration, never from the Host header
                var returnUrl = $"{_site.PublicBaseUrl.TrimEnd('/')}/Payment/Result";

                // The amount is read from the order inside PaymentService, never from the form
                var session = await _payments.CreateOrderAsync(
                    Order.Id, Input.Email.Trim(), DineBook.Domain.ValueObjects.PhoneNumbers.Resolve(Input.CountryCode, Input.Phone), returnUrl, Input.IdempotencyKey, ct);

                if (session is null)
                    return NotFound();

                // The booking advance covers the whole bill: nothing to pay, the order is settled
                if (session.Amount <= 0m)
                {
                    ToastSuccess("Your booking advance covers this order. No payment is needed.");
                    return RedirectToPage("/Reservations/Details", new { slug = Slug, locationSlug = BookingLocationSlug, code = ReservationCode });
                }

                var pending = new PendingPayment(
                    Order.Id, session.OrderId, session.PaymentSessionId, session.Amount, DateTimeOffset.UtcNow);

                // Post/Redirect/Get: a refresh shows this session instead of creating another payment
                TempData[PendingKey] = JsonSerializer.Serialize(pending);
                return RedirectToPage(new { slug = Slug, locationSlug = LocationSlug, id });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Log the error, but never the email or phone
                _logger.LogError(ex, "Failed to start payment for order {OrderPublicId}", id);
                ToastError("We couldn't start your payment. Please try again in a moment.");
                return Page();
            }
        }

        private PendingPayment ReadPending(long orderId)
        {
            if (TempData.Peek(PendingKey) is not string json)
                return null;

            var pending = JsonSerializer.Deserialize<PendingPayment>(json);
            if (pending is null || pending.FoodOrderId != orderId)
                return null;

            if (DateTimeOffset.UtcNow - pending.CreatedUtc > SessionLifetime)
                return null;

            return pending;
        }

        private async Task<bool> LoadOrderAsync(Guid id, CancellationToken ct)
        {
            // The service checks that the order belongs to this restaurant and this customer.
            // Anything else comes back as null, which the page shows as "not found".
            Order = await _payments.GetOrderForCustomerAsync(id, Slug, UserId, ct);
            if (Order is null)
                return false;

            ReservationCode = Order.Reservation?.Code ?? string.Empty;
            BookingLocationSlug = Order.Restaurant?.LocationSlugFor(Order.Reservation) ?? string.Empty;
            RestaurantName = Order.Restaurant?.Name ?? string.Empty;

            Credit = await _payments.AdvanceCreditAsync(Order, ct);
            AmountDue = Order.BillFor(Order.Restaurant).Total.Amount - Credit;
            return true;
        }

        // Fills the form from the account, so the customer does not retype details that already match the booking.
        // CreateOrderAsync still checks that the typed email and phone match the account.
        private async Task PrefillFromAccountAsync(CancellationToken ct)
        {
            if (!string.IsNullOrEmpty(Input.Email) && !string.IsNullOrEmpty(Input.Phone))
                return;

            var account = await _customers.FindProfileAsync(UserId, ct);
            if (account is null)
                return;

            if (string.IsNullOrEmpty(Input.Email))
                Input.Email = account.Email;

            if (string.IsNullOrEmpty(Input.Phone))
            {
                Input.CountryCode = account.CountryCode;
                Input.Phone = DineBook.Domain.ValueObjects.PhoneNumbers.National(account.CountryCode, account.Phone);
            }
        }

        // A paid or cancelled order needs no checkout: show the booking instead
        private RedirectToPageResult RedirectToSettled()
        {
            ToastSuccess("This order has already been paid or cancelled.");
            return string.IsNullOrEmpty(ReservationCode)
                ? RedirectToPage("/Restaurants/Index", new { slug = Slug })
                : RedirectToPage("/Reservations/Details", new { slug = Slug, locationSlug = BookingLocationSlug, code = ReservationCode });
        }
    }

    public sealed record PendingPayment(
        long FoodOrderId,
        string OrderId,
        string SessionId,
        decimal Amount,
        DateTimeOffset CreatedUtc);
}
