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
    public class Orders : Entity, IAuditableEntity
    {
        public Orders()
        {
            Status = OrderStatus.Placed;
            OrderNo = OrderNumberHelper.Generate(DateTime.UtcNow);
            PublicId = Guid.NewGuid();
        }

        public Guid PublicId { get; private set; }

        public long ReservationId { get; private set; }

        public long RestaurantId { get; private set; }

        public OrderStatus Status { get; private set; }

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

        public bool IsPaid => _payments.Any(p => p.Status == PaymentStatus.Paid);

        public decimal AmountSettled => _payments
            .Where(p => p.Status == PaymentStatus.Paid)
            .Sum(p => p.Amount.Amount + p.AdvanceApplied);

        public void AddPayment(Payment payment)
        {
            DomainValidation<Payment>.Ensure(payment).IsNotNull();

            _payments.Add(payment);
        }

        public Money Total() => _items.Aggregate(Money.Zero(), (sum, item) => sum.Add(item.LineTotal()));

        public decimal BalanceDueFor(Restaurant restaurant) =>
            Math.Max(0m, BillFor(restaurant).Total.Amount - AmountSettled);

        public Bill BillFor(Restaurant restaurant)
        {
            DomainValidation<Restaurant>.Ensure(restaurant, "Restaurant").IsNotNull();

            return restaurant.CalculateBill(Total());
        }

        public void AddOrderItem(OrderItem orderItem)
        {
            DomainValidation<OrderItem>.Ensure(orderItem).IsNotNull();

            _items.Add(orderItem);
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
