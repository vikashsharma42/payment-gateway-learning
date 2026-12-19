using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{
    // A user's role at one restaurant. Admins belong to no restaurant, so they have no membership.
    public class RestaurantMembership : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private RestaurantMembership()
        {
        }

        public RestaurantMembership(long applicationUserId, long restaurantId, UserRole role)
        {
            DomainValidation<long>.Ensure(applicationUserId).IsGreaterThan(0, "A membership needs a user.");
            DomainValidation<long>.Ensure(restaurantId).IsGreaterThan(0, "A membership needs a restaurant.");
            DomainValidation<bool>.Ensure(role != UserRole.Admin).IsTrue("An administrator has no restaurant membership.");

            ApplicationUserId = applicationUserId;
            RestaurantId = restaurantId;
            Role = role;
        }

        public long ApplicationUserId { get; private set; }

        public long RestaurantId { get; private set; }

        public UserRole Role { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }
    }
}
