namespace DineBook.Domain.Entities
{
    public sealed record ReservationPolicy(
        int MinNoticeMinutes,
        int MaxAdvanceDays,
        int DurationMinutes,
        int SlotMinutes);
}
