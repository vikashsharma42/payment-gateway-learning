using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Helpers;
using DineBook.Domain.Validation;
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

        public bool IsPaid => _payments.Any(p => p.Status == PaymentStatus.Paid);

        public virtual Reservation Reservation { get; private set; }

        public virtual Restaurant Restaurant { get; private set; }

        private readonly List<OrderItem> _items = [];
        public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

        private readonly List<Payment> _payments = [];
        public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

        public void MarkServed()
        {
            DomainValidation<OrderStatus>.Ensure(Status).IsEqualTo(OrderStatus.Placed);
            Status = OrderStatus.Served;
        }

        public void MarkPlaced()
        {
            DomainValidation<OrderStatus>.Ensure(Status).IsEqualTo(OrderStatus.Pending);
            Status = OrderStatus.Placed;
        }
        public void Cancel()
        {
            DomainValidation<bool>.Ensure(IsPaid).IsFalse("A paid order cannot be cancelled.");
            DomainValidation<OrderStatus>.Ensure(Status).IsNotEqualTo(OrderStatus.Served);
            Status = OrderStatus.Cancelled;
        }

        public void AddPayment(Payment payment)
        {
            DomainValidation<Payment>.Ensure(payment).IsNotNull();
            _payments.Add(payment);
        }

        public void AddOrderItem(OrderItem orderItem)
        {
            DomainValidation<OrderItem>.Ensure(orderItem).IsNotNull();
            _items.Add(orderItem);
        }
    }
}
