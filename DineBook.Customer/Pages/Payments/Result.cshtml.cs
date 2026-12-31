using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Web.Admin.Models;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Payments
{
    public class ResultModel : AppPageModel
    {
        private readonly IPaymentService _payments;

        public ResultModel(IPaymentService payments)
        {
            _payments = payments;
        }

        // Cashfree sends the order id as "order_id" in the query string (see PaymentResultQuery)
        public PaymentResultQuery Query { get; private set; } = new();

        // The folder name Payment is also a namespace, so the entity needs an alias here
        public Payment CurrentOrder { get; private set; }

        // The booking this payment belongs to, for the "back to your booking" link
        public string ReservationCode { get; private set; } = string.Empty;

        public string RestaurantSlug { get; private set; } = string.Empty;

        public string LocationSlug { get; private set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync([FromQuery] PaymentResultQuery query, CancellationToken ct)
        {
            Query = query;
            if (string.IsNullOrWhiteSpace(Query.OrderId))
                return NotFound();

            // Confirms with Cashfree and updates the stored status
            CurrentOrder = await _payments.GetOrderStatusAsync(Query.OrderId, ct);
            if (CurrentOrder is null)
                return NotFound();

            var links = await _payments.GetPaymentLinksAsync(CurrentOrder.GatewayOrderId, ct);
            // The booking code opens the booking, so it is shown only to the signed-in account that made the booking
            var isOwner = links?.CustomerId is { } owner && IsAuthenticated && owner == CurrentUserId;
            ReservationCode = isOwner ? links!.ReservationCode : string.Empty;
            RestaurantSlug = isOwner ? links!.RestaurantSlug : string.Empty;
            LocationSlug = isOwner ? links!.LocationSlug : string.Empty;

            switch (CurrentOrder.Status)
            {
                case PaymentStatus.Paid when CurrentOrder.OrderId is null:
                    // A deposit: the booking is confirmed only after the table check (see PaymentService)
                    ToastSuccess("Deposit paid. Check My dining for your booking status.");
                    break;
                case PaymentStatus.Paid:
                    ToastSuccess("Payment successful. Thank you for your order.");

                    // Shown on this page, so the bubbles play now rather than on a later visit
                    TempData["Celebrate"] = "1";
                    break;
                case PaymentStatus.Pending when CurrentOrder.OrderId is null:
                    // Left the payment screen without paying: the table is not booked until the deposit is paid
                    ToastWarning("The payment is still being confirmed. Check the status again in a moment.");
                    break;
                case PaymentStatus.Failed:
                    ToastError(CurrentOrder.OrderId is null
                        ? "Payment cancelled, so your table was not booked."
                        : "Payment cancelled. Your order is still unpaid.");
                    break;
            }

            return Page();
        }

        // Query string sent back by Cashfree after a payment. The gateway names the field order_id.
        public class PaymentResultQuery
        {
            [FromQuery(Name = "order_id")]
            public string OrderId { get; set; }
        }
    }
}
