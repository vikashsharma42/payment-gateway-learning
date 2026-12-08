namespace DineBook.Domain.Enums
{
    // What kind of booking this is. Set from the party size (see LocationBookingPolicy.KindFor).
    public enum ReservationKind
    {
        // Up to the online limit (9 guests by default). Booked on one shared table.
        Standard,

        // Kept for existing rows only. New bookings never get this kind (see LocationBookingPolicy.KindFor).
        LargeParty,

        // From the family party minimum (10 guests by default). Booked on one private dining room, never a shared table.
        FamilyParty
    }
}
