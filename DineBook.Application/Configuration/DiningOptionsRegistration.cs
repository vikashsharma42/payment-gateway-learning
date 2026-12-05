using DineBook.Domain.Entities;
using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DineBook.Application.Configuration
{
    public static class DiningOptionsRegistration
    {
        /// <summary>
        /// Binds Dining options and fails at startup when a value is not usable.
        /// </summary>
        public static IServiceCollection AddDiningOptions(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<DiningOptions>()
                .Bind(configuration.GetSection(DiningOptions.SectionName))
                .Validate(o => TimeZoneInfo.TryFindSystemTimeZoneById(o.TimeZoneId, out _),
                    "Dining:TimeZoneId is not a valid time zone.")
                .Validate(o => o.MaxGuestsPerBooking >= 1 && o.MaxGuestsPerBooking <= 50,
                    "Dining:MaxGuestsPerBooking must be between 1 and 50.")
                .Validate(o => o.MaxPartyGuests >= o.MaxGuestsPerBooking && o.MaxPartyGuests <= Table.MaxSeats,
                    $"Dining:MaxPartyGuests must be between Dining:MaxGuestsPerBooking and {Table.MaxSeats}.")
                .Validate(o => o.FamilyPartyMinGuests > o.MaxGuestsPerBooking && o.FamilyPartyMinGuests <= o.MaxPartyGuests,
                    "Dining:FamilyPartyMinGuests must be above Dining:MaxGuestsPerBooking and at most Dining:MaxPartyGuests.")
                .Validate(o => o.MinNoticeMinutes >= 0 && o.MinNoticeMinutes <= 7 * 24 * 60,
                    "Dining:MinNoticeMinutes must be between 0 and 10080.")
                .Validate(o => o.MaxAdvanceDays >= 1 && o.MaxAdvanceDays <= 365,
                    "Dining:MaxAdvanceDays must be between 1 and 365.")
                .Validate(o => o.DefaultDurationMinutes >= 30 && o.DefaultDurationMinutes <= 300,
                    "Dining:DefaultDurationMinutes must be between 30 and 300.")
                .Validate(o => o.SlotMinutes >= 5 && o.SlotMinutes <= 120,
                    "Dining:SlotMinutes must be between 5 and 120.")
                .Validate(o => o.BookingAdvance >= 0m && o.BookingAdvance <= 10000m,
                    "Dining:BookingAdvance must be between 0 and 10000.")
                .Validate(o => o.CancellationFee >= 0m && o.CancellationFee <= o.BookingAdvance,
                    "Dining:CancellationFee must be between 0 and the booking advance.")
                .ValidateOnStart();

            return services;
        }
    }
}
