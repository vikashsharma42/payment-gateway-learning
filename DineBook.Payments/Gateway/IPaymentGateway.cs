using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Payments.Gateway
{
    public interface IPaymentGateway
    {
        Task<PaymentOrderResult> CreateOrderAsync(
            decimal amount,
            string customerId,
            string customerEmail,
            string customerPhone,
            string returnUrl,
            string orderId,
            CancellationToken ct = default);

        Task<PaymentStatusResult> GetOrderStatusAsync(string orderId, CancellationToken ct = default);

        // The payment attempts of an order (looked up by its GUID, cf_order_id), as CashfreeAttemptStatus values
        Task<IReadOnlyList<CashfreeAttemptStatus>> GetPaymentAttemptStatusesAsync(string orderId, CancellationToken ct = default);

        // Ends an order so it can no longer be paid (PATCH /orders/{id}). Returns TERMINATED or TERMINATION_REQUESTED.
        Task<PaymentStatusResult> TerminateOrderAsync(string orderId, CancellationToken ct = default);

        // The successful payment of an order, or null when there is none yet
        Task<PaidPaymentDetails> GetPaidPaymentAsync(string orderId, CancellationToken ct = default);

        // Refund ids must be unique per order. Reusing one returns an error, which makes retries safe.
        Task<RefundResult> CreateRefundAsync(
            string orderId,
            string refundId,
            decimal amount,
            string note,
            CancellationToken ct = default);

        Task<RefundResult> GetRefundStatusAsync(string orderId, string refundId, CancellationToken ct = default);

        bool VerifyWebhookSignature(string rawBody, string timestamp, string signature);
    }
}
