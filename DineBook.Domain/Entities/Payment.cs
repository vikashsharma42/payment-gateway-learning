using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Events;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;

namespace DineBook.Domain.Entities
{
    // One gateway payment attempt for one food order. The gateway order id ties it to Cashfree.
    public class Payment : Entity, IAuditableEntity
    {
        // Used by EF Core when loading. Validation runs only in the public constructor.
        private Payment()
        {
        }

        public Payment(
            Orders order,
            Money amount,
            string gatewayOrderId,
            string paymentSessionId,
            string idempotencyKey,
            string customerEmail,
            decimal advanceApplied = 0m)
        {
            DomainValidation<Orders>.Ensure(order).IsNotNull();
            DomainValidation<long>.Ensure(order.Id).IsGreaterThan(0);
            DomainValidation<bool>.Ensure(order.Status != OrderStatus.Cancelled).IsTrue("A cancelled order cannot be paid.");
            DomainValidation<bool>.Ensure(order.IsPaid).IsFalse("This order has already been paid.");

            // The amount is what is still due after the booking advance, see PaymentService.AdvanceCreditAsync.
            // It is zero when the advance covers the whole bill.
            DomainValidation<decimal>.Ensure(amount.Amount).IsGreaterThanOrEqualTo(0m, "Amount cannot be negative.");
            DomainValidation<decimal>.Ensure(advanceApplied).IsGreaterThanOrEqualTo(0m, "Advance cannot be negative.");
            DomainValidation<string>.Ensure(gatewayOrderId).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(idempotencyKey).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(customerEmail).IsNotNullOrWhiteSpace();

            OrderId = order.Id;
            ReservationId = order.ReservationId;
            PublicId = Guid.NewGuid();
            Amount = amount;
            AdvanceApplied = advanceApplied;
            GatewayOrderId = gatewayOrderId.Trim();
            PaymentSessionId = (paymentSessionId ?? string.Empty).Trim();
            IdempotencyKey = idempotencyKey.Trim();
            CustomerEmail = customerEmail.Trim();
            Status = PaymentStatus.Pending;
        }

        // Null for a booking deposit, which is not tied to a food order
        public long? OrderId { get; internal set; }

        // The booking this payment belongs to. Set for food payments and for deposits.
        public long? ReservationId { get; internal set; }

        // Pays one booking's deposit, made when the booking is created. Not tied to a food order.
        public Payment(
            long reservationId,
            Money amount,
            string gatewayOrderId,
            string paymentSessionId,
            string idempotencyKey,
            string customerEmail)
        {
            DomainValidation<long>.Ensure(reservationId).IsGreaterThan(0);
            DomainValidation<decimal>.Ensure(amount.Amount).IsGreaterThan(0);
            DomainValidation<string>.Ensure(gatewayOrderId).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(idempotencyKey).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(customerEmail).IsNotNullOrWhiteSpace();

            ReservationId = reservationId;
            PublicId = Guid.NewGuid();
            Amount = amount;
            GatewayOrderId = gatewayOrderId.Trim();
            PaymentSessionId = (paymentSessionId ?? string.Empty).Trim();
            IdempotencyKey = idempotencyKey.Trim();
            CustomerEmail = customerEmail.Trim();
            Status = PaymentStatus.Pending;
        }

        public Guid PublicId { get; private set; }

        public Money Amount { get; private set; }

        // Part of the booking advance this payment used. Zero when none.
        public decimal AdvanceApplied { get; private set; }

        public string GatewayOrderId { get; private set; }

        public string PaymentSessionId { get; private set; }

        public string IdempotencyKey { get; private set; }

        public string CustomerEmail { get; private set; }

        // Cashfree refund id. Set when a refund is requested, so a retry reuses it.
        public string RefundId { get; private set; }

        public PaymentStatus Status { get; private set; }

        // "sandbox" or "production": the Cashfree account that holds this order. Null for a booking-advance settlement.
        // Status checks, webhooks and refunds use it, so switching the restaurant later does not break them.
        public string GatewayEnvironment { get; private set; }

        // Why the payment failed (null unless Status is Failed) and when it was recorded
        public PaymentFailureReason? FailureReason { get; private set; }

        public DateTimeOffset? FailedDateTime { get; private set; }

        // Cashfree payment id (the transaction id) and payment method (for example upi or credit_card).
        // Set once the gateway confirms the payment. Null for a booking-advance settlement or when not yet known.
        public string TransactionId { get; private set; }

        public string PaymentMethod { get; private set; }

        // When the payment was confirmed as paid
        public DateTimeOffset? PaidDateTime { get; private set; }

