using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.ValueObjects
{
    // A modifier option as it was chosen on an order line. Its name and price are copies, so later menu changes do not affect it.
    public sealed class OrderItemOption
    {
        public OrderItemOption(string name, Money price)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(50);
            DomainValidation<Money>.Ensure(price).IsNotNull();

            Name = name.Trim();
            Price = price;
        }

        public string Name { get; }

        public Money Price { get; }
    }
}
