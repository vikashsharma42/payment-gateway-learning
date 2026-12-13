using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class FoodOrderService : IFoodOrderService
    {
        private readonly ApplicationDbContext _db;
        private readonly IReservationService _reservations;
        private readonly TimeSpan _paymentSessionLifetime;

        public FoodOrderService(ApplicationDbContext db, IReservationService reservations, IOptions<DiningOptions> options)
        {
            _db = db;
            _reservations = reservations;
            _paymentSessionLifetime = TimeSpan.FromMinutes(options.Value.PaymentSessionMinutes);
        }

        public async Task<Orders> PlaceOrderAsync(long customerId, string reservationCode, IReadOnlyList<OrderItemRequest> items, CancellationToken ct = default)
        {
            var normalizedCode = (reservationCode ?? string.Empty)
                .Trim()
                .ToUpperInvariant();

            // The order and a cancellation of the same booking run one after the other. The booking is locked before its
            // status is read, so an order can never be saved onto a booking that was cancelled at the same moment.
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                var bookingId = await _db.Reservations.AsNoTracking()
                    .Where(r => r.Code == normalizedCode && r.ApplicationUserId == customerId)
                    .Select(r => (long?)r.Id)
                    .FirstOrDefaultAsync(ct);

                if (bookingId is not null)
                    await BookingRowLock.LockBookingAsync(_db, bookingId.Value, ct);

                var order = await PlaceOrderCoreAsync(customerId, reservationCode, items, ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                return order;
            });
        }

        private async Task<Orders> PlaceOrderCoreAsync(long customerId, string reservationCode, IReadOnlyList<OrderItemRequest> items, CancellationToken ct)
        {
            var reservation = await LoadOwnBookingAsync(customerId, reservationCode, ct);

            if (items is null || items.Count == 0)
                throw new DomainException("Choose at least one item.");

            if (items.Any(i => i.Quantity <= 0))
                throw new DomainException("Quantity must be greater than zero.");

            // The same item sent twice (for example from two form rows) is merged before validation
            var merged = items
                .GroupBy(i => i.MenuItemId)
                .Select(g => new OrderItemRequest(g.Key, g.Sum(x => x.Quantity)))
                .ToList();

            var ids = merged.Select(m => m.MenuItemId).ToList();

            // Each location has its own menu: items must be on the menu of the location this booking is at.
            // The table is read without the soft-delete filter, because a booking keeps a table that was removed later.
            var locationId = await _db.Tables.IgnoreQueryFilters()
                .Where(t => t.Id == reservation.TableId)
                .Select(t => (long?)t.LocationId)
                .FirstOrDefaultAsync(ct);

            if (locationId is null)
                throw new DomainException("This booking has no table yet, so food cannot be ordered for it. Please ask the restaurant.");

            // Anything else (another restaurant's or another location's dish) is treated as not found.
            var menu = await _db.MenuItems
                .Where(m => ids.Contains(m.Id) && m.RestaurantId == reservation.RestaurantId
                    && m.LocationId == locationId && m.IsAvailable && m.DeletedAt == null)
                .ToDictionaryAsync(m => m.Id, ct);

            // Items that are no longer on this location's menu are named, so the guest knows what to remove.
            // Only dishes of this restaurant are named, so another restaurant's dish is never revealed.
            var unavailableIds = ids.Where(id => !menu.ContainsKey(id)).ToList();
            if (unavailableIds.Count > 0)
            {
                var names = await _db.MenuItems.AsNoTracking()
                    .Where(m => unavailableIds.Contains(m.Id) && m.RestaurantId == reservation.RestaurantId)
                    .OrderBy(m => m.Name)
                    .Select(m => m.Name)
                    .ToListAsync(ct);

                throw new DomainException(names.Count > 0
                    ? $"These items are unavailable right now: {string.Join(", ", names)}. Remove them and try again."
                    : "One or more selected menu items are unavailable. Refresh the menu and try again.");
            }

            // One open order per visit: new food goes onto the visit's placed, unpaid order, so the bill has one total
            // and one payment. A new order starts only when there is no open order (none yet, or the last was paid or served).
            var now = _reservations.LocalNow();
            var open = await FindOpenOrderAsync(reservation.Id, ct);
            var isNew = open is null;
            var order = open ?? new Orders();

            if (isNew)
            {
                // The booking checks that it still accepts food and sets the order's restaurant and reservation.
                // This must run before the items are added, because Orders.AddOrderItem checks each item
                // against the order's restaurant.
                reservation.AddFoodOrder(order, now);

                var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == reservation.RestaurantId, ct)
                    ?? throw new DomainException("Restaurant not found.");
                restaurant.AddOrder(order);
            }
            else if (!reservation.AcceptsFoodOrders(now))
            {
                throw new DomainException("You can order food while your booking is active.");
            }

            foreach (var request in merged)
            {
                if (!menu.TryGetValue(request.MenuItemId, out var item))
                    throw new DomainException("One or more selected menu items are unavailable.");

                if (!item.IsAvailable || item.IsDeleted)
                    throw new DomainException($"{item.Name} is not available right now.");

                var existing = order.Items.FirstOrDefault(i => i.MenuItemId == item.Id);
                if (existing is not null)
                {
                    existing.IncreaseQuantity(request.Quantity);
                    continue;
                }

                if (order.Items.Count >= 30)
                    throw new DomainException("An order can have at most 30 different items.");

                var orderItem = new OrderItem(item.Name, item.Price, request.Quantity, item.ImageUrl, item.Category);
                item.AddOrderItem(orderItem);
                order.AddOrderItem(orderItem);
            }

            // The whole order must reach the minimum set for this booking's tables (a snapshot taken when the tables were held)
            reservation.EnsureFoodOrderMeetsMinimum(order.Total().Amount);

            if (isNew)
                _db.Orders.Add(order);

            await _db.SaveChangesAsync(ct);

            return order;
        }

        // The visit's open order: placed (not served or cancelled) and not paid. Throws while a payment for it is in
        // progress, because the amount being paid would no longer match the order once food is added.
        private async Task<Orders> FindOpenOrderAsync(long reservationId, CancellationToken ct)
        {
            var open = await _db.Orders
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .Where(o => o.ReservationId == reservationId && o.Status == OrderStatus.Placed
                    && !o.Payments.Any(p => p.Status == PaymentStatus.Paid))
                .OrderBy(o => o.CreatedDateTime)
                .FirstOrDefaultAsync(ct);

            if (open is null)
                return null;

            // Any pending payment blocks changes, however old: its Cashfree session stays payable, and food added now
            // would no longer match the amount being paid. Paying the order again ends the old session.
            if (open.Payments.Any(p => p.Status == PaymentStatus.Pending))
                throw new DomainException("A payment for your current order was started and has not finished. Pay the order again to close it, then add more food.");

            return open;
        }

        public async Task<IReadOnlyList<Orders>> GetOrdersAsync(long customerId, string reservationCode, CancellationToken ct = default)
        {
            var reservation = await LoadOwnBookingAsync(customerId, reservationCode, ct);

            return await _db.Orders.AsNoTracking()
                .Where(o => o.ReservationId == reservation.Id)
                .Include(o => o.Items)
                .OrderBy(o => o.CreatedDateTime)
                .ToListAsync(ct);
        }

        public async Task MarkServedAsync(long restaurantId, long orderId, CancellationToken ct = default)
        {
            var order = await LoadStaffOrderAsync(restaurantId, orderId, ct);

            order.MarkServed();
            await _db.SaveChangesAsync(ct);
        }

        public async Task CancelOrderAsync(long restaurantId, long orderId, CancellationToken ct = default)
        {
            var order = await LoadStaffOrderAsync(restaurantId, orderId, ct);

            var now = DateTimeOffset.UtcNow;
            if (order.Payments.Any(p => p.Status == PaymentStatus.Pending && now - p.CreatedDateTime < _paymentSessionLifetime))
                throw new DomainException("A payment for this order is in progress. Cancel it after the guest's payment has finished.");

            order.Cancel();
            await _db.SaveChangesAsync(ct);
        }

        private async Task<Orders> LoadStaffOrderAsync(long restaurantId, long orderId, CancellationToken ct) =>
            await _db.Orders.Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.RestaurantId == restaurantId, ct)
            ?? throw new DomainException("Order not found.");

        // The booking, only when the signed-in account owns it. Any other code gets the same "not found" answer.
        private async Task<Reservation> LoadOwnBookingAsync(long customerId, string code, CancellationToken ct)
        {
            var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();

            var reservation = string.IsNullOrEmpty(normalizedCode) || customerId <= 0
                ? null
                : await _db.Reservations
                    .FirstOrDefaultAsync(r => r.Code == normalizedCode && r.ApplicationUserId == customerId, ct);

            return reservation ?? throw new DomainException("We couldn't find that booking on your account.");
        }
    }
}
