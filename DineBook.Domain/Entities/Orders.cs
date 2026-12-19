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
            Status = OrderStatus.Pending;
            OrderNo = OrderNumberHelper.Generate(DateTime.UtcNow);
            PublicId = Guid.NewGuid();
            _statusHistory.Add(new OrderStatusHistory(Status, DateTimeOffset.UtcNow));
        }

        private readonly List<OrderStatusHistory> _statusHistory = [];
        public virtual IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

        public Guid PublicId { get; private set; }

        public long ReservationId { get; private set; }

        public long RestaurantId { get; private set; }

        public OrderStatus Status { get; private set; }

        public string OrderNo { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public bool IsPaid => _payments.Any(p => p.Status == PaymentStatus.Paid);

        public virtual Reservation Reservation { get; private set; }

        public virtual Restaurant Restaurant { get; private set; }

        private readonly List<OrderItem> _items = [];
        public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

        public Money Total() =>
            _items.Aggregate(new Money(0m, Money.DefaultCurrency), (sum, item) => sum.Add(item.UnitPrice.Multiply(item.Quantity)));

        public Bill CalculateBill()
        {
            DomainValidation<Restaurant>.Ensure(Restaurant, nameof(Restaurant)).IsNotNull();

            var subtotal = Total();
            var tax = new Money(decimal.Round(subtotal.Amount * Restaurant.TaxPercent / 100m, 2, MidpointRounding.AwayFromZero), subtotal.Currency);
            var accessFee = new Money(Restaurant.SystemAccessFee, subtotal.Currency);

            return new Bill(subtotal, tax, accessFee);
        }

        private readonly List<Payment> _payments = [];
        public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

        public void MarkServed()
        {
            ChangeStatus(OrderStatus.Served);
        }

        public void MarkPlaced()
        {
            ChangeStatus(OrderStatus.Placed);
        }

        public void Cancel()
        {
            DomainValidation<bool>.Ensure(IsPaid).IsFalse("A paid order cannot be cancelled.");
            ChangeStatus(OrderStatus.Cancelled);
        }

        // The allowed moves: Pending to Placed or Cancelled, and Placed to Served or Cancelled
        private static bool IsAllowedMove(OrderStatus from, OrderStatus to) =>
            (from, to) is (OrderStatus.Pending, OrderStatus.Placed)
                or (OrderStatus.Pending, OrderStatus.Cancelled)
                or (OrderStatus.Placed, OrderStatus.Served)
                or (OrderStatus.Placed, OrderStatus.Cancelled);

        private void ChangeStatus(OrderStatus next)
        {
            DomainValidation<bool>.Ensure(IsAllowedMove(Status, next)).IsTrue($"An order cannot move from {Status} to {next}.");
            Status = next;
            _statusHistory.Add(new OrderStatusHistory(next, DateTimeOffset.UtcNow));
        }

        public void AddPayment(Payment payment)
        {
            DomainValidation<Payment>.Ensure(payment).IsNotNull();
            payment.AttachToOrder();
            _payments.Add(payment);
        }

        public void AddOrderItem(OrderItem orderItem)
        {
            DomainValidation<OrderItem>.Ensure(orderItem).IsNotNull();
            _items.Add(orderItem);
        }
    }
}
