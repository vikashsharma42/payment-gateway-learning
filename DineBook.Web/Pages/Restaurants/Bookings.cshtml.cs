using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Helpers;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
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
                return NotFound();

            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/Login", new { slug = Slug, ReturnUrl = Request.Path.ToString() });

            await LoadBookingsAsync(ct);
            return Page();
        }

        public async Task<IActionResult> OnPostCancelAsync(string code, CancellationToken ct)
        {
            if (!await LoadAsync(ct))
                return NotFound();

            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/Login", new { slug = Slug, ReturnUrl = Request.Path.ToString() });

            // Only the customer's own booking at this restaurant can be cancelled here
            var booking = await _reservations.FindByCodeAsync(code, ct);
            if (booking is null || booking.ApplicationUserId != UserId || booking.RestaurantId != Restaurant.Id)
                return NotFound();

            try
            {
                // The signed-in customer is the booking owner, so their own phone number is the proof the service asks for
                var profile = await _customers.GetProfileAsync(UserId, ct);
                await _reservations.CancelAsync(booking.Code, profile.Phone, ct);

                // The deposit, less the cancellation fee, goes back to the customer
                var refund = await _payments.RefundCancelledBookingAsync(booking.Code, ct);
                ToastSuccess(refund > 0
                    ? $"Your booking has been cancelled. {Money.Inr(refund)} will be refunded."
                    : "Your booking has been cancelled.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage(new { slug = Slug });
        }

        private async Task<bool> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            return Restaurant is not null && Restaurant.IsActive;
        }

        private async Task LoadBookingsAsync(CancellationToken ct)
        {
            var all = await _customers.GetReservationsAsync(UserId, ct);
            Bookings = all.Where(r => r.RestaurantId == Restaurant.Id).ToList();
        }
    }
}
