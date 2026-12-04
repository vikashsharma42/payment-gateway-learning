using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;

namespace DineBook.Domain.Entities
{
    // A section of one location's menu, such as "Starters". Each location has its own menu.
    // Added through Restaurant.AddMenuCategory.
    public class MenuCategory : Entity, IAuditableEntity
    {
        public MenuCategory(string name)
        {
            DomainValidation<string>.Ensure(name, "Category").IsNotNullOrWhiteSpace().HasMaxLength(50);

            Name = name.Trim();
        }

        public long RestaurantId { get; internal set; }

        // The location whose menu this category belongs to
        public long LocationId { get; internal set; }

        public string Name { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; private set; }

        public virtual Location Location { get; private set; }

        private readonly List<MenuItem> _menuItems = [];
        public IReadOnlyCollection<MenuItem> MenuItems => _menuItems.AsReadOnly();

        public void Rename(string name)
        {
            DomainValidation<string>.Ensure(name, "Category").IsNotNullOrWhiteSpace().HasMaxLength(50);
            Name = name.Trim();

            // Dishes copy the category name for display, so keep their copy in step
            foreach (var item in _menuItems)
                item.SetCategoryName(Name);
        }

        internal void RemoveMenuItem(MenuItem menuItem)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();
            _menuItems.Remove(menuItem);
        }

        internal void AddMenuItem(MenuItem menuItem)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();
            menuItem.SetCategoryName(Name);
            _menuItems.Add(menuItem);
        }
    }
}
