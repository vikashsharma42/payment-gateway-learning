using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class OrderItem : Entity, IAuditableEntity
    {
        public const int MaxQuantityPerItem = 30;
        public const int MaxSpecialInstructionsLength = 200;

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

        // Copies taken when the dish was ordered. Changing the menu later does not change these.
        public string ItemNameSnapshot { get; private set; }

        public string CategoryNameSnapshot { get; private set; }

        public string ImageUrlSnapshot { get; private set; }

        public string VariantNameSnapshot { get; private set; }

        public string SpecialInstructions { get; private set; }

        private readonly List<OrderItemOption> _selectedOptions = [];
        public IReadOnlyList<OrderItemOption> SelectedOptions => _selectedOptions.AsReadOnly();

        public bool HasSnapshot => ItemNameSnapshot is not null;

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Orders Order { get; private set; }

        public virtual MenuItem MenuItem { get; private set; }

        // The price of this line: the size or dish price plus the chosen options, times the quantity
        public Money LineTotal() => _selectedOptions
            .Aggregate(UnitPrice, (sum, option) => sum.Add(option.Price))
            .Multiply(Quantity);

        public void UpdatePrice(Money money)
        {
            DomainValidation<Money>.Ensure(money).IsNotNull();
            DomainValidation<bool>.Ensure(!HasSnapshot).IsTrue("The price of an order line is fixed once it is ordered.");
            UnitPrice = money;
        }

        // Records what the customer ordered, checking the dish, size and choices against the menu at this moment
        public void TakeSnapshot(MenuItem menuItem, MenuItemVariant variant, IReadOnlyList<MenuModifierOption> options, DateTime nowLocal, string specialInstructions)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();
            DomainValidation<bool>.Ensure(!HasSnapshot).IsTrue("This order line already has its snapshot.");

            menuItem.EnsureCanOrder(nowLocal, variant, options);

            var note = (specialInstructions ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(note, nameof(specialInstructions)).HasMaxLength(MaxSpecialInstructionsLength);

            ItemNameSnapshot = menuItem.Name;
            CategoryNameSnapshot = menuItem.MenuCategory?.Name;
            ImageUrlSnapshot = menuItem.ImageUrl;
            VariantNameSnapshot = variant?.Name;
            // A copy: the menu item's own Money instance must not be tracked a second time as this line's owned price
            var price = variant?.Price ?? menuItem.Price;
            UnitPrice = new Money(price.Amount, price.Currency);
            SpecialInstructions = note.Length == 0 ? null : note;

            _selectedOptions.Clear();
            foreach (var option in options ?? Array.Empty<MenuModifierOption>())
            {
                _selectedOptions.Add(new OrderItemOption(option.Name, new Money(option.Price.Amount, option.Price.Currency)));
            }
        }

        public void IncreaseQuantity(int units)
        {
            DomainValidation<int>.Ensure(units).IsGreaterThanOrEqualTo(1);
            Quantity = Quantity + units;
        }
    }
}