namespace DineBook.Domain.Helpers
{
    public sealed record ReservationPolicy(
        int MinNoticeMinutes,
        int MaxAdvanceDays,
        int DurationMinutes,
        int SlotMinutes);
}