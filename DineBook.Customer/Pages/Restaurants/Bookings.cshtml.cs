using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Helpers;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Restaurants
{
    // /{slug}/Bookings: the signed-in customer's table reservations at this restaurant, with cancel
    public class BookingsModel : AppPageModel
    {
        private readonly ICustomerService _customers;
        private readonly IReservationService _reservations;
        private readonly IPaymentService _payments;

        public BookingsModel(ICustomerService customers, IReservationService reservations, IPaymentService payments)
        {
            _customers = customers;
            _reservations = reservations;
            _payments = payments;
        }

        // Restaurant web address from the URL
        [FromRoute]
        public string Slug { get; set; } = string.Empty;

        public Restaurant Restaurant { get; private set; }

        public IReadOnlyList<Reservation> Bookings { get; private set; } = Array.Empty<Reservation>();

        // Customers can cancel until the cutoff before the start time
        public bool CanCancel(Reservation booking) => booking.CanCustomerChange(_reservations.LocalNow());

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return NotFoundWithToast(RestaurantNotFoundMessage);

            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/LocationLogin", new { slug = Slug, ReturnUrl = Request.Path.ToString() });

            await LoadBookingsAsync(ct);
            return Page();
        }

        // The customer's bookings at this restaurant as JSON, for the DataTables table (GET ?handler=BookingsData)
        public async Task<IActionResult> OnGetBookingsDataAsync(CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return NotFound();

            if (!IsCustomerOf(Restaurant.Id))
                return new StatusCodeResult(StatusCodes.Status403Forbidden);

            await LoadBookingsAsync(ct);
            var now = _reservations.LocalNow();

            var rows = Bookings.Select(b => new
            {
                code = b.Code,
                when = b.StartsAt.ToString("ddd, dd MMM yyyy HH:mm"),
                table = b.Table?.Label ?? "-",
                guests = b.Guests,
                status = b.Status.ToString(),
                badge = StatusBadge.For(b.Status),
                canCancel = b.CanCustomerChange(now),
                openUrl = Url.Page("/Reservations/Details", new
                {
                    slug = Slug,
                    locationSlug = b.Table?.Location?.Slug ?? string.Empty,
                    code = b.Code
                })
            }).ToList();

            return new JsonResult(new { data = rows });
        }

        public async Task<IActionResult> OnPostCancelAsync(string code, CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return NotFoundWithToast(RestaurantNotFoundMessage);

            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/LocationLogin", new { slug = Slug, ReturnUrl = Request.Path.ToString() });

            // Only the customer's own booking at this restaurant can be cancelled here
            var booking = await _reservations.FindByCodeAsync(code, ct);
            if (booking is null || booking.ApplicationUserId != CurrentUserId || booking.RestaurantId != Restaurant.Id)
                return NotFound();

            // The signed-in customer owns this booking, so no phone number is asked again
            await _reservations.CancelOwnBookingAsync(CurrentUserId, booking.Code, ct);

            // The deposit, less the cancellation fee, goes back to the customer
            var refund = await _payments.RefundCancelledBookingAsync(booking.Code, ct);
            ToastSuccess(refund > 0
                ? $"Your booking has been cancelled. {Money.Inr(refund)} will be refunded."
                : "Your booking has been cancelled.");

            return RedirectToPage(new { slug = Slug });
        }

        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            return Restaurant is not null && Restaurant.IsActive;
        }

        private async Task LoadBookingsAsync(CancellationToken ct)
        {
            var all = await _customers.GetReservationsAsync(CurrentUserId, ct);
            Bookings = all.Where(r => r.RestaurantId == Restaurant.Id).ToList();
        }
    }
}
