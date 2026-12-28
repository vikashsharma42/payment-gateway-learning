using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // One option of a modifier group, such as Extra cheese, with its own price (zero is allowed)
    public class MenuModifierOption : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private MenuModifierOption()
        {
        }

        public MenuModifierOption(string name, decimal price)
        {
            DomainValidation<string>.Ensure(name, "Option").IsNotNullOrWhiteSpace().HasMaxLength(50);
            DomainValidation<decimal>.Ensure(price).IsGreaterThanOrEqualTo(0m, "An option price cannot be negative.");

            Name = name.Trim();
            Price = new Money(price, Money.DefaultCurrency);
        }

        public long MenuModifierGroupId { get; private set; }

        public string Name { get; private set; }

        public Money Price { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual MenuModifierGroup MenuModifierGroup { get; private set; }

        public void Update(string name, decimal price)
        {
            DomainValidation<string>.Ensure(name, "Option").IsNotNullOrWhiteSpace().HasMaxLength(50);
            DomainValidation<decimal>.Ensure(price).IsGreaterThanOrEqualTo(0m, "An option price cannot be negative.");

            Name = name.Trim();
            Price = new Money(price, Money.DefaultCurrency);
        }
    }
}
