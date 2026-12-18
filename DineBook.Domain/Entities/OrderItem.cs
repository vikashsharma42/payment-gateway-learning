using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;

namespace DineBook.Domain.Entities
{
    public class OrderItem : Entity, IAuditableEntity
    {
        public const int MaxQuantityPerItem = 30;

        private OrderItem()
        {
        }

        public OrderItem(int quantity)
        {
            DomainValidation<int>.Ensure(quantity).IsBetween(1, MaxQuantityPerItem);
            Quantity = quantity;
        }

        public long OrderId { get; private set; }

        public long MenuItemId { get; private set; }

        public Money UnitPrice { get; private set; }

        public int Quantity { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Orders Order { get; private set; }

        public virtual MenuItem MenuItem { get; private set; }

        // The price of this line: unit price times quantity
        public Money LineTotal() => UnitPrice.Multiply(Quantity);

        public void UpdatePrice(Money money)
        {
            DomainValidation<Money>.Ensure(money).IsNotNull();
            UnitPrice = money;
        }

        public void IncreaseQuantity(int units)
        {
            DomainValidation<int>.Ensure(units).IsGreaterThanOrEqualTo(1);
            Quantity = Quantity + units;
        }
    }
}
