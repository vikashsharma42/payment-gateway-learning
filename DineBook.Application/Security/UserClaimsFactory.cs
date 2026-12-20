using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using System.Collections.Generic;
using System.Globalization;
using System;
using System.Linq;
using System.Security.Claims;

namespace DineBook.Application.Security
{
    public static class UserClaimsFactory
    {
        // Restaurant the signed-in user works at or registered with. Absent for admins.
        public const string RestaurantIdClaim = "restaurant_id";

        // Address of that restaurant (its slug). The header uses it to tell whether this account belongs to the restaurant being viewed.
        public const string RestaurantSlugClaim = "restaurant_slug";
        public const string DefaultLocationSlugClaim = "location_slug";

        // The role of the login. Its role row must be loaded.
        public static UserRole RoleOf(ApplicationUser user) =>
            user.Roles.FirstOrDefault()?.Role ?? throw new InvalidOperationException("This login has no role.");

        public static IReadOnlyList<Claim> Create(ApplicationUser user, string restaurantSlug = null, string defaultLocationSlug = null)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.GivenName, user.FirstName),
                new(ClaimTypes.Surname, user.LastName),
                new(ClaimTypes.Role, RoleOf(user).ToString())
            };

            if (user.RestaurantId is { } restaurantId)
                claims.Add(new Claim(RestaurantIdClaim, restaurantId.ToString(CultureInfo.InvariantCulture)));

            if (!string.IsNullOrWhiteSpace(restaurantSlug))
                claims.Add(new Claim(RestaurantSlugClaim, restaurantSlug));

            if (!string.IsNullOrWhiteSpace(defaultLocationSlug))
                claims.Add(new Claim(DefaultLocationSlugClaim, defaultLocationSlug));

            return claims;
        }
    }
}
