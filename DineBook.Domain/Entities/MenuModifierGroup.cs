using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // A choice a customer makes for a dish, such as toppings. The customer must choose between MinSelect and MaxSelect options.
    public class MenuModifierGroup : Entity, IAuditableEntity
    {
        private readonly List<MenuModifierOption> _options = [];

        // Used by EF Core when it loads the row; values are set from the mapped columns
        private MenuModifierGroup()
        {
        }

        public MenuModifierGroup(string name, int minSelect, int maxSelect)
        {
            DomainValidation<string>.Ensure(name, "Choice").IsNotNullOrWhiteSpace().HasMaxLength(50);
            DomainValidation<int>.Ensure(minSelect).IsGreaterThanOrEqualTo(0, "The fewest choices cannot be negative.");
            DomainValidation<int>.Ensure(maxSelect).IsGreaterThanOrEqualTo(1, "At least one choice must be allowed.");
            DomainValidation<bool>.Ensure(maxSelect >= minSelect).IsTrue("The most choices must be at least the fewest choices.");

            Name = name.Trim();
            MinSelect = minSelect;
            MaxSelect = maxSelect;
        }

        public long MenuItemId { get; private set; }

        public string Name { get; private set; }

        public int MinSelect { get; private set; }

        public int MaxSelect { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual MenuItem MenuItem { get; private set; }

        public virtual IReadOnlyCollection<MenuModifierOption> Options => _options.AsReadOnly();

        public void Update(string name, int minSelect, int maxSelect)
        {
            DomainValidation<string>.Ensure(name, "Choice").IsNotNullOrWhiteSpace().HasMaxLength(50);
            DomainValidation<int>.Ensure(minSelect).IsGreaterThanOrEqualTo(0, "The fewest choices cannot be negative.");
            DomainValidation<int>.Ensure(maxSelect).IsGreaterThanOrEqualTo(1, "At least one choice must be allowed.");
            DomainValidation<bool>.Ensure(maxSelect >= minSelect).IsTrue("The most choices must be at least the fewest choices.");

            Name = name.Trim();
            MinSelect = minSelect;
            MaxSelect = maxSelect;
        }

        public void AddOption(MenuModifierOption option)
        {
            DomainValidation<MenuModifierOption>.Ensure(option).IsNotNull();
            DomainValidation<bool>.Ensure(_options.All(o => !string.Equals(o.Name, option.Name, StringComparison.OrdinalIgnoreCase)))
                .IsTrue("This choice already has an option with that name.");
            _options.Add(option);
        }

        public bool Contains(MenuModifierOption option) => _options.Contains(option);
    }
}
