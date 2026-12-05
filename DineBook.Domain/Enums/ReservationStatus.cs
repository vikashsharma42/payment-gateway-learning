namespace DineBook.Domain.Enums
{
    public enum ReservationStatus
    {
        Confirmed,
        Seated,
        Completed,
        Cancelled,
        NoShow,
        PendingPayment,

        // A party of 11 or more asked for a booking. Its tables are held, and the manager confirms or declines it.
        AwaitingManagerConfirmation
    }
}
