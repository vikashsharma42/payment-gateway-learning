using DineBook.Application.Configuration;
using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using DineBook.Email;
using DineBook.Email.EmailModels;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class ReservationService : IReservationService
    {
        // Easy to read aloud: no 0/O or 1/I
        private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        private const int CodeLength = 8;

        private readonly ApplicationDbContext _db;
        private readonly DiningOptions _options;
        private readonly TimeZoneInfo _zone;
        private readonly IEmailService _email;
        private readonly ILogger<ReservationService> _logger;
        private readonly Dictionary<string, Restaurant> _restaurantsBySlug = new(StringComparer.OrdinalIgnoreCase);

        public ReservationService(
            ApplicationDbContext db,
            IOptions<DiningOptions> options,
            IEmailService email,
                        ILogger<ReservationService> logger)
        {
            _db = db;
            _options = options.Value;
            _zone = TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);
            _email = email;
            _logger = logger;
        }

        // Sends an email right after the change is saved. A failed email is logged and never undoes the change.
        private async Task SendEmailAsync(BaseEmailModel model, CancellationToken ct)
        {
            try
            {
                await _email.SendAsync(model, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Email {EmailType} could not be sent", model.GetType().Name);
            }
        }

        public DateTime LocalNow() => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _zone).DateTime;

        public async Task<IReadOnlyList<Restaurant>> GetRestaurantsAsync(CancellationToken ct = default)
        {
            return await _db.Restaurants.AsNoTracking()
                .Include(r => r.Tables).Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.DepositRules)
                .OrderBy(r => r.Name)
                .ToListAsync(ct);
        }

        public Task<PagedResult<Restaurant>> GetRestaurantsPageAsync(int page, int pageSize, bool openOnly, CancellationToken ct = default)
        {
            var query = _db.Restaurants.AsNoTracking()
                .Include(r => r.Tables).Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.DepositRules)
                .AsSplitQuery()
                .AsQueryable();

            // The public directory lists only restaurants with an open location. The admin list shows all of them.
            if (openOnly)
                query = query.Where(r => r.Status == RestaurantStatus.Active && r.Locations.Any(l => l.Status == Status.Active));

            return query
                .OrderBy(r => r.Name)
                .ThenBy(r => r.Id)
                .ToPagedAsync(page, pageSize, ct);
        }

        // Never cached: booking and change checks must read the current rows
        public Task<Restaurant> GetRestaurantAsync(long restaurantId, CancellationToken ct = default) =>
            _db.Restaurants.AsNoTracking()
                .Include(r => r.Locations).ThenInclude(l => l.Tables)
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.TableSizes)
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.DepositRules)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Id == restaurantId, ct);

        // Write path: tracked, with each location's tables, so the domain can attach the booking to the same table objects
        private Task<Restaurant> GetRestaurantForUpdateAsync(long restaurantId, CancellationToken ct) =>
            _db.Restaurants
                .Include(r => r.Locations).ThenInclude(l => l.Tables)
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.TableSizes)
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.DepositRules)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Id == restaurantId, ct);

        // A page and the header both ask for the restaurant of the address. This service lives for one request,
        // so the second call reuses the first answer. For display only: the entity is not tracked.
        public async Task<Restaurant> GetRestaurantBySlugAsync(string slug, CancellationToken ct = default)
        {
            var key = slug ?? string.Empty;
            if (_restaurantsBySlug.TryGetValue(key, out var loaded))
                return loaded;

            var restaurant = await _db.Restaurants
                .AsNoTracking()
                .Include(r => r.Tables)
                .Include(r => r.Locations).ThenInclude(l => l.Tables)
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.DepositRules)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Slug == slug, ct);

            _restaurantsBySlug[key] = restaurant;
            return restaurant;
        }

        // The location a booking is for: the one chosen, or the restaurant's default. It must be open for bookings.
        private static Location LocationFor(Restaurant restaurant, long? locationId)
        {
            var id = locationId ?? restaurant.Locations.FirstOrDefault(l => l.IsDefault)?.Id
                ?? throw new DomainException("Choose a location for your booking.");

            return restaurant.Locations.Where(l => l.Status == Status.Active).FirstOrDefault(l => l.Id == id)
                ?? throw new DomainException("This location is not open for bookings.");
        }

        // The booking limits of a location. A location without settings cannot take bookings yet.
        private static LocationBookingPolicy BookingPolicyOf(Location location) =>
            location.TryGetBookingPolicy()
            ?? throw new DomainException("This location has no booking settings yet. The restaurant must set them.");

        // The booking limits of the chosen location (or the default one). Throws when that location has no settings yet.
        public async Task<LocationBookingPolicy> GetBookingPolicyAsync(long restaurantId, long? locationId, CancellationToken ct = default)
        {
            var restaurant = await GetRestaurantAsync(restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            return BookingPolicyOf(LocationFor(restaurant, locationId));
        }

        // Tables of the chosen location, or every table of the restaurant when no location is chosen
        private static IEnumerable<Table> TablesFor(Restaurant restaurant, long? locationId) =>
            locationId is null
                ? restaurant.Locations.SelectMany(l => l.Tables)
                : restaurant.Locations.Where(l => l.Id == locationId.Value).SelectMany(l => l.Tables);

        public async Task<IReadOnlyList<DateTime>> GetAvailableSlotsAsync(Restaurant restaurant, DateOnly date, int guests, long? locationId = null, CancellationToken ct = default)
        {
            var policy = _options.ToPolicy();

            ArgumentNullException.ThrowIfNull(restaurant);

            var location = LocationFor(restaurant, locationId);
            var bookingPolicy = BookingPolicyOf(location);
            bookingPolicy.EnsureGuests(guests);
            var kind = bookingPolicy.KindFor(guests);
            var tables = TablesFor(restaurant, location.Id);

            var now = LocalNow();
            var slots = new List<DateTime>();

            // Days outside the booking window have no slots
            if (date < DateOnly.FromDateTime(now) || date > DateOnly.FromDateTime(now).AddDays(policy.MaxAdvanceDays))
                return slots;

            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            var existing = await LoadBlockingAsync(restaurant.Id, dayStart - ReservationRules.LookBackFor(), dayEnd, ct);

            var duration = TimeSpan.FromMinutes(policy.DurationMinutes);
            var step = TimeSpan.FromMinutes(policy.SlotMinutes);
            var close = restaurant.ServiceEnd;

            for (var offset = restaurant.OpensAt.ToTimeSpan(); offset + duration <= close; offset += step)
            {
                var start = dayStart + offset;
                if (start < now.AddMinutes(policy.MinNoticeMinutes))
                    continue;

                if (ReservationRules.PickTables(tables, existing, guests, start, policy.DurationMinutes, kind, DateTimeOffset.UtcNow).Count > 0)
                    slots.Add(start);
            }

            return slots;
        }

        public async Task<Reservation> BookAsync(BookingRequest request, CancellationToken ct = default)
        {
            var policy = _options.ToPolicy();
            var restaurant = await GetRestaurantForUpdateAsync(request.RestaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            var customer = await _db.ApplicationUsers
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == request.CustomerId, ct)

                ?? throw new DomainException("Account not found. Please sign in again.");
            // An account books only at the restaurant it was registered with
            if (customer.RestaurantId != restaurant.Id)
                throw new DomainException("Sign in at this restaurant to book a table.");

            var location = LocationFor(restaurant, request.LocationId);
            var bookingPolicy = BookingPolicyOf(location);
            ReservationRules.EnsureBookable(restaurant, policy, bookingPolicy, request.Guests, request.StartsAt, LocalNow());
            var tables = TablesFor(restaurant, location.Id);
            var kind = bookingPolicy.KindFor(request.Guests);

            Reservation reservation = null;

            // SQL Server retry execution strategy
            var strategy = _db.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                // Transaction must be created inside the execution strategy.
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                // Serializes bookings for this restaurant. Must run before any read in this transaction.
                await BookingRowLock.LockRestaurantAsync(_db, restaurant.Id, ct);

                // Same attempt sent again (double submit or retry): return the booking it already made.
                // The time and party must match too, so a changed choice is checked as a new booking.
                if (!string.IsNullOrWhiteSpace(request.ClientRequestId))
                {
                    var earlier = await _db.Reservations.AsNoTracking()
                        .FirstOrDefaultAsync(r => r.ApplicationUserId == customer.Id
                                                  && r.ClientRequestId == request.ClientRequestId
                                                  && r.StartsAt == request.StartsAt
                                                  && r.Guests == request.Guests, ct);

                    if (earlier is not null)
                    {
                        // The unique index allows one booking per attempt id, so a cancelled attempt cannot be booked again
                        if (earlier.Status == ReservationStatus.Cancelled)
                            throw new DomainException("This booking was already cancelled. Please start a new booking.");

                        if (transaction is not null)
                            await transaction.CommitAsync(ct);

                        reservation = earlier;
                        return;
                    }
                }

                var existing = await LoadBlockingAsync(
                    restaurant.Id,
                    request.StartsAt - ReservationRules.LookBackFor(),
                    request.StartsAt.AddMinutes(policy.DurationMinutes),
                    ct);

                // One booking per time for this guest. Overlapping bookings at any location of this restaurant are refused too.
                // A booking still awaiting its deposit counts only inside the deposit window; after that it is stale
                // The deposit window of each pending booking is its own (see ReservationRules.HoldsTable)
                var nowUtc = DateTimeOffset.UtcNow;
                var guestBookings = (await _db.Reservations.AsNoTracking()
                    .Where(r => r.ApplicationUserId == customer.Id
                                && r.RestaurantId == restaurant.Id
                                && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Seated
                                    || r.Status == ReservationStatus.AwaitingManagerConfirmation
                                    || r.Status == ReservationStatus.PendingPayment)
                                && r.StartsAt >= request.StartsAt - ReservationRules.LookBackFor()
                                && r.StartsAt < request.StartsAt.AddMinutes(policy.DurationMinutes))
                    .ToListAsync(ct))
                    .Where(r => ReservationRules.HoldsTable(r, nowUtc))
                    .ToList();

                if (guestBookings.Any(r => ReservationRules.Overlaps(r.StartsAt, r.DurationMinutes, request.StartsAt, policy.DurationMinutes)))
                    throw new DomainException("You already have a booking at this time. Check your bookings before booking again.");

                bookingPolicy.EnsureGuests(request.Guests);

                var pickedTables = ReservationRules.PickTables(
                    tables,
                    existing,
                    request.Guests,
                    request.StartsAt,
                    policy.DurationMinutes,
                    kind,
                    DateTimeOffset.UtcNow);

                if (pickedTables.Count == 0)
                    throw new DomainException(kind == ReservationKind.FamilyParty
                        ? $"Sorry, no private dining room is free for a party of {request.Guests} at that time. Please try another time or call the restaurant."
                        : "Sorry, no table is free at that time for your party size. Please try another time.");

                // The table must seat the whole party, and it must belong to the location the guest chose
                if (pickedTables[0].Capacity < request.Guests || !pickedTables[0].IsActive)
                    throw new DomainException("That table cannot seat your party. Please try another time or call the restaurant.");

                // The deposit is calculated now from the location's rule for this kind and party size, and saved on the booking.
                // Later changes to the rules do not change this booking.
                var quote = bookingPolicy.DepositFor(request.Guests);

                var newReservation = new Reservation(
                    await NewCodeAsync(ct),
                    customer,
                    request.Guests,
                    request.StartsAt,
                    policy.DurationMinutes,
                    request.SpecialRequests,
                    kind,
                    quote.Advance,
                    quote.CancellationCharge,
                    bookingPolicy.ChangeCutoffHours,
                    bookingPolicy.DepositWindowMinutes,
                    bookingPolicy.MaxDepositRetries);

                newReservation.AssignClientRequestId(request.ClientRequestId);
                newReservation.HoldTables(pickedTables);

                // A new booking is confirmed at once when its table is free. With a deposit, it waits for payment:
                // it is confirmed, and the table is kept, only when the deposit is paid.
                // A party above the online limit waits for the restaurant to confirm it (ReservationKind.LargeParty)
                if (kind == ReservationKind.LargeParty)
                    newReservation.AwaitManagerConfirmation();
                else if (quote.RequiresAdvance)
                    newReservation.AwaitDeposit();

                customer.AddReservation(newReservation);
                restaurant.AddReservation(newReservation);
                pickedTables[0].AddReservation(newReservation);

                _db.Reservations.Add(newReservation);

                // The confirmation is written in the same save as the booking; the outbox job sends it
                if (newReservation.Status == ReservationStatus.Confirmed)
                {
                    await SendEmailAsync(
                        new ReservationConfirmedEmailModel(
                            newReservation.Customer.Email,
                            $"{newReservation.Customer.FirstName} {newReservation.Customer.LastName}".Trim(),
                            restaurant.Name,
                            newReservation.Code,
                            newReservation.StartsAt,
                            newReservation.Guests),
                        ct);
                }

                await _db.SaveChangesAsync(ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                reservation = newReservation;
            });

            // A booking awaiting its deposit is confirmed, and emailed, only when the deposit is paid (see PaymentService)
            if (reservation.Status != ReservationStatus.Confirmed)
                return reservation;

            return reservation;
        }

        public Task<Reservation> FindByCodeAsync(string code, CancellationToken ct = default)
        {
            var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
            return _db.Reservations.AsNoTracking().IgnoreQueryFilters().Include(r => r.Table).FirstOrDefaultAsync(r => r.Code == normalized, ct);
        }

        // The booking, but only when this account owns it. Null for an unknown code or another customer's booking,
        // so the two cases look the same to the caller.
        public async Task<Reservation> FindOwnBookingAsync(long customerId, string code, CancellationToken ct = default)
        {
            var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(normalizedCode) || customerId <= 0)
                return null;

            return await _db.Reservations.AsNoTracking()
                .IgnoreQueryFilters()
                .Include(r => r.Table)
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Code == normalizedCode && r.ApplicationUserId == customerId, ct);
        }

        // Cancel from a signed-in account. The account must own the booking; no phone number is asked again.
        public async Task<Reservation> CancelOwnBookingAsync(long customerId, string code, CancellationToken ct = default)
        {
            var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();

            // Locks the booking before its status is read, so a food order placed at the same moment waits for this cancel
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                var bookingId = await _db.Reservations.AsNoTracking()
                    .Where(r => r.Code == normalizedCode && r.ApplicationUserId == customerId)
                    .Select(r => (long?)r.Id)
                    .FirstOrDefaultAsync(ct)
                    ?? throw new DomainException("We couldn't find that booking on your account.");

                await BookingRowLock.LockBookingAsync(_db, bookingId, ct);

                var reservation = await _db.Reservations.Include(r => r.Customer).Include(r => r.Restaurant)
                    .FirstAsync(r => r.Id == bookingId, ct);

                var cancelled = await CancelAndNotifyAsync(reservation, ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                return cancelled;
            });
        }

        // Releases bookings whose deposit window has closed without a payment. Each release takes the restaurant lock and
        // checks the status again, so a deposit confirmed in the meantime is never released. A payment that arrives after
        // a release is refunded by the deposit decision (see PaymentService.DecideDepositAsync).
        public async Task<int> ReleaseExpiredDepositHoldsAsync(CancellationToken ct = default)
        {
            var now = DateTimeOffset.UtcNow;
            var waiting = await _db.Reservations.AsNoTracking()
                .Where(r => r.Status == ReservationStatus.PendingPayment)
                .Select(r => new { r.Id, r.RestaurantId, r.CreatedDateTime, r.DepositWindowMinutes })
                .ToListAsync(ct);

            var released = 0;
            foreach (var booking in waiting.Where(b => !ReservationRules.IsDepositWindowOpen(b.CreatedDateTime, now, b.DepositWindowMinutes)))
            {
                if (await ReleaseOneExpiredHoldAsync(booking.RestaurantId, booking.Id, ct))
                    released++;
            }

            return released;
        }

        private async Task<bool> ReleaseOneExpiredHoldAsync(long restaurantId, long reservationId, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                // The same restaurant lock the deposit decisions take, so the two cannot run at once
                await BookingRowLock.LockRestaurantAsync(_db, restaurantId, ct);

                var reservation = await _db.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId, ct);
                if (reservation is null
                    || reservation.Status != ReservationStatus.PendingPayment
                    || ReservationRules.HoldsTable(reservation, DateTimeOffset.UtcNow))
                    return false;

                reservation.ReleaseUnpaid();
                await _db.SaveChangesAsync(ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                return true;
            });
        }

        // The cutoff rule is checked by the domain. The email is sent only after the cancellation is saved,
        // and a failed email never undoes it.
        private async Task<Reservation> CancelAndNotifyAsync(Reservation reservation, CancellationToken ct)
        {
            // A booking that was never confirmed gets no cancellation email: the customer never received a confirmation
            var wasConfirmed = reservation.Status == ReservationStatus.Confirmed;

            reservation.CancelByCustomer(LocalNow());

            // Food not yet paid is cancelled with the booking. Paid food is refunded by the payment service.
            var openOrders = await _db.Orders.Include(o => o.Payments)
                .Where(o => o.ReservationId == reservation.Id && o.Status == OrderStatus.Placed)
                .ToListAsync(ct);
            foreach (var order in openOrders.Where(o => !o.IsPaid))
                order.Cancel();

            if (wasConfirmed)
            {
                // The restaurant is loaded with the booking (see CancelOwnBookingAsync), so no extra query
                await SendEmailAsync(
                    new ReservationCancelledEmailModel(
                        reservation.Customer.Email,
                        $"{reservation.Customer.FirstName} {reservation.Customer.LastName}".Trim(),
                        reservation.Restaurant?.Name ?? "your restaurant",
                        reservation.Code,
                        reservation.StartsAt),
                    ct);
            }

            await _db.SaveChangesAsync(ct);

            return reservation;
        }

        // Signed-in customer changes the party size and/or special requests of their own booking.
        // A new party size picks a free table in the same location. The check and save run in a serializable transaction.
        public async Task<Reservation> UpdateOwnBookingAsync(long customerId, string code, int guests, string specialRequests, CancellationToken ct = default)
        {
            var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            var now = LocalNow();

            var reservation = await _db.Reservations.Include(r => r.Customer).Include(r => r.HeldTables)
                .FirstOrDefaultAsync(r => r.Code == normalizedCode && r.ApplicationUserId == customerId, ct)
                ?? throw new DomainException("We couldn't find that booking on your account.");

            var requests = (specialRequests ?? string.Empty).Trim();
            var partyChanged = guests != reservation.Guests;
            var requestsChanged = !string.Equals(requests, reservation.SpecialRequests, StringComparison.Ordinal);

            // Nothing changed: nothing to save
            if (!partyChanged && !requestsChanged)
                return reservation;

            reservation.EnsureCustomerCanChange(now);

            if (partyChanged && reservation.Kind != ReservationKind.Standard)
                throw new DomainException("To change a party of 11 or more, please call the restaurant.");

            var restaurant = await GetRestaurantForUpdateAsync(reservation.RestaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            // The booking stays in the location of its current table, and its limits are that location's
            var currentTable = TablesFor(restaurant, null).FirstOrDefault(t => t.Id == reservation.TableId)
                ?? throw new DomainException("This booking has no table.");
            var location = restaurant.Locations.FirstOrDefault(l => l.Id == currentTable.LocationId)
                ?? throw new DomainException("Location not found.");
            var bookingPolicy = BookingPolicyOf(location);

            // Online changes are limited to the location's online party size
            if (partyChanged)
                bookingPolicy.EnsureOnlineGuests(guests);

            var tables = TablesFor(restaurant, location.Id);

            var strategy = _db.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                // Same restaurant-level lock as BookAsync, so party changes and new bookings cannot deadlock
                await BookingRowLock.LockRestaurantAsync(_db, restaurant.Id, ct);

                if (partyChanged)
                {
                    var existing = await LoadBlockingAsync(
                        restaurant.Id,
                        reservation.StartsAt - ReservationRules.LookBackFor(),
                        reservation.EndsAt,
                        ct);

                    // The booking's own table must not count as taken by itself
                    var others = existing.Where(r => r.Id != reservation.Id).ToList();

                    var selectedTables = ReservationRules.PickTables(tables, others, guests, reservation.StartsAt, reservation.DurationMinutes, ReservationKind.Standard, DateTimeOffset.UtcNow);
                    if (selectedTables.Count == 0)
                    {
                        throw new DomainException("Sorry, no table is free at this time for that party size. Please try another time or call the restaurant.");
                    }

                    reservation.ChangeParty(guests);
                }

                if (requestsChanged)
                    reservation.ChangeSpecialRequests(requests);

                await _db.SaveChangesAsync(ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);
            });

            return reservation;
        }

        // Occupancy comes from the bookings that are seated now, not from one global flag on the table
        public async Task SeatAsync(long restaurantId, long reservationId, CancellationToken ct = default)
        {
            var reservation = await LoadForStatusAsync(restaurantId, reservationId, ct);
            var now = LocalNow();

            if (!ReservationRules.IsSeatingTime(reservation.StartsAt, reservation.EndsAt, now))
                throw new DomainException("Guests can be seated from 30 minutes before their booking time until it ends.");

            // Another party seated at an overlapping time holds the same table: refuse rather than seat two parties on one table
            foreach (var held in reservation.HeldTables)
            {
                if (await SeatedOnTableAsync(reservation, held.TableId, ct))
                    throw new DomainException($"Table {held.Table?.Label} is still held by another seated party. Seat this party at another table.");
            }

            reservation.Seat();

            // A party seated across combined tables occupies all of them
            foreach (var held in reservation.HeldTables)
                held.Table.Occupy();

            await _db.SaveChangesAsync(ct);
        }

        public async Task CompleteAsync(long restaurantId, long reservationId, CancellationToken ct = default)
        {
            var reservation = await LoadForStatusAsync(restaurantId, reservationId, ct);
            reservation.Complete();

            // A table is released only when no other party is seated at it
            foreach (var held in reservation.HeldTables)
            {
                var seatedElsewhere = await _db.Reservations.AsNoTracking().AnyAsync(o =>
                    o.Id != reservation.Id && o.Status == ReservationStatus.Seated && o.HeldTables.Any(h => h.TableId == held.TableId), ct);

                if (!seatedElsewhere)
                    held.Table.Release();
            }

            await _db.SaveChangesAsync(ct);
        }

        private async Task<Reservation> LoadForStatusAsync(long restaurantId, long reservationId, CancellationToken ct)
        {
            // Tables removed since the booking are still needed to seat, release or close it
            return await _db.Reservations.IgnoreQueryFilters()
                .Include(r => r.HeldTables).ThenInclude(h => h.Table)
                .FirstOrDefaultAsync(r => r.Id == reservationId && r.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Booking not found.");
        }

        // True when a party is still seated at this table. A seated party holds the table whatever the booking times,
        // until it is completed or the stale-seating grace after its booking end has passed.
        private async Task<bool> SeatedOnTableAsync(Reservation booking, long tableId, CancellationToken ct)
        {
            var seated = await _db.Reservations.AsNoTracking()
                .Where(o => o.Id != booking.Id && o.RestaurantId == booking.RestaurantId && o.Status == ReservationStatus.Seated
                            && o.HeldTables.Any(h => h.TableId == tableId))
                .Select(o => new { o.StartsAt, o.DurationMinutes })
                .ToListAsync(ct);

            var staleBefore = LocalNow() - ReservationRules.StaleSeatingGrace;
            return seated.Any(o => o.StartsAt.AddMinutes(o.DurationMinutes) > staleBefore);
        }

        public Task MarkNoShowAsync(long restaurantId, long reservationId, CancellationToken ct = default)
        {
            var now = LocalNow();
            return ChangeStatusAsync(restaurantId, reservationId, r => r.MarkNoShow(now), ct);
        }

        // Manager confirms a party of 11 or more. Its tables were held when it was asked for, so only the status changes.
        public async Task ConfirmPartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct = default)
        {
            var reservation = await LoadPartyRequestAsync(restaurantId, reservationId, ct);
            reservation.ConfirmRequest();

            await SendEmailAsync(
                new ReservationConfirmedEmailModel(
                    reservation.Customer.Email,
                    $"{reservation.Customer.FirstName} {reservation.Customer.LastName}".Trim(),
                    reservation.Restaurant.Name,
                    reservation.Code,
                    reservation.StartsAt,
                    reservation.Guests),
                ct);
            await _db.SaveChangesAsync(ct);
        }

        // Manager declines a party of 11 or more. Its tables are released.
        public async Task DeclinePartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct = default)
        {
            var reservation = await LoadPartyRequestAsync(restaurantId, reservationId, ct);
            reservation.CancelRequest();

            await SendEmailAsync(
                new ReservationCancelledEmailModel(
                    reservation.Customer.Email,
                    $"{reservation.Customer.FirstName} {reservation.Customer.LastName}".Trim(),
                    reservation.Restaurant.Name,
                    reservation.Code,
                    reservation.StartsAt),
                ct);
            await _db.SaveChangesAsync(ct);
        }

        private async Task<Reservation> LoadPartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct) =>
            await _db.Reservations.Include(r => r.Customer).Include(r => r.Restaurant)
                .FirstOrDefaultAsync(r => r.Id == reservationId && r.RestaurantId == restaurantId, ct)
            ?? throw new DomainException("Booking not found.");

        private async Task ChangeStatusAsync(long restaurantId, long reservationId, Action<Reservation> change, CancellationToken ct)
        {
            // Tables removed since the booking are still needed to seat, release or close it
            var reservation = await _db.Reservations.IgnoreQueryFilters()
                .Include(r => r.HeldTables).ThenInclude(h => h.Table)
                .FirstOrDefaultAsync(r => r.Id == reservationId && r.RestaurantId == restaurantId, ct)
                ?? throw new DomainException("Booking not found.");

            change(reservation);
            await _db.SaveChangesAsync(ct);
        }

        private Task<List<Reservation>> LoadBlockingAsync(
            long restaurantId, DateTime from, DateTime to, CancellationToken ct)
        {
            // Pending bookings are included here; PickTables keeps only those whose deposit window is still open
            return _db.Reservations
                .Include(r => r.HeldTables)
                .Where(r => r.RestaurantId == restaurantId
                            && r.StartsAt >= from
                            && r.StartsAt < to
                            && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Seated
                                || r.Status == ReservationStatus.AwaitingManagerConfirmation
                                || r.Status == ReservationStatus.PendingPayment))
                .ToListAsync(ct);
        }

        private async Task<string> NewCodeAsync(CancellationToken ct)
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var chars = new char[CodeLength];
                for (var i = 0; i < CodeLength; i++)
                {
                    chars[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
                }

                var code = new string(chars);
                if (!await _db.Reservations.AnyAsync(r => r.Code == code, ct))
                    return code;
            }

            throw new DomainException("Could not create a booking code. Please try again.");
        }

    }
}