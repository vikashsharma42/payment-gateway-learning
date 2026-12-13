using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Events;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;

namespace DineBook.Domain.Entities
{
    public class Payment : AggregateRoot, IAuditableEntity
    {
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

            DomainValidation<decimal>.Ensure(amount.Amount).IsGreaterThanOrEqualTo(0m, "Amount cannot be negative.");
            DomainValidation<decimal>.Ensure(advanceApplied).IsGreaterThanOrEqualTo(0m, "Advance cannot be negative.");
            DomainValidation<string>.Ensure(gatewayOrderId).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(idempotencyKey).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(customerEmail).IsNotNullOrWhiteSpace();

            PublicId = Guid.NewGuid();
            Amount = amount;
            AdvanceApplied = advanceApplied;
            GatewayOrderId = gatewayOrderId.Trim();
            PaymentSessionId = (paymentSessionId ?? string.Empty).Trim();
            IdempotencyKey = idempotencyKey.Trim();
            CustomerEmail = customerEmail.Trim();
            Status = PaymentStatus.Pending;
        }

        public Payment(
            Reservation reservation,
            Money amount,
            string gatewayOrderId,
            string paymentSessionId,
            string idempotencyKey,
            string customerEmail)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();
            DomainValidation<decimal>.Ensure(amount.Amount).IsGreaterThan(0);
            DomainValidation<string>.Ensure(gatewayOrderId).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(idempotencyKey).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(customerEmail).IsNotNullOrWhiteSpace();

            PublicId = Guid.NewGuid();
            Amount = amount;
            GatewayOrderId = gatewayOrderId.Trim();
            PaymentSessionId = (paymentSessionId ?? string.Empty).Trim();
            IdempotencyKey = idempotencyKey.Trim();
            CustomerEmail = customerEmail.Trim();
            Status = PaymentStatus.Pending;
        }

        public long? OrderId { get; private set; }

        public long? ReservationId { get; private set; }

        public Guid PublicId { get; private set; }

        public Money Amount { get; private set; }

        public decimal AdvanceApplied { get; private set; }

        public string GatewayOrderId { get; private set; }

        public string PaymentSessionId { get; private set; }

        public string IdempotencyKey { get; private set; }

        public string CustomerEmail { get; private set; }

        public string RefundId { get; private set; }

        public PaymentStatus Status { get; private set; }

        public string GatewayEnvironment { get; private set; }

        public PaymentFailureReason? FailureReason { get; private set; }

        public DateTimeOffset? FailedDateTime { get; private set; }

        public string TransactionId { get; private set; }

        public string PaymentMethod { get; private set; }

        public DateTimeOffset? PaidDateTime { get; private set; }

        public decimal RefundedAmount { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public string GatewayOrderJson { get; private set; }

        public string GatewayPaymentJson { get; private set; }

        public string GatewayWebhookJson { get; private set; }

        public string GatewayRefundJson { get; private set; }

        public DateTimeOffset? GatewayUpdatedDateTime { get; private set; }

        public virtual Orders Order { get; private set; }

        public bool MarkAsPaid()
        {
            if (Status == PaymentStatus.Paid)
            {
                return false;
            }

            DomainValidation<PaymentStatus>.Ensure(Status).IsNotEqualTo(PaymentStatus.Refunded);

            Status = PaymentStatus.Paid;
            PaidDateTime = DateTimeOffset.UtcNow;
            AddDomainEvent(new PaymentPaidEvent(Id, GatewayOrderId, CustomerEmail, Amount.Amount, DateTimeOffset.UtcNow));
            return true;
        }

        // For a payment that is already Paid in the database (set by a conditional update, see PaymentService.TryClaimPaidAsync).
        // Raises the same event as MarkAsPaid without changing the status again, so the entity is not saved against a stale row version.
        public void RecordPaidEvent() =>
            AddDomainEvent(new PaymentPaidEvent(Id, GatewayOrderId, CustomerEmail, Amount.Amount, DateTimeOffset.UtcNow));

        public void RecordGatewayOrder(string orderJson)
        {
            if (string.IsNullOrWhiteSpace(orderJson))
            {
                return;
            }

            GatewayOrderJson = orderJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayPayment(string paymentJson)
        {
            if (string.IsNullOrWhiteSpace(paymentJson))
            {
                return;
            }

            GatewayPaymentJson = paymentJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayRefund(string refundJson)
        {
            if (string.IsNullOrWhiteSpace(refundJson))
            {
                return;
            }

            GatewayRefundJson = refundJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayWebhook(string webhookJson, string orderJson, string paymentJson)
        {
            if (string.IsNullOrWhiteSpace(webhookJson))
            {
                return;
            }

            GatewayWebhookJson = webhookJson;

            if (!string.IsNullOrWhiteSpace(orderJson))
            {
                GatewayOrderJson = orderJson;
            }

            if (!string.IsNullOrWhiteSpace(paymentJson))
            {
                GatewayPaymentJson = paymentJson;
            }

            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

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

        public void AttachSession(string paymentSessionId)
        {
            DomainValidation<bool>.Ensure(Status == PaymentStatus.Pending).IsTrue("Only a pending payment can have a session created.");
            DomainValidation<bool>.Ensure(string.IsNullOrEmpty(PaymentSessionId)).IsTrue("This payment already has a session.");
            DomainValidation<string>.Ensure(paymentSessionId).IsNotNullOrWhiteSpace();

            PaymentSessionId = paymentSessionId.Trim();
        }

        public void UseGatewayEnvironment(string environment)
        {
            DomainValidation<bool>.Ensure(environment is Restaurant.SandboxEnvironment or Restaurant.ProductionEnvironment)
                .IsTrue("Cashfree environment must be sandbox or production.");
            DomainValidation<bool>.Ensure(GatewayEnvironment is null).IsTrue("This payment already has an environment.");

            GatewayEnvironment = environment;
        }

        public void MarkAsFailed(PaymentFailureReason reason)
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsNotEqualTo(PaymentStatus.Paid);

            Status = PaymentStatus.Failed;
            FailureReason = reason;
            FailedDateTime = DateTimeOffset.UtcNow;
        }

        public void MarkRefundPending()
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsEqualTo(PaymentStatus.Paid, "Only paid payments can be refunded.");

            Status = PaymentStatus.RefundPending;
        }

        public void RecordRefundRequest(string refundId)
        {
            DomainValidation<string>.Ensure(refundId).IsNotNullOrWhiteSpace();
            DomainValidation<bool>.Ensure(Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending).IsTrue("Only paid payments can be refunded.");
            DomainValidation<bool>.Ensure(RefundId is null || RefundId == refundId).IsTrue("This payment already has a different refund in progress.");

            RefundId = refundId;
        }

        public bool MarkAsRefunded()
        {
            if (Status == PaymentStatus.Refunded)
            {
                return false;
            }

            DomainValidation<bool>.Ensure(Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending).IsTrue("Only paid payments can be refunded.");

            Status = PaymentStatus.Refunded;
            RefundedAmount = Amount.Amount;
            return true;
        }

        public void RecordPartialRefund(decimal amount)
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsEqualTo(PaymentStatus.Paid, "Only paid payments can be refunded.");
            DomainValidation<bool>.Ensure(amount > 0m).IsTrue("The refund must be more than zero.");
            DomainValidation<bool>.Ensure(RefundedAmount + amount <= Amount.Amount).IsTrue("The refund is more than the amount paid.");

            RefundedAmount += amount;
        }

        public void ClearRefundRequest()
        {
            if (Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending)
            {
                RefundId = null;
            }
        }
    }
}
