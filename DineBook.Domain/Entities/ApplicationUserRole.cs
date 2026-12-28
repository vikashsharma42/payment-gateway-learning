using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;

namespace DineBook.Domain.Entities
{
    // The role of one login: Customer, Staff, Manager or Admin. Staff and managers also have one location.
    // Set by ApplicationUser.AddRole. Foreign keys are never passed to the constructor.
    public class ApplicationUserRole : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private ApplicationUserRole()
        {
        }

        public ApplicationUserRole(UserRole role)
        {
            DomainValidation<UserRole>.Ensure(role).IsDefinedEnum();
            Role = role;
        }

        public long ApplicationUserId { get; private set; }

        public UserRole Role { get; private set; }

        // Only staff and managers have a location. Null for customers and admins.
        public long? LocationId { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual ApplicationUser ApplicationUser { get; private set; }

        public virtual Location Location { get; private set; }

        // Called by ApplicationUser.AddRole. A customer's login must have a stored phone number.
        internal void AttachTo(ApplicationUser user)
        {
            DomainValidation<ApplicationUser>.Ensure(user).IsNotNull();

            if (Role == UserRole.Customer)
            {
                DomainValidation<string>.Ensure(user.Phone, "Phone").IsNotNullOrWhiteSpace("A phone number is required for customers.");
                PhoneNumbers.EnsureStored(user.CountryCode, user.Phone);
            }
        }

        // Changes a staff member between Staff and Manager. Customers and admins keep their role.
        public void ChangeRole(UserRole role)
        {
            DomainValidation<bool>.Ensure(Role == UserRole.Staff || Role == UserRole.Manager).IsTrue("Only staff and managers can change role.");
            DomainValidation<bool>.Ensure(role == UserRole.Staff || role == UserRole.Manager).IsTrue("Choose Staff or Manager.");

            Role = role;
        }

        // Called by Location.AddStaff. Only staff and managers work at a location.
        internal void AssignLocation(Location location)
        {
            DomainValidation<Location>.Ensure(location).IsNotNull();
            DomainValidation<bool>.Ensure(Role == UserRole.Staff || Role == UserRole.Manager).IsTrue("Only staff and managers work at a location.");

            LocationId = location.Id;
        }
    }
}
