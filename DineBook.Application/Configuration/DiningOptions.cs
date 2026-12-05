using DineBook.Domain.Entities;

namespace DineBook.Application.Configuration
{
    /// <summary>
    /// Booking rules. Bound from the "Dining" section of appsettings.json.
    /// </summary>
    public sealed class DiningOptions
    {
        public const string SectionName = "Dining";

        // Restaurant local time. Used for "now", notice and advance-booking checks.
        public string TimeZoneId { get; set; } = "Asia/Kolkata";

        // Largest party a guest books straight away online. Larger parties need the restaurant's confirmation.
        public int MaxGuestsPerBooking { get; set; } = 10;

        // Largest party the restaurant takes at all (large parties and family parties need confirmation)
        public int MaxPartyGuests { get; set; } = 40;

        // Parties of this size or more are family parties. They prefer a private dining room, else combined tables.
        public int FamilyPartyMinGuests { get; set; } = 20;

        public int MinNoticeMinutes { get; set; } = 60;

        public int MaxAdvanceDays { get; set; } = 30;

        public int DefaultDurationMinutes { get; set; } = 90;

        // Time slots are offered every SlotMinutes
        public int SlotMinutes { get; set; } = 30;

        // Booking advance in rupees. Deducted from the food bill once per booking, at checkout.
        // Fresh bookings must pay an advance strictly greater than this amount (validated on the server)
        public const decimal FreshBookingAdvanceMustExceed = 500m;

        public decimal BookingAdvance { get; set; } = 600m;

        // Kept from the deposit when a booking is cancelled. The rest is refunded.
        public decimal CancellationFee { get; set; } = 100m;

        public ReservationPolicy ToPolicy() => new ReservationPolicy(
            MaxGuestsPerBooking, MinNoticeMinutes, MaxAdvanceDays, DefaultDurationMinutes, SlotMinutes, MaxPartyGuests, FamilyPartyMinGuests);
    }
}
