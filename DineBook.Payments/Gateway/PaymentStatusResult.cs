namespace DineBook.Payments.Gateway
{
    // OrderAmount and Currency are Cashfree's order_amount and order_currency. Callers compare them with the stored
    // payment before marking it paid. Null when the gateway did not report them, which callers treat as a mismatch.
    public record PaymentStatusResult(string OrderId, CashfreeOrderStatus Status, decimal? OrderAmount = null, string Currency = null, string RawJson = null)
    {
        public bool IsPaid => Status == CashfreeOrderStatus.Paid;

        // Order ended without a payment: EXPIRED (past order_expiry_time) or TERMINATED (ended by the merchant API).
        // A customer who leaves the payment page keeps the order ACTIVE (the attempt is USER_DROPPED), so it is not detected here.
        public bool IsCancelled => Status is CashfreeOrderStatus.Expired or CashfreeOrderStatus.Terminated;
    }
}
