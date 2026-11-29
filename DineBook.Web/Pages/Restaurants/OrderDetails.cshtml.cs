using DineBook.Application.Services.Interface;
using System;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.ValueObjects;
using DineBook.Web.Helpers;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/Orders/{id:guid}: one food order of the signed-in customer, with its items, bill and payment.
    // The order must belong to this restaurant and to the signed-in account (checked in GetOrderForCustomerAsync).
    public class OrderDetailsModel : AppPageModel
    {
        private readonly IPaymentService _payments;

        public OrderDetailsModel(IPaymentService payments)
        {
            _payments = payments;
        }

        [FromRoute]
        public string Slug { get; set; } = string.Empty;

        // The order's public GUID from the URL. A malformed value never reaches this page (route constraint).
        [FromRoute]
        public Guid Id { get; set; }

        public Orders Order { get; private set; }

        public Bill Bill { get; private set; }

        // This order's share of the reservation bill: booking advance applied, online payments, and what is still due
        public ReservationOrderBill Line { get; private set; }

        // Label from OrderPaymentStatus: Paid, Pending, Refunded or Unpaid
        public string PaymentLabel { get; private set; } = string.Empty;

        // The most recent paid payment, or null when nothing is paid yet
        public Payment LatestPaid { get; private set; }

        // The most recent payment attempt of any status, for the gateway reference
        public Payment LatestAttempt { get; private set; }

        public string LocationSlug { get; private set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (User.Identity?.IsAuthenticated != true)
                return RedirectToPage("/Restaurants/Login", new { slug = Slug, ReturnUrl = Request.Path.ToString() });

            Order = await _payments.GetOrderForCustomerAsync(Id, Slug, UserId, ct);
            if (Order is null || !IsCustomerOf(Order.RestaurantId))
                return NotFound();

            var restaurant = Order.Restaurant;
            Bill = Order.BillFor(restaurant);

            var reservationBill = await _payments.GetReservationBillAsync(Order.ReservationId, ct);
            Line = reservationBill.Orders.FirstOrDefault(l => l.OrderPublicId == Id);
            PaymentLabel = OrderPaymentStatus.Label(Order);
            LocationSlug = restaurant.LocationSlugFor(Order.Reservation) ?? string.Empty;

            LatestPaid = Order.Payments
                .Where(p => p.Status == PaymentStatus.Paid)
                .OrderByDescending(p => p.UpdatedDateTime)
                .FirstOrDefault();

            LatestAttempt = Order.Payments
                .OrderByDescending(p => p.CreatedDateTime)
                .FirstOrDefault();

            return Page();
        }
    }
}
