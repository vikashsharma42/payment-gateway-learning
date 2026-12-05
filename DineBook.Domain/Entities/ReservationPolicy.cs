namespace DineBook.Domain.Entities
{
    // Booking timing rules. The application layer builds this from the "Dining" configuration section.
    // Party sizes are fixed in ReservationRules.
    public sealed record ReservationPolicy(
        int MinNoticeMinutes,
        int MaxAdvanceDays,
        int DurationMinutes,
        int SlotMinutes);
}
