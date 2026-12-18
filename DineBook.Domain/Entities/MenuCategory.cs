using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;

namespace DineBook.Domain.Entities
{
    public class MenuCategory : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private MenuCategory()
        {
        }

        public MenuCategory(string name)
        {
            DomainValidation<string>.Ensure(name, "Category").IsNotNullOrWhiteSpace().HasMaxLength(50);
            Name = name.Trim();
        }

        public long LocationId { get; private set; }

        public string Name { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; private set; }

        public virtual Location Location { get; private set; }

        private readonly List<MenuItem> _menuItems = [];
        public virtual IReadOnlyCollection<MenuItem> MenuItems => _menuItems.AsReadOnly();

        public void Update(string name)
        {
            DomainValidation<string>.Ensure(name, "Category").IsNotNullOrWhiteSpace().HasMaxLength(50);
            Name = name.Trim();
        }

        public void AddMenuItem(MenuItem menuItem)
        {
            DomainValidation<MenuItem>.Ensure(menuItem).IsNotNull();
            _menuItems.Add(menuItem);
        }
    }
}
