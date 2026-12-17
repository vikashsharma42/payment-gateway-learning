using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Helpers
{
    public static class ReservationRules
    {
        public const int MaxBookingDurationMinutes = 300;

        public static readonly TimeSpan SeatEarlyLimit = TimeSpan.FromMinutes(30);

        public static readonly TimeSpan StaleSeatingGrace = TimeSpan.FromHours(3);

        public static bool IsBlocking(ReservationStatus status) =>
            status == ReservationStatus.Confirmed
            || status == ReservationStatus.Seated
            || status == ReservationStatus.AwaitingManagerConfirmation;

        public static bool IsDepositWindowOpen(DateTimeOffset createdUtc, DateTimeOffset nowUtc, int depositWindowMinutes) =>
            nowUtc - createdUtc < TimeSpan.FromMinutes(depositWindowMinutes);

        public static bool HoldsTable(Reservation booking, DateTimeOffset nowUtc) =>
            IsBlocking(booking.Status)
            || (booking.Status == ReservationStatus.PendingPayment
                && IsDepositWindowOpen(booking.CreatedDateTime, nowUtc, booking.DepositWindowMinutes));

        public static bool CanStartDepositAttempt(int failedAttempts, int maxDepositRetries) => failedAttempts <= maxDepositRetries;

        public static int DepositRetriesLeft(int failedAttempts, int maxDepositRetries) =>
            failedAttempts == 0 ? maxDepositRetries : Math.Max(0, maxDepositRetries - (failedAttempts - 1));

        public static bool IsSeatingTime(DateTime startsAt, DateTime endsAt, DateTime nowLocal) =>
            nowLocal >= startsAt - SeatEarlyLimit && nowLocal < endsAt;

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
            {
                return [];
            }

            return [table];
        }
    }
}
