namespace DineBook.Domain.Enums
{
    // Why a payment attempt ended without money taken. Stored on the payment when it fails.
    public enum PaymentFailureReason
    {
        // Cashfree reported the attempt as failed, void or flagged (bank or card declined it)
        Declined,

        // The customer left the payment page (Cashfree marked the attempt USER_DROPPED)
        Abandoned,

        // Cashfree could not be reached or returned an error while the order was being closed
        GatewayError,

        // The payment was cancelled or expired at the gateway, or the order was closed by the system
        Cancelled
    }
}
