using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class MenuItem : Entity, IAuditableEntity
    {
        public const string PlaceholderImageUrl = "/img/dishes/default.webp";

        // Used by EF Core when it loads the row; values are set from the mapped columns
        private MenuItem()
        {
        }

        public MenuItem(string name, string description, decimal price)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(description ?? string.Empty, nameof(description)).HasMaxLength(300);

            Name = name.Trim();
            Description = (description ?? string.Empty).Trim();
            Price = new Money(price, Money.DefaultCurrency);
            ImageUrl = PlaceholderImageUrl;
            IsAvailable = true;
        }

        public long LocationId { get; private set; }

        public long? MenuCategoryId { get; private set; }

        public string Name { get; private set; }

        public string Description { get; private set; }

        public Money Price { get; private set; }

        public string ImageUrl { get; private set; }

        public bool IsAvailable { get; private set; }

        public bool IsVegetarian { get; private set; }

        public bool IsVegan { get; private set; }

        public bool IsGlutenFree { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Location Location { get; private set; }

        public virtual MenuCategory MenuCategory { get; private set; }

        private readonly List<OrderItem> _orderItems = [];
        public virtual IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();

        private readonly List<MenuItemVariant> _variants = [];
        public virtual IReadOnlyCollection<MenuItemVariant> Variants => _variants.AsReadOnly();

        private readonly List<MenuModifierGroup> _modifierGroups = [];
        public virtual IReadOnlyCollection<MenuModifierGroup> ModifierGroups => _modifierGroups.AsReadOnly();

        private readonly List<MenuItemAvailability> _availabilities = [];
        public virtual IReadOnlyCollection<MenuItemAvailability> Availabilities => _availabilities.AsReadOnly();

        public void Update(string name, string description)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(description ?? string.Empty, nameof(description)).HasMaxLength(300);

            Name = name.Trim();
            Description = description?.Trim();
        }

        public void UpdatePrice(Money money)
        {
            DomainValidation<Money>.Ensure(money).IsNotNull();
            Price = money;
        }

        public void UpdateImage(string imageStoragePath)
        {
            DomainValidation<string>.Ensure(imageStoragePath).IsNotNullOrEmpty().HasMaxLength(100);
            ImageUrl = imageStoragePath;
        }

        // Moves the dish to another category of the same location
        public void MoveTo(MenuCategory category)
        {
            DomainValidation<MenuCategory>.Ensure(category).IsNotNull();
            DomainValidation<bool>.Ensure(category.LocationId == LocationId).IsTrue("A dish can only move to a category at its own location.");

            MenuCategory = category;
            MenuCategoryId = category.Id;
        }

        public void SetAvailability(bool available)
        {
            IsAvailable = available;
        }

        public void SetDietary(bool vegetarian, bool vegan, bool glutenFree)
        {
            DomainValidation<bool>.Ensure(!vegan || vegetarian).IsTrue("A vegan dish is also vegetarian.");

            IsVegetarian = vegetarian;
            IsVegan = vegan;
            IsGlutenFree = glutenFree;
        }

        public void AddVariant(MenuItemVariant variant)
        {
            DomainValidation<MenuItemVariant>.Ensure(variant).IsNotNull();
            DomainValidation<bool>.Ensure(_variants.All(v => !string.Equals(v.Name, variant.Name, StringComparison.OrdinalIgnoreCase))).IsTrue("This dish already has a size with that name.");
            _variants.Add(variant);
        }

        public void AddModifierGroup(MenuModifierGroup group)
        {
            DomainValidation<MenuModifierGroup>.Ensure(group).IsNotNull();
            DomainValidation<bool>.Ensure(_modifierGroups.All(g => !string.Equals(g.Name, group.Name, StringComparison.OrdinalIgnoreCase)))
                .IsTrue("This dish already has a choice with that name.");
            _modifierGroups.Add(group);
        }

        public void AddAvailability(MenuItemAvailability availability)
        {
            DomainValidation<MenuItemAvailability>.Ensure(availability).IsNotNull();
            _availabilities.Add(availability);
        }

        // With no availability windows the dish is served at all times
        public bool IsAvailableAt(DateTime nowLocal)
        {
            if (_availabilities.Count == 0)
                return true;

            var time = TimeOnly.FromDateTime(nowLocal);
            return _availabilities.Any(a => a.Covers(nowLocal.DayOfWeek, time));
        }

        // The rules for ordering this dish: it is available, the size is valid, and every choice is within its limits
        public void EnsureCanOrder(DateTime nowLocal, MenuItemVariant variant, IReadOnlyList<MenuModifierOption> options)
        {
            DomainValidation<bool>.Ensure(IsAvailable).IsTrue($"{Name} is not available right now.");
            DomainValidation<bool>.Ensure(IsAvailableAt(nowLocal)).IsTrue($"{Name} is not served at this time.");

            if (_variants.Count > 0)
            {
                DomainValidation<bool>.Ensure(variant is not null && _variants.Contains(variant)).IsTrue($"Choose a size for {Name}.");
                DomainValidation<bool>.Ensure(variant.IsAvailable).IsTrue($"{Name} ({variant.Name}) is not available right now.");
            }
            else
            {
                DomainValidation<bool>.Ensure(variant is null).IsTrue($"{Name} has no sizes.");
            }

            var chosen = options ?? Array.Empty<MenuModifierOption>();
            foreach (var group in _modifierGroups)
            {
                var count = chosen.Count(group.Contains);
                DomainValidation<bool>.Ensure(count >= group.MinSelect && count <= group.MaxSelect)
                    .IsTrue($"Choose between {group.MinSelect} and {group.MaxSelect} options for {group.Name}.");
            }
            DomainValidation<bool>.Ensure(chosen.All(o => _modifierGroups.Any(g => g.Contains(o))))
                .IsTrue("A selected option does not belong to this dish.");
        }

        public void AddOrderItem(OrderItem orderItem)
        {
            DomainValidation<OrderItem>.Ensure(orderItem).IsNotNull();
            _orderItems.Add(orderItem);
        }
    }
}
