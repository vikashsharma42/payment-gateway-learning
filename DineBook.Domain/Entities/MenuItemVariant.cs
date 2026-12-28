using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // A size of a dish with its own price, such as Half or Full
    public class MenuItemVariant : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private MenuItemVariant()
        {
        }

        public MenuItemVariant(string name, decimal price)
        {
            DomainValidation<string>.Ensure(name, "Size").IsNotNullOrWhiteSpace().HasMaxLength(50);
            DomainValidation<decimal>.Ensure(price).IsGreaterThan(0m, "A size price must be greater than zero.");

            Name = name.Trim();
            Price = new Money(price, Money.DefaultCurrency);
            IsAvailable = true;
        }

        public long MenuItemId { get; private set; }

        public string Name { get; private set; }

        public Money Price { get; private set; }

        public bool IsAvailable { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual MenuItem MenuItem { get; private set; }

        public void ChangePrice(decimal price)
        {
            DomainValidation<decimal>.Ensure(price).IsGreaterThan(0m, "A size price must be greater than zero.");
            Price = new Money(price, Money.DefaultCurrency);
        }

        public void Rename(string name)
        {
            DomainValidation<string>.Ensure(name, "Size").IsNotNullOrWhiteSpace().HasMaxLength(50);
            Name = name.Trim();
        }

        public void SetAvailability(bool available)
        {
            IsAvailable = available;
        }
    }
}
