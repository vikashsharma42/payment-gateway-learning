using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Helpers;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // Food ordered for one reservation (a restaurant order). One order can hold many items.
    // Added through Reservation.AddFoodOrder, which must run before any item is added.
    public class Orders : Entity, IAuditableEntity
    {
        public Orders()
        {
            Status = OrderStatus.Placed;
            OrderNo = OrderNumberHelper.Generate(DateTime.UtcNow);
            PublicId = Guid.NewGuid();
        }

        // Public identifier used in customer-facing URLs (for example /spice-route/Orders/{PublicId}).
        // The integer Id stays internal, for the database relationships.
        public Guid PublicId { get; private set; }

        public long ReservationId { get; internal set; }

        public long RestaurantId { get; internal set; }

        public OrderStatus Status { get; private set; }

        // Number shown to the guest and staff, for example ORD-20261126-K7Q2MX. Set when the order is created.
        public string OrderNo { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Reservation Reservation { get; private set; }

        public virtual Restaurant Restaurant { get; private set; }

        private readonly List<OrderItem> _items = [];
        public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

        private readonly List<Payment> _payments = [];
        public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

        public Money Total() => _items.Aggregate(Money.Zero(), (sum, item) => sum.Add(item.LineTotal()));

        // True once a payment for this order has succeeded. Needs Payments to be loaded.
        public bool IsPaid => _payments.Any(p => p.Status == PaymentStatus.Paid);

        // Money already settled for this order: each paid payment plus the booking advance it used. Needs Payments to be loaded.
        public decimal AmountSettled => _payments
            .Where(p => p.Status == PaymentStatus.Paid)
            .Sum(p => p.Amount.Amount + p.AdvanceApplied);

        // Money still owed on the bill for this order. Zero once the order is paid. Needs Payments to be loaded.
        public decimal BalanceDueFor(Restaurant restaurant) =>
            Math.Max(0m, BillFor(restaurant).Total.Amount - AmountSettled);

        // What the guest pays for this order: items, GST and the restaurant's access fee
        public Bill BillFor(Restaurant restaurant)
        {
            DomainValidation<Restaurant>.Ensure(restaurant, "Restaurant").IsNotNull();
            return restaurant.CalculateBill(Total());
        }

        // The order must already belong to a booking (see Reservation.AddFoodOrder).
        // The dish must be available and on this order's restaurant menu. Each dish appears at most once,
        // with 1 to 20 units. The name and price are copied from the menu item.
        public void AddOrderItem(MenuItem menuItem, int quantity)
        {
            DomainValidation<MenuItem>.Ensure(menuItem, "Item").IsNotNull();
            DomainValidation<long>.Ensure(RestaurantId, nameof(RestaurantId)).IsGreaterThan(0, "Attach the order to a booking first.");

            DomainValidation<long>.Ensure(menuItem.RestaurantId, nameof(menuItem)).IsEqualTo(RestaurantId);
            DomainValidation<bool>.Ensure(menuItem.IsAvailable).IsTrue($"{menuItem.Name} is not available right now.");
            DomainValidation<bool>.Ensure(menuItem.IsDeleted).IsFalse($"{menuItem.Name} is no longer on the menu.");
            DomainValidation<bool>.Ensure(_items.Any(i => i.MenuItemId == menuItem.Id)).IsFalse("Each item can appear only once in an order.");
            DomainValidation<int>.Ensure(quantity).IsBetween(1, OrderItem.MaxQuantityPerItem, $"Quantity for {menuItem.Name} must be between 1 and {OrderItem.MaxQuantityPerItem}.");
            DomainValidation<int>.Ensure(_items.Count).IsLessThanOrEqualTo(29, "An order can have at most 30 different items.");

            var item = new OrderItem(menuItem.Name, menuItem.Price, quantity, menuItem.ImageUrl, menuItem.Category);
            item.MenuItemId = menuItem.Id;
            item.OrderId = Id;
            _items.Add(item);
        }

        // Adds units of a dish to this order. A dish already in the order gets more units; a new dish is added.
        // Used when food is added to the visit's open order.
        public void IncreaseOrderItem(MenuItem menuItem, int quantity)
        {
            DomainValidation<MenuItem>.Ensure(menuItem, "Item").IsNotNull();

            var existing = _items.FirstOrDefault(i => i.MenuItemId == menuItem.Id);
            if (existing is null)
            {
                AddOrderItem(menuItem, quantity);
                return;
            }

            existing.IncreaseQuantity(quantity);
        }

        public void MarkServed() => MoveFrom(OrderStatus.Placed, OrderStatus.Served, "Only placed orders can be served.");

        public void Cancel()
        {
            DomainValidation<bool>.Ensure(IsPaid).IsFalse("A paid order cannot be cancelled.");

            MoveFrom(OrderStatus.Placed, OrderStatus.Cancelled, "Only placed orders can be cancelled.");
        }

        private void MoveFrom(OrderStatus expected, OrderStatus next, string message)
        {
            DomainValidation<OrderStatus>.Ensure(Status).IsEqualTo(expected, message);

            Status = next;
        }
    }
}
