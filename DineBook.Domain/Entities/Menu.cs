using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // A named menu of a location, such as Breakfast, Lunch or Dinner
    public class Menu : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private Menu()
        {
        }

        public Menu(string name)
        {
            DomainValidation<string>.Ensure(name, "Menu").IsNotNullOrWhiteSpace().HasMaxLength(50);
            Name = name.Trim();
        }

        public long LocationId { get; private set; }

        public string Name { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Location Location { get; private set; }

        private readonly List<MenuCategory> _categories = [];
        public virtual IReadOnlyCollection<MenuCategory> Categories => _categories.AsReadOnly();

        public void AddCategory(MenuCategory category)
        {
            DomainValidation<MenuCategory>.Ensure(category).IsNotNull();
            DomainValidation<bool>.Ensure(Location is not null && ReferenceEquals(category.Location, Location)).IsTrue("A category must belong to the same location as its menu.");
            DomainValidation<bool>.Ensure(_categories.All(c => !string.Equals(c.Name, category.Name, StringComparison.OrdinalIgnoreCase))).IsTrue("This menu already has a category with that name.");
            _categories.Add(category);
        }

        public void Update(string name)
        {
            DomainValidation<string>.Ensure(name, "Menu").IsNotNullOrWhiteSpace().HasMaxLength(50);
            Name = name.Trim();
        }
    }
}
