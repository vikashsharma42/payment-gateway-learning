namespace DineBook.Domain.Enums
{
    // Stored as text. The database CHECK constraint must list the same values.
    public enum PaymentStatus
    {
        Pending,
        Paid,
        Failed,
        Refunded,

        // A deposit is owed back but the gateway refund has not succeeded yet. Shown to the customer and retried by a background job.
        RefundPending
    }
}
