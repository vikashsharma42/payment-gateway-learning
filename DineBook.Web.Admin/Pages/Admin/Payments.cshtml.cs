using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin
{
    // Monitor of every payment and refund across the platform. The table and the recent list load by AJAX (PaymentsData, RecentData).
    public class PaymentsModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IPlatformMonitorService _monitor;
        private readonly IPaymentService _payments;
        private readonly ILogger<PaymentsModel> _logger;

        public PaymentsModel(ApplicationDbContext db, IPlatformMonitorService monitor, IPaymentService payments, ILogger<PaymentsModel> logger)
        {
            _db = db;
            _monitor = monitor;
            _payments = payments;
            _logger = logger;
        }

        // A refund is offered for a paid payment that took money from the customer and has not been (partly) refunded.
        // An advance settlement (no gateway payment) and a deposit already part-refunded on cancellation are left out.
        public static bool CanRefund(Payment payment) =>
            CanRefund(payment.Status, payment.Amount.Amount, payment.RefundedAmount, payment.PaymentSessionId);

        // The same rule on the stored values, for rows read by the table query
        public static bool CanRefund(PaymentStatus status, decimal amount, decimal refundedAmount, string sessionId) =>
            status == PaymentStatus.Paid
            && amount > 0m
            && refundedAmount == 0m
            && sessionId != "booking-advance";

        // Summary counts for every payment on the platform
        public decimal PaidTotal { get; private set; }

        public int PendingCount { get; private set; }

        public int FailedCount { get; private set; }

        public int RefundedCount { get; private set; }

        // Paid money per day for the last 7 days across ALL payments
        public IReadOnlyList<DailyRevenue> Revenue { get; private set; } = Array.Empty<DailyRevenue>();

        // True when any of the last 7 days has paid money (otherwise the page shows the empty message, not the chart)
        public bool HasRevenue => Revenue.Any(r => r.Amount > 0m);

        // Revenue chart data as JSON for the page script
        public string RevenueChartJson => System.Text.Json.JsonSerializer.Serialize(new
        {
            labels = Revenue.Select(r => r.Day.ToString("dd MMM", System.Globalization.CultureInfo.InvariantCulture)).ToArray(),
            values = Revenue.Select(r => r.Amount).ToArray()
        });

        public async Task OnGetAsync(CancellationToken ct)
        {
            var counts = await _db.Payments.AsNoTracking()
                .GroupBy(p => p.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);
            PendingCount = counts.FirstOrDefault(c => c.Status == PaymentStatus.Pending)?.Count ?? 0;
            FailedCount = counts.FirstOrDefault(c => c.Status == PaymentStatus.Failed)?.Count ?? 0;
            RefundedCount = counts.FirstOrDefault(c => c.Status == PaymentStatus.Refunded)?.Count ?? 0;

            PaidTotal = await _db.Payments.AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Paid)
                .SumAsync(p => p.Amount.Amount, ct);

            Revenue = await _monitor.GetDailyRevenueAsync(7, ct);
        }

        // Payment rows for the table (AJAX, DataTables server side). canRefund is computed by CanRefund above.
        public async Task<IActionResult> OnPostPaymentsDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            IQueryable<dynamic> query = _db.Payments.AsNoTracking()
                .Select(p => new
                {
                    id = p.Id,
                    createdDateTime = p.CreatedDateTime,
                    restaurantName = p.Reservation.Restaurant.Name,
                    orderNo = p.Order.OrderNo,
                    customerEmail = p.Reservation.Customer.Email,
                    amount = p.Amount.Amount,
                    status = p.Status,
                    refundId = p.RefundId,
                    refundedAmount = p.RefundedAmount,
                    paymentSessionId = p.PaymentSessionId,
                    gatewayOrderId = p.GatewayOrderId
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "restaurantName,orderNo,customerEmail");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            var rows = pageRecords.Select(r => (object)new
            {
                r.createdDateTime,
                r.restaurantName,
                r.orderNo,
                r.customerEmail,
                amount = DineBook.Web.Admin.Helpers.Money.Inr(r.amount),
                r.status,
                r.refundId,
                r.gatewayOrderId,
                canRefund = CanRefund(r.status, r.amount, r.refundedAmount, r.paymentSessionId)
            }).ToList();

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, rows), true);
        }

        // The five most recent payments (AJAX, plain list)
        public async Task<IActionResult> OnPostRecentDataAsync(CancellationToken ct)
        {
            var recent = await _monitor.GetRecentPaymentsAsync(5, ct);
            var rows = recent.Select(p => new
            {
                title = DineBook.Web.Admin.Helpers.Money.Inr(p.Amount.Amount),
                detail = (p.Order?.Restaurant?.Name ?? "Booking deposit") + " · " + (p.Order?.OrderNo ?? "Deposit"),
                status = p.Status.ToString(),
                paid = p.Status == PaymentStatus.Paid
            }).ToList();
            return new JsonResult(new { data = rows });
        }

        // Refunds the whole payment through the gateway. Called by AJAX from the page, so it returns JSON for a toastr message.
        // type is success, warning or error; the page reloads the table after any answer.
        public async Task<IActionResult> OnPostRefundAsync(string gatewayOrderId, CancellationToken ct)
        {
            string type;
            string message;
            var ok = true;

            try
            {
                var payment = await _payments.RefundAsync(gatewayOrderId, ct);
                if (payment is null)
                {
                    (type, message, ok) = ("error", "The payment could not be found.", false);
                }
                else if (payment.Status == PaymentStatus.Refunded)
                {
                    (type, message) = ("success", "The payment has been refunded.");
                }
                else
                {
                    (type, message) = ("warning", "The refund has been requested and is pending with Cashfree. Use Retry refund later to check its status.");
                }
            }
            catch (DomainException ex)
            {
                (type, message, ok) = ("error", ex.Message, false);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
            {
                // The gateway was unreachable or rejected the request. The refund id is kept, so a retry is safe.
                _logger.LogWarning(ex, "Admin refund for payment {GatewayOrderId} failed", gatewayOrderId);
                (type, message, ok) = ("error", "Cashfree could not process the refund. Try again shortly.", false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Admin refund for payment {GatewayOrderId} failed", gatewayOrderId);
                (type, message, ok) = ("error", "The refund could not be processed. Check the payment and try again.", false);
            }

            return new JsonResult(new { ok, type, message }) { StatusCode = ok ? 200 : 400 };
        }
    }
}
