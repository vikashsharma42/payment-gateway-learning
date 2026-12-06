using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Dtos;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/{locationSlug}/book: booking for signed-in accounts.
    // Visitors who are signed out are sent to sign in, then back to this page.
    [EnableRateLimiting("checkout")]
    public class BookModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly DiningOptions _dining;

        public BookModel(IReservationService reservations, IOptions<DiningOptions> dining)
        {
            _reservations = reservations;
            _dining = dining.Value;
        }

        // Booking limits of the chosen location, saved by its manager (drives the guest stepper and the help text)
        public LocationBookingPolicy Policy { get; private set; }

        // The booking deposit and cancellation charge for the chosen party size, shown on the booking page
        public DepositQuote Deposit => Policy?.DepositFor(Input.Guests) ?? DepositQuote.None;

        public decimal BookingAdvance => Deposit.Advance;

        public decimal CancellationFee => Deposit.CancellationCharge;

        // Restaurant and location from the address
        [BindProperty(SupportsGet = true)]
        public string Slug { get; set; }

        [BindProperty(SupportsGet = true)]
        public string LocationSlug { get; set; }

        // Day, party size, chosen time and requests (see BookingDto)
        [BindProperty(SupportsGet = true)]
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

        private bool IsTeamAccount => IsAuthenticated && CurrentUserRole != UserRole.Customer;

        private IActionResult RedirectTeamAccount()
        {
            ToastWarning("Table booking is for customer accounts.");
            return RedirectAfterSignIn(CurrentUserRole, null, null);
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return Restaurant is null || !Restaurant.IsActive ? NotFoundWithToast(RestaurantNotFoundMessage) : NotFoundWithToast(LocationNotFoundMessage);

            // Booking is for customers. Admin, manager and staff accounts go to their own dashboard.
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
                ToastError("Please check your details and try again.");
                await LoadSlotsAsync(ct);
                return Page();
            }

            try
            {
                var reservation = await _reservations.BookAsync(new BookingRequest(
                    Restaurant.Id,
                    CurrentUserId,
                    Input.StartsAt,
                    Input.Guests,
                    (Input.SpecialRequests ?? string.Empty).Trim(),
                    SelectedLocation.Id),
                    ct);

                // The deposit secures the table, so the customer pays it straight after booking
                if (reservation.IsAwaitingDeposit)
                {
                    ToastSuccess("Your booking is created. Pay the deposit to secure your table.");
                    return RedirectToPage("/Reservations/Deposit", new { slug = Restaurant.Slug, locationSlug = SelectedLocation.Slug, code = reservation.Code });
                }

                // A party of 11 or more is confirmed by the restaurant. Its tables are held until then.
                if (reservation.IsAwaitingManagerConfirmation)
                {
                    ToastSuccess("Your request is sent. The restaurant will confirm your party shortly.");
                    return RedirectToPage("/Reservations/Details", new { slug = Restaurant.Slug, locationSlug = SelectedLocation.Slug, code = reservation.Code });
                }

                ToastSuccess("Your table is booked. See you soon!");

                // Post/Redirect/Get: a refresh does not book again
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

        // Loads the restaurant from its slug and the open location from its slug. False when either is not found.
        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return false;

            SelectedLocation = Restaurant.ActiveLocations
                .FirstOrDefault(l => string.Equals(l.Slug, LocationSlug, StringComparison.OrdinalIgnoreCase));
            if (SelectedLocation is null)
                return false;

            Policy = await _reservations.GetBookingPolicyAsync(Restaurant.Id, SelectedLocation.Id, ct);
            return true;
        }

        private async Task LoadSlotsAsync(CancellationToken ct)
        {
            if (Input.Date is null || Restaurant is null)
                return;

            try
            {
                Slots = await _reservations.GetAvailableSlotsAsync(Restaurant.Id, Input.Date.Value, Input.Guests, SelectedLocation?.Id, ct);
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                Slots = Array.Empty<DateTime>();
            }
        }
    }
}