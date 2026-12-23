namespace DineBook.Payments.Gateway
{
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
}
