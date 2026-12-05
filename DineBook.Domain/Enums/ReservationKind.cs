namespace DineBook.Domain.Enums
{
    // What kind of booking this is. Set from the party size (see LocationBookingPolicy.KindFor).
    public enum ReservationKind
    {
        // Up to the online limit. Booked straight away on one table.
        Standard,

        // Above the online limit but under a family party. Needs manager confirmation; may use combined tables.
        LargeParty,

        // A large party of 20 or more. Needs manager confirmation; prefers a private dining room, else combined tables.
        FamilyParty
    }
}
