using DineBook.Domain.Entities;
using DineBook.Domain.Helpers;

namespace DineBook.Application.Configuration
{
    /// <summary>
    /// Booking timing rules. Bound from the "Dining" section of appsettings.json. Deposits and limits are per location (LocationSetting).
    /// </summary>
    public sealed class DiningOptions
    {
        public const string SectionName = "Dining";

        // Restaurant local time. Used for "now", notice and advance-booking checks.
        public string TimeZoneId { get; set; } = "Asia/Kolkata";

        public int MinNoticeMinutes { get; set; } = 60;

        public int MaxAdvanceDays { get; set; } = 30;

        public int DefaultDurationMinutes { get; set; } = 90;

        // Time slots are offered every SlotMinutes
        public int SlotMinutes { get; set; } = 30;

        // Booking deposit, cancellation charge, change cutoff, deposit window and deposit retries are per location (LocationSetting).

        // How long a food payment (Cashfree session) may wait before it expires. Deposit sessions follow the booking's deposit window.
        public int PaymentSessionMinutes { get; set; } = 30;

        public ReservationPolicy ToPolicy() => new ReservationPolicy(MinNoticeMinutes, MaxAdvanceDays, DefaultDurationMinutes, SlotMinutes);
    }
}
