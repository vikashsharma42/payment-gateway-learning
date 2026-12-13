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

            ItemName = itemName.Trim();
            UnitPrice = unitPrice;
            Quantity = quantity;
            ImageUrl = NormalizeImage(imageUrl);
            CategoryName = NormalizeCategory(categoryName);
        }

        public long OrderId { get; private set; }

        public long MenuItemId { get; private set; }

        public string ItemName { get; private set; }

        public Money UnitPrice { get; private set; }

        public int Quantity { get; private set; }

        public string ImageUrl { get; private set; }

        public string CategoryName { get; private set; }

        public string DisplayCategory => string.IsNullOrWhiteSpace(CategoryName) ? "Other" : CategoryName;

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Orders Order { get; private set; }

        public virtual MenuItem MenuItem { get; private set; }

        public Money LineTotal() => UnitPrice.Multiply(Quantity);

        public void IncreaseQuantity(int units)
        {
            DomainValidation<int>.Ensure(units).IsGreaterThanOrEqualTo(1);

            var next = Quantity + units;
            DomainValidation<int>.Ensure(next).IsBetween(1, MaxQuantityPerItem,
                $"{ItemName} can have at most {MaxQuantityPerItem} units in one order.");

            Quantity = next;
        }

        private static string NormalizeCategory(string categoryName)
        {
            var value = (categoryName ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(value, nameof(categoryName)).HasMaxLength(50);

            return value.Length == 0 ? null : value;
        }

        private static string NormalizeImage(string imageUrl)
        {
            var value = (imageUrl ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(value, nameof(imageUrl)).HasMaxLength(100);

            return value.Length == 0 ? null : value;
        }
    }
}
