namespace DineBook.Payments.Gateway
{
    public record PaymentOrderResult(string OrderId, string PaymentSessionId, decimal Amount, string Currency);

    // OrderAmount and Currency are Cashfree's order_amount and order_currency. Callers compare them with the stored
    // payment before marking it paid. Null when the gateway did not report them, which callers treat as a mismatch.
    public record PaymentStatusResult(string OrderId, CashfreeOrderStatus Status, decimal? OrderAmount = null, string Currency = null, string RawJson = null)
    {
        public bool IsPaid => Status == CashfreeOrderStatus.Paid;

        // Order ended without a payment: EXPIRED (past order_expiry_time) or TERMINATED (ended by the merchant API).
        // A customer who leaves the payment page keeps the order ACTIVE (the attempt is USER_DROPPED), so it is not detected here.
        public bool IsCancelled => Status is CashfreeOrderStatus.Expired or CashfreeOrderStatus.Terminated;
    }

    // The successful Cashfree payment of an order: its transaction id and method (for example upi)
    // RawJson is the payment object as Cashfree sent it
    public record PaidPaymentDetails(string TransactionId, string PaymentMethod, string RawJson = null);

    // RawJson is the refund object as Cashfree sent it
    public record RefundResult(string RefundId, CashfreeRefundStatus Status, string RawJson = null)
    {
        public bool IsSuccess => Status == CashfreeRefundStatus.Success;
    }

    // Cashfree order_status (GET/PATCH /orders/{id})
    public enum CashfreeOrderStatus
    {
        Unknown,
        Active,
        Paid,
        Expired,
        TerminationRequested,
        Terminated
    }

    // Cashfree payment_status of one attempt (GET /orders/{id}/payments)
    public enum CashfreeAttemptStatus
    {
        Unknown,
        Success,
        Pending,
        NotAttempted,
        Flagged,
        UserDropped,
        Failed,
        Void,
        Cancelled
    }

    // Cashfree refund_status (refunds endpoints)
    public enum CashfreeRefundStatus
    {
        Unknown,
        Pending,
        Success,
        Cancelled
    }

    // Turns Cashfree's status strings into enums once, at the gateway boundary.
    // Anything not listed (or missing) becomes Unknown, so a new Cashfree value never matches an action by accident.
    public static class CashfreeStatus
    {
        public static CashfreeOrderStatus ParseOrderStatus(string value) => value switch
        {
            "ACTIVE" => CashfreeOrderStatus.Active,
            "PAID" => CashfreeOrderStatus.Paid,
            "EXPIRED" => CashfreeOrderStatus.Expired,
            "TERMINATION_REQUESTED" => CashfreeOrderStatus.TerminationRequested,
            "TERMINATED" => CashfreeOrderStatus.Terminated,
            _ => CashfreeOrderStatus.Unknown
        };

        public static CashfreeAttemptStatus ParseAttemptStatus(string value) => value switch
        {
            "SUCCESS" => CashfreeAttemptStatus.Success,
            "PENDING" => CashfreeAttemptStatus.Pending,
            "NOT_ATTEMPTED" => CashfreeAttemptStatus.NotAttempted,
            "FLAGGED" => CashfreeAttemptStatus.Flagged,
            "USER_DROPPED" => CashfreeAttemptStatus.UserDropped,
            "FAILED" => CashfreeAttemptStatus.Failed,
            "VOID" => CashfreeAttemptStatus.Void,
            "CANCELLED" => CashfreeAttemptStatus.Cancelled,
            _ => CashfreeAttemptStatus.Unknown
        };

        public static CashfreeRefundStatus ParseRefundStatus(string value) => value switch
        {
            "PENDING" => CashfreeRefundStatus.Pending,
            "SUCCESS" => CashfreeRefundStatus.Success,
            "CANCELLED" => CashfreeRefundStatus.Cancelled,
            _ => CashfreeRefundStatus.Unknown
        };
    }
}
