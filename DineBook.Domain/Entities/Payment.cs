using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;

namespace DineBook.Domain.Entities
{
    public class Payment : Entity, IAuditableEntity
    {
        private Payment()
        {
        }

        public Payment(
            PaymentPurpose purpose,
            string gatewayOrderId,
            string paymentSessionId,
            string idempotencyKey,
            decimal advanceApplied = 0m)
        {
            DomainValidation<PaymentPurpose>.Ensure(purpose).IsDefinedEnum();
            DomainValidation<decimal>.Ensure(advanceApplied).IsGreaterThanOrEqualTo(0m, "Advance cannot be negative.");
            DomainValidation<string>.Ensure(gatewayOrderId).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(idempotencyKey).IsNotNullOrWhiteSpace();
            Purpose = purpose;
            PublicId = Guid.NewGuid();
            AdvanceApplied = advanceApplied;
            GatewayOrderId = gatewayOrderId.Trim();
            PaymentSessionId = (paymentSessionId ?? string.Empty).Trim();
            IdempotencyKey = idempotencyKey.Trim();
            Status = PaymentStatus.Pending;
        }

        public Payment(
            PaymentPurpose purpose,
            string gatewayOrderId,
            string paymentSessionId,
            string idempotencyKey)
        {
            DomainValidation<PaymentPurpose>.Ensure(purpose).IsDefinedEnum();
            DomainValidation<string>.Ensure(gatewayOrderId).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(idempotencyKey).IsNotNullOrWhiteSpace();

            Purpose = purpose;
            PublicId = Guid.NewGuid();
            GatewayOrderId = gatewayOrderId.Trim();
            PaymentSessionId = (paymentSessionId ?? string.Empty).Trim();
            IdempotencyKey = idempotencyKey.Trim();
            Status = PaymentStatus.Pending;
        }

        public long? OrderId { get; private set; }

        public PaymentPurpose Purpose { get; private set; }

        public long ReservationId { get; private set; }

        public Guid PublicId { get; private set; }

        public Money Amount { get; private set; }

        public decimal AdvanceApplied { get; private set; }

        public string GatewayOrderId { get; private set; }

        public string PaymentSessionId { get; private set; }

        public string IdempotencyKey { get; private set; }

        public string RefundId { get; private set; }

        public PaymentStatus Status { get; private set; }

        public string GatewayEnvironment { get; private set; }

        public PaymentFailureReason? FailureReason { get; private set; }

        public DateTimeOffset? FailedDateTime { get; private set; }

        public string TransactionId { get; private set; }

        public string PaymentMethod { get; private set; }

        public DateTimeOffset? PaidDateTime { get; private set; }

        public decimal RefundedAmount { get; private set; }

        public string GatewayOrderJson { get; private set; }

        public string GatewayPaymentJson { get; private set; }

        public string GatewayWebhookJson { get; private set; }

        public string GatewayRefundJson { get; private set; }

        public DateTimeOffset? GatewayUpdatedDateTime { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Orders Order { get; private set; }

        public virtual Reservation Reservation { get; private set; }


        // Set once the payment is attached to its order or its reservation
        private bool _attached;

        public void RecordGatewayOrder(string orderJson)
        {
            GatewayOrderJson = orderJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayPayment(string paymentJson)
        {
            GatewayPaymentJson = paymentJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayRefund(string refundJson)
        {
            GatewayRefundJson = refundJson;
            GatewayUpdatedDateTime = DateTimeOffset.UtcNow;
        }

        public void RecordGatewayWebhook(string webhookJson, string orderJson, string paymentJson)
        {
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

        public void UpdateAmount(Money amount)
        {
            DomainValidation<Money>.Ensure(amount);
            Amount = amount;
        }

        public void RecordRefundRequest(string refundId)
        {
            DomainValidation<string>.Ensure(refundId).IsNotNullOrWhiteSpace();
            DomainValidation<bool>.Ensure(Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending).IsTrue("Only paid payments can be refunded.");
            DomainValidation<bool>.Ensure(RefundId is null || RefundId == refundId).IsTrue("This payment already has a different refund in progress.");

            RefundId = refundId;
        }

        public void RecordPartialRefund(decimal amount)
        {
            DomainValidation<PaymentStatus>.Ensure(Status).IsEqualTo(PaymentStatus.Paid, "Only paid payments can be refunded.");
            DomainValidation<bool>.Ensure(amount > 0m).IsTrue("The refund must be more than zero.");
            DomainValidation<bool>.Ensure(RefundedAmount + amount <= Amount.Amount).IsTrue("The refund is more than the amount paid.");

            RefundedAmount += amount;
        }

        // The Cashfree environment this payment was made in. It is set once, so refunds and webhooks keep using it.
        public void RecordGatewayEnvironment(string environment)
        {
            DomainValidation<string>.Ensure(environment).IsNotNullOrWhiteSpace().HasMaxLength(20);
            DomainValidation<bool>.Ensure(GatewayEnvironment is null).IsTrue("This payment already has its gateway environment.");

            GatewayEnvironment = environment;
        }

        // A payment belongs to one order (food) or one reservation (deposit), never both and never neither
        public void AttachToOrder()
        {
            DomainValidation<bool>.Ensure(Purpose == PaymentPurpose.FoodOrderPayment).IsTrue("Only a food-order payment can belong to an order.");
            DomainValidation<bool>.Ensure(!_attached).IsTrue("A payment can belong to one order or one reservation only.");
            _attached = true;
        }

        public void AttachToReservation()
        {
            DomainValidation<bool>.Ensure(Purpose == PaymentPurpose.ReservationDeposit).IsTrue("Only a reservation deposit can belong to a reservation.");
            DomainValidation<bool>.Ensure(!_attached).IsTrue("A payment can belong to one order or one reservation only.");
            _attached = true;
        }

        public bool MarkAsPaid()
        {
            if (Status == PaymentStatus.Paid)
            {
                return false;
            }

            DomainValidation<PaymentStatus>.Ensure(Status).IsNotEqualTo(PaymentStatus.Refunded);

            Status = PaymentStatus.Paid;
            PaidDateTime = DateTimeOffset.UtcNow;
            return true;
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

        public void ClearRefundRequest()
        {
            if (Status == PaymentStatus.Paid || Status == PaymentStatus.RefundPending)
            {
                RefundId = null;
            }
        }
    }
}
