using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // Pure booking rules. No database access, so they can be tested directly.
    // Party sizes, table seats and the timing limits (change cutoff, deposit window, deposit retries) come from the
    // location's LocationBookingPolicy, passed in by the caller. A booking keeps the timing limits it was made with.
    public static class ReservationRules
    {
        // The longest booking the Dining settings allow (DiningOptionsRegistration keeps the duration at 30 to 300 minutes).
        public const int MaxBookingDurationMinutes = 300;

        // Confirmed, seated and awaiting-confirmation bookings hold their tables. Cancelled and no-show bookings do not.
        public static bool IsBlocking(ReservationStatus status) =>
            status == ReservationStatus.Confirmed
            || status == ReservationStatus.Seated
            || status == ReservationStatus.AwaitingManagerConfirmation;

        // A booking awaiting its deposit can be paid for within the deposit window of its location (in minutes)
        public static bool IsDepositWindowOpen(DateTimeOffset createdUtc, DateTimeOffset nowUtc, int depositWindowMinutes) =>
            nowUtc - createdUtc < TimeSpan.FromMinutes(depositWindowMinutes);

        // A booking awaiting its deposit holds its tables while its deposit window is open, so no other guest can be offered
        // or book the same table during that time. After the window it no longer holds anything.
        public static bool HoldsTable(Reservation booking, DateTimeOffset nowUtc) =>
            IsBlocking(booking.Status)
            || (booking.Status == ReservationStatus.PendingPayment
                && IsDepositWindowOpen(booking.CreatedDateTime, nowUtc, booking.DepositWindowMinutes));

        // A failed deposit can be tried again this many times after the first attempt (the location's limit).
        // Each failed attempt is kept as a Failed deposit payment, so the count comes from the database.
        // The first attempt and the retries are allowed: failedAttempts 0 up to maxDepositRetries may start another attempt.
        public static bool CanStartDepositAttempt(int failedAttempts, int maxDepositRetries) => failedAttempts <= maxDepositRetries;

        // Retries still open after the failed attempts so far.
        public static int DepositRetriesLeft(int failedAttempts, int maxDepositRetries) =>
            failedAttempts == 0 ? maxDepositRetries : Math.Max(0, maxDepositRetries - (failedAttempts - 1));

        // Staff can seat a party this long before its booking time, until the booking ends
        public static readonly TimeSpan SeatEarlyLimit = TimeSpan.FromMinutes(30);

        // A seated party keeps its table this long after its booking ends, unless it has been completed.
        // After that the table is freed, so a party that was never completed cannot block it all day.
        public static readonly TimeSpan StaleSeatingGrace = TimeSpan.FromHours(3);

        public static bool IsSeatingTime(DateTime startsAt, DateTime endsAt, DateTime nowLocal) =>
            nowLocal >= startsAt - SeatEarlyLimit && nowLocal < endsAt;

        // How far back a booking can start and still overlap a slot. Uses the maximum, not the current setting:
        // each booking keeps the duration it was made with, so a later change must not hide an earlier long booking.
        public static TimeSpan LookBackFor() => TimeSpan.FromMinutes(MaxBookingDurationMinutes);

        public static bool Overlaps(DateTime startA, int durationA, DateTime startB, int durationB) =>
            startA < startB.AddMinutes(durationB) && startB < startA.AddMinutes(durationA);

        public static void EnsureBookable(
            Restaurant restaurant,
            ReservationPolicy policy,
            LocationBookingPolicy bookingPolicy,
            int guests,
            DateTime startsAt,
            DateTime nowLocal)
        {
            DomainValidation<bool>.Ensure(restaurant.IsActive).IsTrue("Sorry, this restaurant isn't taking bookings right now.");
            bookingPolicy.EnsureGuests(guests);
            DomainValidation<DateTime>.Ensure(startsAt).IsGreaterThanOrEqualTo(nowLocal.AddMinutes(policy.MinNoticeMinutes), $"Please book at least {policy.MinNoticeMinutes} minutes ahead so we can get your table ready.");
            DomainValidation<DateTime>.Ensure(startsAt.Date, nameof(startsAt)).IsLessThanOrEqualTo(nowLocal.Date.AddDays(policy.MaxAdvanceDays), $"You can book up to {policy.MaxAdvanceDays} days ahead.");
            DomainValidation<bool>.Ensure(restaurant.IsOpenFor(startsAt, policy.DurationMinutes)).IsTrue("Sorry, the restaurant is closed at that time. Please choose another time.");
        }

        // The table a party gets for the slot, or none when it does not fit. Only free, in-service tables are used.
        // A standard party takes the smallest free shared table that seats it. No tables are combined.
        // A family party takes the smallest free private dining room that seats it. Shared tables are never used for a
        // family party, and rooms are never combined.
        public static IReadOnlyList<Table> PickTables(
            IEnumerable<Table> tables,
            IEnumerable<Reservation> existing,
            int guests,
            DateTime startsAt,
            int durationMinutes,
            ReservationKind kind,
            DateTimeOffset nowUtc)
        {
            var blocking = existing.Where(r => HoldsTable(r, nowUtc)).ToList();

            var free = tables
                .Where(t => t.IsActive)
                .Where(t => !blocking.Any(r => r.HeldTableIds.Contains(t.Id) && Overlaps(r.StartsAt, r.DurationMinutes, startsAt, durationMinutes)))
                .OrderBy(t => t.Capacity)
                .ThenBy(t => t.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var table = kind == ReservationKind.FamilyParty
                ? free.FirstOrDefault(t => t.IsPrivateDining && t.Capacity >= guests)
                : free.FirstOrDefault(t => !t.IsPrivateDining && t.Capacity >= guests);

            if (table is null)
                return [];

            return [table];
        }
    }
}