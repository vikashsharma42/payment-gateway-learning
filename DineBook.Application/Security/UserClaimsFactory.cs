using DineBook.Domain;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using PhoneNumbers;
using System;
using System.Collections.Generic;
using System.Globalization;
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

        // The location a staff member or manager works at (their one location). Absent for other accounts.
        public const string LocationIdClaim = "location_id";

        // The role of the login. Its role row must be loaded.
        public static UserRole RoleOf(ApplicationUser user) =>
            user.Roles.FirstOrDefault()?.Role ?? throw new InvalidOperationException("This login has no role.");

        public static IReadOnlyList<Claim> Create(ApplicationUser user, string restaurantSlug = null, string defaultLocationSlug = null, long? locationId = null)
        {
            var phoneNumberUtil = PhoneNumberUtil.GetInstance();
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.GivenName, user.FirstName),
                new(ClaimTypes.Surname, user.LastName),
                new(ClaimTypes.Role, RoleOf(user).ToString()),

                new Claim(Constants.FirstNameClaimType, user.FirstName) ,
                new Claim(Constants.LastNameClaimType, user.LastName),
                new Claim(Constants.AdminUserIdClaimType, user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(Constants.EmailClaimType, user.Email),
               // new Claim(Constants.MobileNumberClaimType, user.Phone != null ? phoneNumberUtil.Format(phoneNumberUtil.Parse(user.Phone, "IN"), PhoneNumberFormat.INTERNATIONAL) : null),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture))
            };

            if (!string.IsNullOrWhiteSpace(user.Phone))
                claims.Add(new Claim(Constants.MobileNumberClaimType, phoneNumberUtil.Format(phoneNumberUtil.Parse(user.Phone, "IN"), PhoneNumberFormat.INTERNATIONAL)));

            //if (user.PhotoStoragePath != null)
            //{
            //    claims.AddClaim(new Claim(Constants.ProfilePictureClaimType, user.PhotoStoragePath));
            //}

            if (user.RestaurantId is { } restaurantId)
                claims.Add(new Claim(RestaurantIdClaim, restaurantId.ToString(CultureInfo.InvariantCulture)));

            if (!string.IsNullOrWhiteSpace(restaurantSlug))
                claims.Add(new Claim(RestaurantSlugClaim, restaurantSlug));

            if (!string.IsNullOrWhiteSpace(defaultLocationSlug))
                claims.Add(new Claim(DefaultLocationSlugClaim, defaultLocationSlug));

            if (locationId is { } signedInLocation)
                claims.Add(new Claim(LocationIdClaim, signedInLocation.ToString(CultureInfo.InvariantCulture)));

            return claims;
        }
    }
}
