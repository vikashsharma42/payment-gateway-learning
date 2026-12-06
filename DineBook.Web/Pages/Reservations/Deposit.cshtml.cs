using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Dtos;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DineBook.Web.Pages.Reservations
{
    // /{slug}/Reservations/{code}/Deposit: the customer pays the booking deposit that secures the table.
    // Only customers of this restaurant can pay it, and the amount comes from the server, never the form.
    [EnableRateLimiting("checkout")]
    public class DepositModel : AppPageModel
    {
        private const string PendingKey = "PendingDeposit";

        // Cashfree payment sessions expire. Same lifetime as food checkout.
        private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

        private readonly IReservationService _reservations;
        private readonly IPaymentService _payments;
        private readonly ICustomerService _customers;
        private readonly IConfiguration _configuration;
        private readonly SiteOptions _site;
        private readonly ILogger<DepositModel> _logger;

        public DepositModel(
            IReservationService reservations,
            IPaymentService payments,
            ICustomerService customers,
            IConfiguration configuration,
            IOptions<SiteOptions> site,
            ILogger<DepositModel> logger)
        {
            _reservations = reservations;
            _payments = payments;
            _customers = customers;
            _configuration = configuration;
            _site = site.Value;
            _logger = logger;
        }

        [FromRoute]
        public string Slug { get; set; } = string.Empty;

        [FromRoute]
        public string Code { get; set; } = string.Empty;

        [FromRoute]
        public string LocationSlug { get; set; } = string.Empty;

        // The idempotency key (see CheckoutDto)
        [BindProperty]
        public CheckoutDto Input { get; set; } = new();

        // The signed-in account. Its email and phone are used for the deposit, and shown on the form.
        public ApplicationUser Account { get; private set; }

        public Restaurant Restaurant { get; private set; }

        public Reservation Reservation { get; private set; }

        // The deposit and cancellation charge of this booking's location
        public decimal Amount { get; private set; }

        public decimal CancellationFee { get; private set; }

        // What is kept when the booking is cancelled and what comes back
        public decimal Refund => Amount - CancellationFee;

        // Null when there is no live payment session for this deposit
        public PendingDeposit Pending { get; private set; }

        public string CashfreeMode =>
            string.Equals(_configuration["Cashfree:Environment"], "production", StringComparison.OrdinalIgnoreCase)
                ? "production"
                : "sandbox";

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFound();

            // The booking's own location decides its address: a wrong location in the URL is corrected
            var bookingLocation = Restaurant.LocationSlugFor(Reservation);
            if (!string.IsNullOrEmpty(bookingLocation)
                && !string.Equals(bookingLocation, LocationSlug, StringComparison.OrdinalIgnoreCase))
                return RedirectToPage(new { slug = Slug, locationSlug = bookingLocation, code = Code });

            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/LocationLogin", new { slug = Slug, locationSlug = LocationSlug, ReturnUrl = Request.Path.ToString() });

            if (!IsPayable() || await _payments.DepositHeldAsync(Reservation.Id, ct) > 0m)
                return RedirectToPage("/Reservations/Details", new { slug = Slug, locationSlug = LocationSlug, code = Code });

            Pending = ReadPending();
            Input.IdempotencyKey = Guid.NewGuid().ToString("N");
            Account = await _customers.FindProfileAsync(CurrentUserId, ct);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFound();

            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/LocationLogin", new { slug = Slug, locationSlug = LocationSlug, ReturnUrl = Request.Path.ToString() });

            if (!IsPayable())
                return RedirectToPage("/Reservations/Details", new { slug = Slug, locationSlug = LocationSlug, code = Code });

            // Loaded first so the form still shows the account details if the payment fails to start
            Account = await _customers.FindProfileAsync(CurrentUserId, ct);

            if (!ModelState.IsValid)
            {
                ToastError("Please check your details and try again.");
                return Page();
            }

            if (string.IsNullOrWhiteSpace(Input.IdempotencyKey))
                Input.IdempotencyKey = Guid.NewGuid().ToString("N");

            try
            {
                var returnUrl = $"{_site.PublicBaseUrl.TrimEnd('/')}/Customer/Reservations";

                // The payer is the signed-in account, never typed values
                var account = Account ?? throw new DomainException("Please sign in again.");

                var session = await _payments.CreateDepositAsync(
                    Code, account.Email, account.Phone, returnUrl, Input.IdempotencyKey, ct);

                var pending = new PendingDeposit(Reservation.Code, session.OrderId, session.PaymentSessionId, session.Amount, DateTimeOffset.UtcNow);

                // Post/Redirect/Get: a refresh shows this session instead of creating another payment
                TempData[PendingKey] = JsonSerializer.Serialize(pending);
                return RedirectToPage(new { slug = Slug, locationSlug = LocationSlug, code = Code });
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return Page();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Log the error, but never the email or phone
                _logger.LogError(ex, "Failed to start deposit payment for booking {Code}", Code);
                ToastError("We couldn't start your payment. Please try again in a moment.");
                return Page();
            }
        }

        // The restaurant in the address, and a booking that belongs to it
        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return false;

            Reservation = await _reservations.FindByCodeAsync(Code, ct);
            if (Reservation is null || Reservation.RestaurantId != Restaurant.Id)
                return false;

            // A signed-in customer of this restaurant can only open and pay their own booking. Another customer's
            // booking looks the same as a missing one. Visitors are sent to sign in by the callers.
            if (IsCustomerOf(Restaurant.Id) && Reservation.ApplicationUserId != CurrentUserId)
                return false;

            // The deposit and cancellation charge were fixed on this booking when it was made
            Amount = Reservation.DepositAmount;
            CancellationFee = Reservation.CancellationCharge;
            return true;
        }

        // Active bookings with no deposit paid yet. The payment itself is checked again on the server.
        private bool IsPayable() =>
            Reservation.Status != ReservationStatus.Cancelled
            && Reservation.Status != ReservationStatus.NoShow
            && Amount > 0m;

        private PendingDeposit ReadPending()
        {
            if (TempData.Peek(PendingKey) is not string json)
                return null;

            var pending = JsonSerializer.Deserialize<PendingDeposit>(json);
            // A session belongs to one booking: never offer it on another booking's deposit page
            if (pending is null || !string.Equals(pending.BookingCode, Reservation.Code, StringComparison.Ordinal))
                return null;

            return DateTimeOffset.UtcNow - pending.CreatedUtc > SessionLifetime ? null : pending;
        }

    }

    public sealed record PendingDeposit(
        string BookingCode,
        string OrderId,
        string SessionId,
        decimal Amount,
        DateTimeOffset CreatedUtc);
}
