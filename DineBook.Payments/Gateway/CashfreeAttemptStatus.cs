namespace DineBook.Payments.Gateway
{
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
}
