using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;

namespace DineBook.Domain.Entities
{
    public class OrderItem : Entity, IAuditableEntity
    {
        public const int MaxQuantityPerItem = 20;

        private OrderItem()
        {
        }

        public OrderItem(string itemName, Money unitPrice, int quantity, string imageUrl = null, string categoryName = null)
        {
            DomainValidation<string>.Ensure(itemName, "Item name").IsNotNullOrWhiteSpace();
            DomainValidation<Money>.Ensure(unitPrice, "Unit price").IsNotNull();
            DomainValidation<decimal>.Ensure(unitPrice.Amount, "Unit price").IsGreaterThan(0);
            DomainValidation<int>.Ensure(quantity).IsBetween(1, MaxQuantityPerItem, $"Quantity for {itemName} must be between 1 and {MaxQuantityPerItem}.");

            UnitPrice = unitPrice;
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

        public void IncreaseQuantity(int units)
        {
            DomainValidation<int>.Ensure(units).IsGreaterThanOrEqualTo(1);
            Quantity = Quantity + units;
        }

        public Money LineTotal() => UnitPrice.Multiply(Quantity);
    }
}