        // Money already sent back to the customer (partial refunds, such as a deposit minus the cancellation fee)
        public decimal RefundedAmount { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Orders Order { get; private set; }

        // Returns false when already paid. A failed attempt can still be confirmed paid, because the gateway is the source of truth.
        // This check is per loaded entity only. Two requests that loaded the same pending row would both pass it, so
        // PaymentService.MarkPaidAsync first claims the row with a conditional database update and calls this only
        // when that update succeeded.
        public bool MarkAsPaid()
        {
            if (Status == PaymentStatus.Paid)
                return false;

            DomainValidation<PaymentStatus>.Ensure(Status).IsNotEqualTo(PaymentStatus.Refunded);
            Status = PaymentStatus.Paid;
            PaidDateTime = DateTimeOffset.UtcNow;
            AddDomainEvent(new PaymentPaidEvent(Id, GatewayOrderId, CustomerEmail, Amount.Amount, DateTimeOffset.UtcNow));
            return true;
        }

        // The raw responses from Cashfree, stored as received so nothing the gateway reported is lost.
        // Each column keeps the latest response of its kind.

        // GET /orders/{id}: the order as Cashfree reports it (status, amount, currency, and so on)
        public string GatewayOrderJson { get; private set; }

        // The successful payment attempt (GET /orders/{id}/payments, or the webhook's data.payment)
        public string GatewayPaymentJson { get; private set; }

        // The last webhook body received for this payment, as sent (signed by Cashfree)
        public string GatewayWebhookJson { get; private set; }

        // GET or POST /orders/{id}/refunds: the latest refund response for this payment
        public string GatewayRefundJson { get; private set; }

        // When the last gateway response was stored
        public DateTimeOffset? GatewayUpdatedDateTime { get; private set; }

        public void RecordGatewayOrder(string orderJson)
        {
            if (string.IsNullOrWhiteSpace(orderJson))
                return;

            GatewayOrderJson = orderJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayPayment(string paymentJson)
        {
            if (string.IsNullOrWhiteSpace(paymentJson))
                return;

            GatewayPaymentJson = paymentJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayRefund(string refundJson)
        {
            if (string.IsNullOrWhiteSpace(refundJson))
                return;

            GatewayRefundJson = refundJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayWebhook(string webhookJson, string orderJson, string paymentJson)
        {
            if (string.IsNullOrWhiteSpace(webhookJson))
                return;

            GatewayWebhookJson = webhookJson;
            if (!string.IsNullOrWhiteSpace(orderJson))
                GatewayOrderJson = orderJson;
            if (!string.IsNullOrWhiteSpace(paymentJson))
                GatewayPaymentJson = paymentJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        // Records the gateway's transaction id and payment method. Only for a paid payment. The first value recorded is kept.
        public void RecordGatewayDetails(string transactionId, string paymentMethod)
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsEqualTo(PaymentStatus.Paid, "Only paid payments have a transaction.");

            if (TransactionId is null && !string.IsNullOrWhiteSpace(transactionId))
            {
                DomainValidation<string>.Ensure(transactionId.Trim(), nameof(transactionId)).HasMaxLength(100);
                TransactionId = transactionId.Trim();
            }

            if (PaymentMethod is null && !string.IsNullOrWhiteSpace(paymentMethod))
            {
                DomainValidation<string>.Ensure(paymentMethod.Trim(), nameof(paymentMethod)).HasMaxLength(50);
                PaymentMethod = paymentMethod.Trim();
            }
        }

        // The row was saved before the gateway call (see PaymentService.AttachGatewaySessionAsync). Adds the session once it is known.
        public void AttachSession(string paymentSessionId)
        {
            DomainValidation<bool>.Ensure(Status == PaymentStatus.Pending).IsTrue("Only a pending payment can have a session created.");
            DomainValidation<bool>.Ensure(string.IsNullOrEmpty(PaymentSessionId)).IsTrue("This payment already has a session.");
            DomainValidation<string>.Ensure(paymentSessionId).IsNotNullOrWhiteSpace();
            PaymentSessionId = paymentSessionId.Trim();
        }

        // Set once, before the order is sent to Cashfree
        public void UseGatewayEnvironment(string environment)
        {
            DomainValidation<bool>.Ensure(environment is Restaurant.SandboxEnvironment or Restaurant.ProductionEnvironment)
                .IsTrue("Cashfree environment must be sandbox or production.");
            DomainValidation<bool>.Ensure(GatewayEnvironment is null).IsTrue("This payment already has an environment.");

            GatewayEnvironment = environment;
        }

        // Records the failure and its reason. A paid payment never fails.
        public void MarkAsFailed(PaymentFailureReason reason)
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsNotEqualTo(PaymentStatus.Paid);

            Status = PaymentStatus.Failed;
            FailureReason = reason;
            FailedDateTime = DateTimeOffset.UtcNow;
        }

        // A deposit is owed back. The status stays visible until the gateway refund succeeds, and the retry job picks it up.
        public void MarkRefundPending()
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsEqualTo(PaymentStatus.Paid, "Only paid payments can be refunded.");
            Status = PaymentStatus.RefundPending;
        }

        // Records the refund id before calling the gateway. Only paid payments can be refunded.
        public void RecordRefundRequest(string refundId)
        {
            DomainValidation<string>.Ensure(refundId).IsNotNullOrWhiteSpace();
            DomainValidation<bool>.Ensure(Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending).IsTrue("Only paid payments can be refunded.");
            DomainValidation<bool>.Ensure(RefundId is null || RefundId == refundId).IsTrue("This payment already has a different refund in progress.");

            RefundId = refundId;
        }

        // Called only after the gateway confirms the refund succeeded.
        public bool MarkAsRefunded()
        {
            if (Status == PaymentStatus.Refunded)
                return false;

            DomainValidation<bool>.Ensure(Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending).IsTrue("Only paid payments can be refunded.");

            Status = PaymentStatus.Refunded;
            RefundedAmount = Amount.Amount;
            return true;
        }

        // Records money sent back without refunding the whole payment (the payment stays Paid)
        public void RecordPartialRefund(decimal amount)
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsEqualTo(PaymentStatus.Paid, "Only paid payments can be refunded.");
            DomainValidation<bool>.Ensure(amount > 0m).IsTrue("The refund must be more than zero.");
            DomainValidation<bool>.Ensure(RefundedAmount + amount <= Amount.Amount).IsTrue("The refund is more than the amount paid.");

            RefundedAmount += amount;
        }

        // Used when Cashfree cancels a refund attempt, so a new request can start with a new id.
        public void ClearRefundRequest()
        {
            if (Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending)
                RefundId = null;
        }
    }
}
