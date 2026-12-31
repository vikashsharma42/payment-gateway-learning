using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Models;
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
using DineBook.Domain.Helpers;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Admin.Pages.Restaurants
{
    // /{slug}/{locationSlug}/book: booking for signed-in accounts.
    // Visitors who are signed out are sent to sign in, then back to this page.
    // Confirming a booking that needs a deposit goes straight to Cashfree: the Confirm handler books the table and
    // starts the payment, and the page opens Cashfree's checkout with that session. There is no separate deposit page.
    [EnableRateLimiting("checkout")]
    public class BookModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly ICustomerService _customers;
        private readonly IPaymentService _payments;
        private readonly DiningOptions _dining;
        private readonly SiteOptions _site;
        private readonly IConfiguration _configuration;
        private readonly ILogger<BookModel> _logger;

        public BookModel(
            IReservationService reservations,
            ICustomerService customers,
            IPaymentService payments,
            IOptions<DiningOptions> dining,
            IOptions<SiteOptions> site,
            IConfiguration configuration,
            ILogger<BookModel> logger)
        {
            _reservations = reservations;
            _customers = customers;
            _payments = payments;
            _dining = dining.Value;
            _site = site.Value;
            _configuration = configuration;
            _logger = logger;
        }

        // Booking limits of the chosen location, saved by its manager (drives the guest stepper and the help text)
        public LocationBookingPolicy Policy { get; private set; }

        // The booking deposit and cancellation charge for the chosen party size, shown on the booking page
        public DepositQuote Deposit => Policy?.DepositFor(Input.Guests) ?? DepositQuote.None;

        public decimal BookingAdvance => Deposit.Advance;

        public decimal CancellationFee => Deposit.CancellationCharge;

        // One ID per booking attempt. The form sends it with every submit, so a repeat cannot book twice.
        [BindProperty]
        public string BookingAttemptId { get; set; }

        // Restaurant and location from the address
        [BindProperty(SupportsGet = true)]
        public string Slug { get; set; }

        [BindProperty(SupportsGet = true)]
        public string LocationSlug { get; set; }

        // Day, party size, chosen time and requests (see BookingDto). Posted from the page's forms, never put in the URL.
        [BindProperty]
        public BookingDto Input { get; set; } = new();

        public Restaurant Restaurant { get; private set; }

        // The open location this booking page is for
        public Location SelectedLocation { get; private set; }

        public IReadOnlyList<DateTime> Slots { get; private set; }

        // True only for a customer of this restaurant. Being signed in at another restaurant does not count.
        public bool IsSignedIn { get; private set; }

        public DateOnly Today => DateOnly.FromDateTime(_reservations.LocalNow());

        // The last day a table can be booked (the server enforces the same limit)
        public DateOnly LastBookableDay => Today.AddDays(_dining.MaxAdvanceDays);

        // The booking is made in this account's name
        public string BookingName => CurrentUserName;

        // Where the guest sees the booking and can pay its deposit if the payment did not finish
        private string DetailsUrl(Reservation reservation) =>
            Url.Page("/Reservations/Details", new { slug = Restaurant.Slug, locationSlug = SelectedLocation.Slug, code = reservation.Code });

        private bool IsTeamAccount => IsAuthenticated && CurrentUserRole != UserRole.Customer;

        private IActionResult RedirectTeamAccount()
        {
            ToastWarning("Table bookings are available to customer accounts only.");
            return RedirectAfterSignIn(CurrentUserRole, null, null);
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFoundWithToast(LocationNotFoundMessage);

            // Booking is for customers. Admin, manager and staff accounts go to their own dashboard.
            if (IsTeamAccount)
                return RedirectTeamAccount();

            // A location with no saved booking settings cannot take bookings yet, so the form is not shown
            if (Policy is null)
            {
                ToastWarning("This location is not taking bookings yet.");
                return RedirectToPage("/Restaurants/Location", new { slug = Restaurant.Slug, locationSlug = SelectedLocation.Slug });
            }

            IsSignedIn = IsCustomerOf(Restaurant.Id);
            if (IsSignedIn)
            {
                Input.Date ??= Today;
                await LoadSlotsAsync(ct);
            }

            return Page();
        }

        // Day or party size changed: the form posts the choice, and the slots for it are shown on the same page.
        public async Task<IActionResult> OnPostDayAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFoundWithToast(LocationNotFoundMessage);

            if (IsTeamAccount)
                return RedirectTeamAccount();

            IsSignedIn = IsCustomerOf(Restaurant.Id);
            if (IsSignedIn)
            {
                Input.Date ??= Today;
                await LoadSlotsAsync(ct);
            }

            return Page();
        }

        // Confirm without JavaScript: the booking is made, and a deposit is paid from its My dining page
        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFoundWithToast(LocationNotFoundMessage);

            // Booking is for customers. Admin, manager and staff accounts go to their own dashboard.
            if (IsTeamAccount)
                return RedirectTeamAccount();

            // Booking is for this restaurant's customers. Anyone else is sent to sign in here, then back to this page.
            IsSignedIn = IsCustomerOf(Restaurant.Id);
            if (!IsSignedIn)
                return RedirectToPage("/Restaurants/LocationLogin", new { slug = Slug, locationSlug = LocationSlug, ReturnUrl = Request.Path.ToString() });

            Input.Date ??= Today;

            if (!ModelState.IsValid)
            {
                ToastError("Check your details, then try again.");
                await LoadSlotsAsync(ct);
                return Page();
            }

            try
            {
                var reservation = await _reservations.BookAsync(BookingRequestFor(), ct);

                // Post/Redirect/Get: a refresh does not book again. A deposit is paid from the booking's page.
                if (reservation.IsAwaitingDeposit)
                {
                    ToastSuccess("Your booking is created. Pay the deposit to confirm your table.");
                    return RedirectToPage("/Reservations/Details", new { slug = Restaurant.Slug, locationSlug = SelectedLocation.Slug, code = reservation.Code });
                }

                ToastSuccess("Your table is booked. We look forward to seeing you.");
                return RedirectToPage("/Reservations/Details", new { slug = Restaurant.Slug, locationSlug = SelectedLocation.Slug, code = reservation.Code });
            }
            catch (DomainException ex)
            {
                // Shown next to the time list, so the guest sees which choice failed, and the times are reloaded
                ModelState.AddModelError("Input.StartsAt", ex.Message);
                ToastError(ex.Message);
                await LoadSlotsAsync(ct);
                return Page();
            }
        }

        // Confirm on the review step (JavaScript). Books the table, then starts the deposit payment at Cashfree.
        // Answers with JSON: { sessionId, mode, detailsUrl } to open checkout, or { redirect } when nothing is left to pay.
        public async Task<IActionResult> OnPostConfirmAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return JsonError(RestaurantNotFoundMessage, StatusCodes.Status404NotFound);

            if (IsTeamAccount)
                return JsonError("Table bookings are available to customer accounts only.", StatusCodes.Status403Forbidden);

            IsSignedIn = IsCustomerOf(Restaurant.Id);
            if (!IsSignedIn)
                return JsonError("Please sign in again to book your table.", StatusCodes.Status401Unauthorized);

            Input.Date ??= Today;

            if (!ModelState.IsValid)
                return JsonError("Check your details, then try again.", StatusCodes.Status422UnprocessableEntity);

            Reservation reservation;
            try
            {
                reservation = await _reservations.BookAsync(BookingRequestFor(), ct);
            }
            catch (DomainException ex)
            {
                return JsonError(ex.Message, StatusCodes.Status422UnprocessableEntity);
            }

            var detailsUrl = DetailsUrl(reservation);

            // Nothing to pay: the booking is done
            if (!reservation.IsAwaitingDeposit)
            {
                ToastSuccess("Your table is booked. We look forward to seeing you.");
                return new JsonResult(new { redirect = detailsUrl });
            }

            try
            {
                // The payer is the signed-in account, never typed values. The amount is decided on the server.
                var account = await _customers.FindProfileAsync(CurrentUserId, ct)
                    ?? throw new DomainException("Please sign in again.");

                // After paying the advance, Cashfree returns the guest to this booking, not to My dining
                var returnUrl = $"{_site.PublicBaseUrl.TrimEnd('/')}{DetailsUrl(reservation)}";
                var session = await _payments.CreateDepositAsync(
                    reservation.Code, account.Email, account.Phone, returnUrl, Guid.NewGuid().ToString("N"), ct);

                return new JsonResult(new
                {
                    sessionId = session.PaymentSessionId,
                    mode = await _payments.EnvironmentForGatewayOrderAsync(session.OrderId, ct),
                    detailsUrl
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The table is booked. The guest pays the deposit from its My dining page.
                if (ex is not DomainException)
                    _logger.LogError(ex, "Failed to start deposit payment for booking {Code}", reservation.Code);

                ToastError(ex is DomainException ? ex.Message : "We couldn't start your payment. Pay the deposit from this booking.");
                return new JsonResult(new { redirect = detailsUrl });
            }
        }

        private BookingRequest BookingRequestFor() => new(
            Restaurant.Id,
            CurrentUserId,
            Input.StartsAt,
            Input.Guests,
            (Input.SpecialRequests ?? string.Empty).Trim(),
            SelectedLocation.Id,
            BookingAttemptId);

        private static JsonResult JsonError(string message, int statusCode) =>
            new(new { error = message }) { StatusCode = statusCode };

        // Loads the restaurant from its slug and the open location from its slug. False when either is not found.
        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return false;

            SelectedLocation = Restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active)
                .FirstOrDefault(l => string.Equals(l.Slug, LocationSlug, StringComparison.OrdinalIgnoreCase));
            if (SelectedLocation is null)
                return false;

            // The location and its settings came with the restaurant, so nothing is read again
            Policy = SelectedLocation.TryGetBookingPolicy();
            BookingAttemptId ??= Guid.NewGuid().ToString("N");
            return true;
        }

        private async Task LoadSlotsAsync(CancellationToken ct)
        {
            if (Input.Date is null || Restaurant is null)
                return;

            try
            {
                Slots = await _reservations.GetAvailableSlotsAsync(Restaurant, Input.Date.Value, Input.Guests, SelectedLocation?.Id, ct);
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                Slots = Array.Empty<DateTime>();
            }
        }

        // The booking form and the date picker: day, party size, chosen time and special requests
        public class BookingDto
        {
            // Day to show slots for. Set by the date picker (query string) and kept by the form (hidden field)
            public DateOnly? Date { get; set; }

            // Upper limit of the party sizes the restaurant takes. Parties above the online limit need the restaurant's confirmation.
            [Range(1, int.MaxValue, ErrorMessage = "Please choose at least 1 guest.")]
            public int Guests { get; set; } = 2;

            // Chosen slot. Posted as "yyyy-MM-ddTHH:mm:ss" from the time buttons.
            [Required(ErrorMessage = "Please choose a time.")]
            public DateTime StartsAt { get; set; }

            [StringLength(200)]
            [Display(Name = "Special requests (optional)")]
            public string SpecialRequests { get; set; } = string.Empty;
        }
    }
}