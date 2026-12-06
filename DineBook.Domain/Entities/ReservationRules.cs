using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // Pure booking rules. No database access, so they can be tested directly.
    // Party sizes and table seats come from the location's LocationBookingPolicy, passed in by the caller.
    public static class ReservationRules
    {
        // Customers can change or cancel a booking until this long before it starts
        public static readonly TimeSpan CustomerChangeCutoff = TimeSpan.FromHours(2);

        // Confirmed, seated and awaiting-confirmation bookings hold their tables. Cancelled, no-shows and bookings awaiting the deposit do not.
        public static bool IsBlocking(ReservationStatus status) =>
            status == ReservationStatus.Confirmed
            || status == ReservationStatus.Seated
            || status == ReservationStatus.AwaitingManagerConfirmation;

        // A booking awaiting its deposit can be paid for this long after it was made. After that it no longer counts
        // for the guest's other bookings and can no longer be paid.
        public static readonly TimeSpan DepositWindow = TimeSpan.FromMinutes(30);

        public static bool IsDepositWindowOpen(DateTimeOffset createdUtc, DateTimeOffset nowUtc) =>
            nowUtc - createdUtc < DepositWindow;

        // A failed deposit can be tried again this many times after the first attempt.
        // Each failed attempt is kept as a Failed deposit payment, so the count comes from the database.
        public const int MaxDepositRetries = 2;

        // The first attempt and the retries are allowed: failedAttempts 0, 1 and 2 may start another attempt.
        public static bool CanStartDepositAttempt(int failedAttempts) => failedAttempts <= MaxDepositRetries;

        // Retries still open after the failed attempts so far.
        public static int DepositRetriesLeft(int failedAttempts) =>
            failedAttempts == 0 ? MaxDepositRetries : Math.Max(0, MaxDepositRetries - (failedAttempts - 1));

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

        // The tables a party gets for the slot, or none when it does not fit. Only free tables are used.
        // A standard party takes the smallest free table that seats it. A large or family party may combine the
        // largest free tables. A family party takes a free private dining room that seats it first. Private rooms
        // are never combined with other tables and are not given to other parties.
        public static IReadOnlyList<Table> PickTables(
            IEnumerable<Table> tables,
            IEnumerable<Reservation> existing,
            int guests,
            DateTime startsAt,
            int durationMinutes,
            ReservationKind kind,
            int maxCombinedTables)
        {
            var blocking = existing.Where(r => IsBlocking(r.Status)).ToList();

            var free = tables
                .Where(t => t.IsActive)
                .Where(t => !blocking.Any(r => r.HeldTableIds.Contains(t.Id) && Overlaps(r.StartsAt, r.DurationMinutes, startsAt, durationMinutes)))
                .OrderBy(t => t.Capacity)
                .ThenBy(t => t.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (kind == ReservationKind.FamilyParty)
            {
                var room = free.FirstOrDefault(t => t.IsPrivateDining && t.Capacity >= guests);
                if (room is not null)
                    return [room];
            }

            var shared = free.Where(t => !t.IsPrivateDining).ToList();

            var single = shared.FirstOrDefault(t => t.Capacity >= guests);
            if (single is not null)
                return [single];

            if (kind == ReservationKind.Standard)
                return [];

            var chosen = new List<Table>();
            var seats = 0;

            foreach (var table in shared.OrderByDescending(t => t.Capacity).ThenBy(t => t.Label, StringComparer.OrdinalIgnoreCase))
            {
                if (seats >= guests || chosen.Count == maxCombinedTables)
                    break;

                chosen.Add(table);
                seats += table.Capacity;
            }

            return seats >= guests ? chosen : [];
        }
    }
}
