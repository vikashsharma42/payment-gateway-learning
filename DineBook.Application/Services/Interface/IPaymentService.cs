using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Payments.Gateway;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    /// <summary>
    /// Payment use cases: bill a booking, create a payment order, check its status, handle the webhook, and refund.
    /// </summary>
    public interface IPaymentService
    {
        /// <summary>
        /// Returns the food orders of a booking that can be paid (not cancelled), with their items and payments.
        /// The signed-in account must own the booking. Throws DomainException when it does not.
        /// </summary>
        Task<IReadOnlyList<Orders>> GetPayableOrdersAsync(long customerId, string reservationCode, CancellationToken ct = default);

        /// <summary>
        /// Creates a gateway order for one food order's server-side total and stores a pending Payment.
        /// The same idempotency key always returns the same order. A pending payment that is still
        /// fresh is reused, so two checkouts for one order cannot both be charged.
        /// Returns null when the food order does not exist.
        /// </summary>
        Task<PaymentOrderResult> CreateOrderAsync(
            long orderId,
            string customerEmail,
            string customerPhone,
            string returnUrl,
            string idempotencyKey,
            CancellationToken ct = default);

        /// <summary>
        /// Confirms the status with the gateway and marks the order paid if needed.
        /// Returns null when the order does not exist.
        /// </summary>
        Task<Payment> GetOrderStatusAsync(string gatewayOrderId, CancellationToken ct = default);

        // Asks Cashfree about the customer's pending deposits, so a paid deposit is recorded when My dining opens
        Task<int> RefreshPendingDepositsAsync(long customerId, CancellationToken ct = default);

        /// <summary>
        /// Verifies the webhook signature and marks the order paid (idempotent).
        /// Returns false when the signature is invalid.
        /// </summary>
        /// <summary>The Cashfree mode ("sandbox" or "production") a gateway order was made in.</summary>
        Task<string> EnvironmentForGatewayOrderAsync(string gatewayOrderId, CancellationToken ct = default);

        Task<bool> HandleWebhookAsync(string rawBody, string timestamp, string signature, CancellationToken ct = default);

        /// <summary>
        /// Marks a pending payment paid and sends the receipt email. Returns true only when the status changed.
        /// </summary>
        Task<bool> MarkPaidAsync(string gatewayOrderId, CancellationToken ct = default);

        /// <summary>
        /// Marks a pending payment paid, storing the transaction id Cashfree sent for this payment (from the webhook).
        /// </summary>
        Task<bool> MarkPaidAsync(string gatewayOrderId, PaidPaymentDetails paid, CancellationToken ct = default);

        /// <summary>
        /// Refunds a paid order in full. Safe to call again: it resumes or re-checks an earlier attempt.
        /// Returns null when the order does not exist.
        /// </summary>
        Task<Payment> RefundAsync(string gatewayOrderId, CancellationToken ct = default);

        /// <summary>
        /// Returns one food order for the signed-in customer, with its items, payments, restaurant and booking.
        /// Returns null when the order is not at this restaurant or does not belong to this customer,
        /// so other people's bills are never revealed.
        /// </summary>
        Task<Orders> GetOrderForCustomerAsync(Guid orderPublicId, string restaurantSlug, long customerId, CancellationToken ct = default);

        /// <summary>
        /// The booking code and restaurant address of a food order, for the "back to your booking" links.
        /// Returns null when the order does not exist.
        /// </summary>
        Task<PaymentBookingLinks> GetBookingLinksAsync(long orderId, CancellationToken ct = default);

        /// <summary>
        /// How much of the booking advance is applied to this food order's bill: the advance still
        /// unused for the booking, capped at the bill. Counts paid, refunded and recent pending payments.
        /// </summary>
        Task<decimal> AdvanceCreditAsync(Orders order, CancellationToken ct = default);

        /// <summary>
        /// True when a cancelled booking still has a deposit refund to send or confirm. Reads the database only; it never calls the gateway.
        /// </summary>
        Task<bool> IsDepositRefundDueAsync(string reservationCode, CancellationToken ct = default);

        /// <summary>
        /// Deposit paid for a booking and not yet refunded: the amount still held. Zero when no deposit is held.
        /// </summary>
        Task<decimal> DepositHeldAsync(long reservationId, CancellationToken ct = default);

        /// <summary>
        /// Creates the gateway order for a booking's deposit and stores a pending deposit payment.
        /// Same key returns the same payment. Throws when the booking is not active or the deposit is paid.
        /// </summary>
        Task<PaymentOrderResult> CreateDepositAsync(
            string reservationCode,
            string customerEmail,
            string customerPhone,
            string returnUrl,
            string idempotencyKey,
            CancellationToken ct = default);

        /// <summary>
        /// Refunds the deposit minus the cancellation fee after a booking is cancelled. Returns the amount
        /// refunded now (0 when nothing is due, food was already paid from it, or the gateway is unavailable).
        /// Safe to call again: a failed refund is retried.
        /// </summary>
        Task<decimal> RefundCancelledBookingAsync(string reservationCode, CancellationToken ct = default);

        /// <summary>The booking code and restaurant address of any payment, for the return page links.</summary>
        Task<PaymentBookingLinks> GetPaymentLinksAsync(string gatewayOrderId, CancellationToken ct = default);

        /// <summary>The customer came back without completing the payment: ends the Cashfree order and frees the unpaid booking. Paid payments are left alone.</summary>
        Task ReleaseIfNotPaidAsync(string gatewayOrderId, CancellationToken ct = default);

        /// <summary>
        /// The consolidated bill of one reservation: every food order's bill (from the Domain's Restaurant.CalculateBill),
        /// less the booking advance that is actually paid, less the online payments already made.
        /// This is the one place that decides the amounts shown to the customer and charged at checkout.
        /// </summary>
        Task<ReservationBill> GetReservationBillAsync(long reservationId, CancellationToken ct = default);

        // Fills in missing transaction ids of a booking's paid food payments from the gateway
        Task RefreshGatewayDetailsAsync(long reservationId, CancellationToken ct = default);

        /// <summary>
        /// The same bills for several reservations, loaded in a fixed number of queries instead of several per reservation.
        /// Use this for a list of bookings. Every requested reservation has an entry (empty bill when it has no orders).
        /// </summary>
        Task<IReadOnlyDictionary<long, ReservationBill>> GetReservationBillsAsync(IReadOnlyCollection<long> reservationIds, CancellationToken ct = default);

        /// <summary>
        /// Marks an order paid from the booking advance alone, when the advance covers the whole order.
        /// No Cashfree transaction is created. Throws DomainException when the advance does not cover the order.
        /// </summary>
        Task SettleFromAdvanceAsync(Guid orderPublicId, long customerId, CancellationToken ct = default);

        /// <summary>
        /// Retries deposits that are owed back but still RefundPending. Returns how many were refunded.
        /// </summary>
        Task<int> RetryPendingRefundsAsync(CancellationToken ct = default);

        /// <summary>
        /// Checks payments that are still pending after three minutes with the gateway. Returns how many were checked.
        /// </summary>
        Task<int> ReconcileStalePendingAsync(CancellationToken ct = default);
    }

    public sealed record PaymentBookingLinks(string ReservationCode, string RestaurantSlug, string LocationSlug, long? CustomerId = null);

    /// <summary>
    /// Totals across the reservation's active food orders.
    /// Remaining = Total - AdvanceApplied - PreviousPayments (never below zero).
    /// </summary>
    public sealed record ReservationBill(
        decimal FoodSubtotal,
        decimal Tax,
        decimal AccessFees,
        decimal Total,
        decimal BookingAdvancePaid,
        decimal AdvanceApplied,
        decimal AdvanceRemaining,
        decimal PreviousPayments,
        decimal Remaining,
        IReadOnlyList<ReservationOrderBill> Orders,
        bool DepositRefunded,
        PaymentFailureReason? DepositFailure,
        int FailedDepositAttempts);

    /// <summary>One food order's share of the reservation bill.</summary>
    public sealed record ReservationOrderBill(
        Guid OrderPublicId,
        long OrderId,
        decimal Subtotal,
        decimal Tax,
        decimal AccessFee,
        decimal Total,
        decimal AdvanceApplied,
        decimal PaidOnline,
        decimal Due,
        bool IsPaid);
}
