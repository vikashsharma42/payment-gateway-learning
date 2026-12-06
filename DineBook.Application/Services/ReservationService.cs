using DineBook.Application.Configuration;
using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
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

        // Longest booking. Reservations that start up to this long before a slot can still overlap it.
        private static readonly TimeSpan LookBack = TimeSpan.FromHours(5);

        private readonly ApplicationDbContext _db;
        private readonly DiningOptions _options;
        private readonly TimeZoneInfo _zone;
        private readonly IEmailService _email;
        private readonly ILogger<ReservationService> _logger;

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

        public DateTime LocalNow() => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _zone).DateTime;

        public async Task<IReadOnlyList<Restaurant>> GetRestaurantsAsync(CancellationToken ct = default)
        {
            return await _db.Restaurants.AsNoTracking()
                .Include(r => r.Tables).Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.DepositRules)
                .AsSplitQuery()
                .OrderBy(r => r.Name)
                .ToListAsync(ct);
        }

        public Task<PagedResult<Restaurant>> GetRestaurantsPageAsync(int page, int pageSize, bool openOnly, CancellationToken ct = default)
        {
            var query = _db.Restaurants.AsNoTracking()
                .Include(r => r.Tables).Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.DepositRules)
                .AsSplitQuery()
                .AsQueryable();

            // The public directory lists only restaurants with an open location. The admin list shows all of them.
            if (openOnly)
                query = query.Where(r => r.Status == RestaurantStatus.Active && r.Locations.Any(l => l.IsActive));

            return query
                .OrderBy(r => r.Name)
                .ThenBy(r => r.Id)
                .ToPagedAsync(page, pageSize, ct);
        }

        public Task<Restaurant> GetRestaurantAsync(long restaurantId, CancellationToken ct = default) =>
            _db.Restaurants.AsNoTracking()
                .Include(r => r.Tables).Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.DepositRules)
                .FirstOrDefaultAsync(r => r.Id == restaurantId, ct);

        public Task<Restaurant> GetRestaurantBySlugAsync(string slug, CancellationToken ct = default) =>
            _db.Restaurants
            .AsNoTracking()
            .Include(r => r.Tables)
            .Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.Setting).ThenInclude(s => s.DepositRules)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Slug == slug, ct);

        // The location a booking is for: the one chosen, or the restaurant's default. It must be open for bookings.
        private static Location LocationFor(Restaurant restaurant, long? locationId)
        {
            var id = locationId ?? restaurant.DefaultLocation?.Id
                ?? throw new DomainException("Choose a location for your booking.");

            return restaurant.ActiveLocations.FirstOrDefault(l => l.Id == id)
                ?? throw new DomainException("This location is not open for bookings.");
        }

        // The booking limits of the chosen location (or the default one). Throws when that location has no settings yet.
        public async Task<LocationBookingPolicy> GetBookingPolicyAsync(long restaurantId, long? locationId, CancellationToken ct = default)
        {
            var restaurant = await GetRestaurantAsync(restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            return LocationFor(restaurant, locationId).GetBookingPolicy();
        }

        // Tables of the chosen location, or every table of the restaurant when no location is chosen
        private static IEnumerable<Table> TablesFor(Restaurant restaurant, long? locationId) =>
            locationId is null
                ? restaurant.Tables
                : restaurant.Tables.Where(t => t.LocationId == locationId.Value);

        public async Task<IReadOnlyList<DateTime>> GetAvailableSlotsAsync(long restaurantId, DateOnly date, int guests, long? locationId = null, CancellationToken ct = default)
        {
            var policy = _options.ToPolicy();

            var restaurant = await GetRestaurantAsync(restaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            var location = LocationFor(restaurant, locationId);
            var bookingPolicy = location.GetBookingPolicy();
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
            var existing = await LoadBlockingAsync(restaurantId, dayStart - LookBack, dayEnd, ct);

            var duration = TimeSpan.FromMinutes(policy.DurationMinutes);
            var step = TimeSpan.FromMinutes(policy.SlotMinutes);
            var close = restaurant.ClosesAt.ToTimeSpan();

            for (var offset = restaurant.OpensAt.ToTimeSpan(); offset + duration <= close; offset += step)
            {
                var start = dayStart + offset;
                if (start < now.AddMinutes(policy.MinNoticeMinutes))
                    continue;

                if (ReservationRules.PickTables(tables, existing, guests, start, policy.DurationMinutes, kind, bookingPolicy.MaxCombinedTables).Count > 0)
                    slots.Add(start);
            }

            return slots;
        }

        public async Task<Reservation> BookAsync(BookingRequest request, CancellationToken ct = default)
        {
            var policy = _options.ToPolicy();
            var restaurant = await GetRestaurantAsync(request.RestaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            var customer = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.CustomerId, ct)
                ?? throw new DomainException("Account not found. Please sign in again.");

            // An account books only at the restaurant it was registered with
            if (customer.RestaurantId != restaurant.Id)
                throw new DomainException("Sign in at this restaurant to book a table.");

            var location = LocationFor(restaurant, request.LocationId);
            var bookingPolicy = location.GetBookingPolicy();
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
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
                    : null;

                var existing = await LoadBlockingAsync(
                    restaurant.Id,
                    request.StartsAt - LookBack,
                    request.StartsAt.AddMinutes(policy.DurationMinutes),
                    ct);

                // One booking per time for this guest. Overlapping bookings at any location of this restaurant are refused too.
                // A booking still awaiting its deposit counts only inside the deposit window; after that it is stale
                var pendingSince = DateTimeOffset.UtcNow - ReservationRules.DepositWindow;
                var guestBookings = await _db.Reservations.AsNoTracking()
                    .Where(r => r.ApplicationUserId == customer.Id
                                && r.RestaurantId == restaurant.Id
                                && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Seated
                                    || r.Status == ReservationStatus.AwaitingManagerConfirmation
                                    || (r.Status == ReservationStatus.PendingPayment && r.CreatedDateTime >= pendingSince))
                                && r.StartsAt >= request.StartsAt - LookBack
                                && r.StartsAt < request.StartsAt.AddMinutes(policy.DurationMinutes))
                    .ToListAsync(ct);

                if (guestBookings.Any(r => ReservationRules.Overlaps(r.StartsAt, r.DurationMinutes, request.StartsAt, policy.DurationMinutes)))
                    throw new DomainException("You already have a booking at this time. Check your bookings before booking again.");

                var pickedTables = ReservationRules.PickTables(
                    tables,
                    existing,
                    request.Guests,
                    request.StartsAt,
                    policy.DurationMinutes,
                    kind,
                    bookingPolicy.MaxCombinedTables);

                if (pickedTables.Count == 0)
                    throw new DomainException(kind == ReservationKind.Standard
                        ? "Sorry, no table is free at that time for your party size. Please try another time."
                        : $"Sorry, we can't seat a party of {request.Guests} at that time. Please try another time or call the restaurant.");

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
                    quote.CancellationCharge);

                // A party of 11 or more waits for the restaurant to confirm it. Its tables are held meanwhile.
                // TODO: a deposit on a large or family party is saved but not yet collected (see changelog).
                if (kind != ReservationKind.Standard)
                    newReservation.AwaitManagerConfirmation();
                // With a deposit, the booking waits for payment. It is confirmed, and the table is kept, only when the deposit is paid.
                else if (quote.RequiresAdvance)
                    newReservation.AwaitDeposit();

                // The restaurant checks the tables and that the customer is registered with it
                restaurant.AddReservation(pickedTables.Select(t => t.Id), newReservation);

                _db.Reservations.Add(newReservation);

                await _db.SaveChangesAsync(ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                reservation = newReservation;
            });

            // A booking awaiting its deposit is confirmed, and emailed, only when the deposit is paid (see PaymentService)
            if (reservation.Status != ReservationStatus.Confirmed)
                return reservation;

            // Sent only after the booking is saved
            await SendSafelyAsync(
                new ReservationConfirmedEmailModel(
                    reservation.CustomerEmail,
                    reservation.CustomerName,
                    restaurant.Name,
                    reservation.Code,
                    reservation.StartsAt,
                    reservation.Guests),
                ct);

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

            var reservation = await _db.Reservations.Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Code == normalizedCode && r.ApplicationUserId == customerId, ct)
                ?? throw new DomainException("We couldn't find that booking on your account.");

            return await CancelAndNotifyAsync(reservation, ct);
        }

        // The cutoff rule is checked by the domain. The email is sent only after the cancellation is saved,
        // and a failed email never undoes it.
        private async Task<Reservation> CancelAndNotifyAsync(Reservation reservation, CancellationToken ct)
        {
            // A booking that was never confirmed gets no cancellation email: the customer never received a confirmation
            var wasConfirmed = reservation.Status == ReservationStatus.Confirmed;

            reservation.CancelByCustomer(LocalNow());
            await _db.SaveChangesAsync(ct);

            if (!wasConfirmed)
                return reservation;

            var restaurantName = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == reservation.RestaurantId)
                .Select(r => r.Name)
                .FirstOrDefaultAsync(ct);

            await SendSafelyAsync(
                new ReservationCancelledEmailModel(
                    reservation.CustomerEmail,
                    reservation.CustomerName,
                    restaurantName ?? "your restaurant",
                    reservation.Code,
                    reservation.StartsAt),
                ct);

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

            var restaurant = await GetRestaurantAsync(reservation.RestaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            // The booking stays in the location of its current table, and its limits are that location's
            var currentTable = restaurant.Tables.FirstOrDefault(t => t.Id == reservation.TableId)
                ?? throw new DomainException("This booking has no table.");
            var location = restaurant.Locations.FirstOrDefault(l => l.Id == currentTable.LocationId)
                ?? throw new DomainException("Location not found.");
            var bookingPolicy = location.GetBookingPolicy();

            // Online changes are limited to the location's online party size
            if (partyChanged)
                bookingPolicy.EnsureOnlineGuests(guests);

            var tables = TablesFor(restaurant, location.Id);

            var strategy = _db.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
                    : null;

                if (partyChanged)
                {
                    var existing = await LoadBlockingAsync(
                        restaurant.Id,
                        reservation.StartsAt - LookBack,
                        reservation.EndsAt,
                        ct);

                    // The booking's own table must not count as taken by itself
                    var others = existing.Where(r => r.Id != reservation.Id).ToList();

                    var selectedTables = ReservationRules.PickTables(tables, others, guests, reservation.StartsAt, reservation.DurationMinutes, ReservationKind.Standard, bookingPolicy.MaxCombinedTables);
                    if (selectedTables.Count == 0)
                    {
                        throw new DomainException("Sorry, no table is free at this time for that party size. Please try another time or call the restaurant.");
                    }

                    reservation.ChangeParty(guests, selectedTables[0], bookingPolicy.MinimumFoodOrderFor(new[] { selectedTables[0] }), now);
                }

                if (requestsChanged)
                    reservation.ChangeSpecialRequests(requests, now);

                await _db.SaveChangesAsync(ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);
            });

            return reservation;
        }

        public Task SeatAsync(long restaurantId, long reservationId, CancellationToken ct = default) =>
            ChangeStatusAsync(restaurantId, reservationId, r =>
            {
                r.Seat();

                // A party seated across combined tables occupies all of them
                foreach (var held in r.HeldTables)
                    held.Table.Occupy();
            }, ct);

        public Task CompleteAsync(long restaurantId, long reservationId, CancellationToken ct = default) =>
            ChangeStatusAsync(restaurantId, reservationId, r =>
            {
                r.Complete();

                foreach (var held in r.HeldTables)
                    held.Table.Release();
            }, ct);

        public Task MarkNoShowAsync(long restaurantId, long reservationId, CancellationToken ct = default) =>
            ChangeStatusAsync(restaurantId, reservationId, r => r.MarkNoShow(), ct);

        // Manager confirms a party of 11 or more. Its tables were held when it was asked for, so only the status changes.
        public async Task ConfirmPartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct = default)
        {
            var reservation = await LoadPartyRequestAsync(restaurantId, reservationId, ct);
            reservation.ConfirmRequest();
            await _db.SaveChangesAsync(ct);

            var restaurantName = await RestaurantNameAsync(restaurantId, ct);
            await SendSafelyAsync(
                new ReservationConfirmedEmailModel(
                    reservation.CustomerEmail,
                    reservation.CustomerName,
                    restaurantName,
                    reservation.Code,
                    reservation.StartsAt,
                    reservation.Guests),
                ct);
        }

        // Manager declines a party of 11 or more. Its tables are released.
        public async Task DeclinePartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct = default)
        {
            var reservation = await LoadPartyRequestAsync(restaurantId, reservationId, ct);
            reservation.CancelRequest();
            await _db.SaveChangesAsync(ct);

            var restaurantName = await RestaurantNameAsync(restaurantId, ct);
            await SendSafelyAsync(
                new ReservationCancelledEmailModel(
                    reservation.CustomerEmail,
                    reservation.CustomerName,
                    restaurantName,
                    reservation.Code,
                    reservation.StartsAt),
                ct);
        }

        private async Task<Reservation> LoadPartyRequestAsync(long restaurantId, long reservationId, CancellationToken ct) =>
            await _db.Reservations.Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Id == reservationId && r.RestaurantId == restaurantId, ct)
            ?? throw new DomainException("Booking not found.");

        private async Task<string> RestaurantNameAsync(long restaurantId, CancellationToken ct) =>
            await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == restaurantId)
                .Select(r => r.Name)
                .FirstOrDefaultAsync(ct)
            ?? "your restaurant";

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
            long restaurantId, DateTime from, DateTime to, CancellationToken ct) =>
            _db.Reservations
                .Include(r => r.HeldTables)
                .Where(r => r.RestaurantId == restaurantId
                            && r.StartsAt >= from
                            && r.StartsAt < to
                            && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Seated
                                || r.Status == ReservationStatus.AwaitingManagerConfirmation))
                .ToListAsync(ct);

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

        private async Task SendSafelyAsync(BaseEmailModel message, CancellationToken ct)
        {
            try
            {
                await _email.SendAsync(message, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A failed email must never undo a booking or cancellation that is already saved
                _logger.LogWarning(ex, "Email '{Subject}' could not be sent", message.Subject);
            }
        }
    }
}