using DineBook.Application.Security;
using DineBook.Domain.Enums;
using System;
using System.Globalization;
using System.Security.Claims;

namespace DineBook.Web.Admin.Infrastructure
{
    // The one place that reads the signed-in user from the sign-in claims.
    // Page code-behind uses the CurrentUser* properties of AppPageModel. Razor views cannot use those, so they call these methods.
    public static class CurrentUser
    {
        public static bool IsSignedIn(ClaimsPrincipal user) => user?.Identity?.IsAuthenticated == true;

        // The signed-in user's role. Null for an anonymous visitor, never a default role.
        public static UserRole? RoleName(ClaimsPrincipal user) =>
            IsSignedIn(user) && Enum.TryParse<UserRole>(user.FindFirstValue(ClaimTypes.Role), out var role)
                ? role
                : null;

        // The name shown in the sidebar and header. Falls back to the account name, then to a plain label.
        public static string DisplayName(ClaimsPrincipal user) =>
            user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? "Account";

        // The restaurant a customer account belongs to, from the sign-in claims. Null for other accounts.
        public static string RestaurantSlug(ClaimsPrincipal user) =>
            user.FindFirstValue(UserClaimsFactory.RestaurantSlugClaim);

        // The location a staff member or manager works at, from the sign-in claims. Null for other accounts.
        public static long? LocationId(ClaimsPrincipal user) =>
            long.TryParse(user.FindFirstValue(UserClaimsFactory.LocationIdClaim), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
                ? (long?)id
                : null;

        // The restaurant id on the sign-in claims. Null for admins and anonymous visitors.
        public static long? RestaurantId(ClaimsPrincipal user) =>
            long.TryParse(user.FindFirstValue(UserClaimsFactory.RestaurantIdClaim), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
                ? (long?)id
                : null;
    }
}