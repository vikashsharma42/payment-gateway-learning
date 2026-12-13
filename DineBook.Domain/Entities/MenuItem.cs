using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;

namespace DineBook.Domain.Entities
{
    // A dish on one location's menu. Orders copy the name and price, so later edits do not change past orders.
    // Added through Restaurant.AddMenuItem.
    public class MenuItem : Entity, IAuditableEntity
    {
        // Required by EF Core
        private MenuItem()
        {
        }

        public MenuItem(string name, string description, decimal price, string imageUrl = null)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(description ?? string.Empty, nameof(description)).HasMaxLength(300);
            EnsurePrice(price);

            Name = name.Trim();
            Description = (description ?? string.Empty).Trim();
            Price = Money.Create(price);
            Category = string.Empty;
            ImageUrl = NormalizeImage(imageUrl);
            IsAvailable = true;
        }

        public long RestaurantId { get; internal set; }

        // The location whose menu lists this dish. The same dish at another location is a separate row.
        public long LocationId { get; internal set; }

        // Null for a dish without a category. Such dishes are listed under "Other".
        public long? MenuCategoryId { get; internal set; }

        public string Name { get; private set; }

        public string Description { get; private set; }

        // Filled in from the menu category when the item is added
        public string Category { get; private set; }

        // The category for display: "Other" when the dish has none
        public string DisplayCategory => string.IsNullOrWhiteSpace(Category) ? "Other" : Category;

        public Money Price { get; private set; }

        public string ImageUrl { get; private set; }

        public bool IsAvailable { get; private set; }

        // Set by Remove. Removed items stay in past orders, but are not offered on the menu.
        public DateTimeOffset? DeletedAt { get; private set; }

        public bool IsDeleted => DeletedAt is not null;

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; private set; }

        public virtual Location Location { get; private set; }

        public virtual MenuCategory MenuCategory { get; private set; }

        public void UpdateDetails(string name, string description)
        {
            DomainValidation<bool>.Ensure(IsDeleted).IsFalse("A removed menu item cannot be changed.");
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(description ?? string.Empty, nameof(description)).HasMaxLength(300);

            Name = name.Trim();
            Description = (description ?? string.Empty).Trim();
        }

        public void ChangePrice(decimal price)
        {
            EnsurePrice(price);
            Price = Money.Create(price);
        }

        public void ChangeImage(string imageUrl) => ImageUrl = NormalizeImage(imageUrl);

        public void SetAvailability(bool available)
        {
            DomainValidation<bool>.Ensure(IsDeleted).IsFalse("A removed menu item cannot be changed.");

            IsAvailable = available;
        }

        // Soft delete: the item is hidden from the menu and can no longer be ordered
        public void Remove()
        {
            if (IsDeleted)
                return;

            DeletedAt = DateTimeOffset.UtcNow;
            IsAvailable = false;
        }

        internal void SetCategoryName(string categoryName) => Category = categoryName;

        // ImageUrl is NOT NULL in the database, so a dish without a photo uses the placeholder image
        public const string PlaceholderImageUrl = "/img/dishes/default.webp";

        private static string NormalizeImage(string imageUrl)
        {
            var value = (imageUrl ?? string.Empty).Trim();
            DomainValidation<string>.Ensure(value, nameof(imageUrl)).HasMaxLength(100);

            return value.Length == 0 ? PlaceholderImageUrl : value;
        }

        private static void EnsurePrice(decimal price)
        {
            DomainValidation<decimal>.Ensure(price)
                .IsGreaterThan(0m, "Price must be greater than zero and at most 100000.")
                .IsLessThanOrEqualTo(100000m, "Price must be greater than zero and at most 100000.");

            // Whole paise: order lines then never need rounding that the bill does not show
            DomainValidation<bool>.Ensure(price == decimal.Round(price, 2, MidpointRounding.AwayFromZero))
                .IsTrue("Price can have at most 2 decimal places.");
        }
    }
}
