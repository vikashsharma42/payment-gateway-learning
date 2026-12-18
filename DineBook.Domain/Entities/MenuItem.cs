using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;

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

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Location Location { get; private set; }

        public virtual MenuCategory MenuCategory { get; private set; }

        private readonly List<OrderItem> _orderItems = [];
        public virtual IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();

        public void Update(string name, string description)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(description ?? string.Empty, nameof(description)).HasMaxLength(300);

            Name = name.Trim();
            Description = (description ?? string.Empty).Trim();
        }

        public void UpdatePrice(Money money)
        {
            DomainValidation<Money>.Ensure(money).IsNotNull();
            Price = money;
        }

        public void UpdateLogoStoragePath(string imageStoragePath)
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

        public void AddOrderItem(OrderItem orderItem)
        {
            DomainValidation<OrderItem>.Ensure(orderItem).IsNotNull();
            _orderItems.Add(orderItem);
        }
    }
}
