using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.ValueObjects
{
    // A modifier option as it was chosen on an order line. Its name and price are copies, so later menu changes do not affect it.
    public sealed class OrderItemOption
    {
        // Used by EF Core when it loads the row. It cannot bind the Money parameter of the public
        // constructor, because Price is an owned value object (a navigation), so the values are set from the columns.
        private OrderItemOption()
        {
        }

        public OrderItemOption(string name, Money price)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(50);
            DomainValidation<Money>.Ensure(price).IsNotNull();

            Name = name.Trim();
            Price = price;
        }

        public string Name { get; private set; }

        public Money Price { get; private set; }
    }
}
