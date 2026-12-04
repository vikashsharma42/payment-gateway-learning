namespace DineBook.Payments.Gateway
{
    public record PaymentOrderResult(string OrderId, string PaymentSessionId, decimal Amount, string Currency);

    // OrderAmount and Currency are Cashfree's order_amount and order_currency. Callers compare them with the stored
    // payment before marking it paid. Null when the gateway did not report them, which callers treat as a mismatch.
    public record PaymentStatusResult(string OrderId, string Status, decimal? OrderAmount = null, string Currency = null)
    {
        public bool IsPaid => Status == "PAID";
    }

    // The successful Cashfree payment of an order: its transaction id and method (for example upi)
    public record PaidPaymentDetails(string TransactionId, string PaymentMethod);

    public record RefundResult(string RefundId, string Status)
    {
        public bool IsSuccess => Status == "SUCCESS";
    }
}
