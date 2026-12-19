using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Models;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // Monitor of every payment and refund across the platform, one page at a time
    public class PaymentsModel : AppPageModel
    {
        private readonly IPlatformMonitorService _monitor;
        private readonly IPaymentService _payments;
        private readonly ILogger<PaymentsModel> _logger;

        public PaymentsModel(IPlatformMonitorService monitor, IPaymentService payments, ILogger<PaymentsModel> logger)
        {
            _monitor = monitor;
            _payments = payments;
            _logger = logger;
        }

        // A refund is offered for a paid payment that took money from the customer and has not been (partly) refunded.
        // An advance settlement (no gateway payment) and a deposit already part-refunded on cancellation are left out.
        public static bool CanRefund(Payment payment) =>
            payment.Status == PaymentStatus.Paid
            && payment.Amount.Amount > 0m
            && payment.RefundedAmount == 0m
            && payment.PaymentSessionId != "booking-advance";

        public PagedResult<Payment> Payments { get; private set; }

        // Paid money per day for the last 7 days across ALL payments (not just the current page)
        public IReadOnlyList<DailyRevenue> Revenue { get; private set; } = Array.Empty<DailyRevenue>();

        public async Task<IActionResult> OnGetAsync([FromQuery] PageQuery query, CancellationToken ct)
        {
            Payments = await _monitor.GetPaymentsPageAsync(query.Page, query.PageSize, ct);
            Revenue = await _monitor.GetDailyRevenueAsync(7, ct);
            return Page();
        }

        // Refunds the whole payment through the gateway. The page stays on the same page of the list
        // (pageNumber and pageSize come from hidden form fields).
        public async Task<IActionResult> OnPostRefundAsync(string gatewayOrderId, int pageNumber, int pageSize, CancellationToken ct)
        {
            try
            {
                var payment = await _payments.RefundAsync(gatewayOrderId, ct);
                if (payment is null)
                    ToastError("The payment could not be found.");
                else if (payment.Status == PaymentStatus.Refunded)
                    ToastSuccess("The payment has been refunded.");
                else
                    ToastWarning("The refund has been requested and is pending with Cashfree. Use Retry refund later to check its status.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
            {
                // The gateway was unreachable or rejected the request. The refund id is kept, so a retry is safe.
                _logger.LogWarning(ex, "Admin refund for payment {GatewayOrderId} failed", gatewayOrderId);
                ToastError("Cashfree could not process the refund. Try again shortly.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Admin refund for payment {GatewayOrderId} failed", gatewayOrderId);
                ToastError("The refund could not be processed. Check the payment and try again.");
            }

            // Built by hand: "Page" is also the route value that names a Razor Page, so RedirectToPage would misread it
            var page = Math.Max(1, pageNumber);
            var size = pageSize is >= 1 and <= 100 ? pageSize : 20;
            return LocalRedirect($"{Request.Path}?Page={page}&PageSize={size}");
        }
    }
}
