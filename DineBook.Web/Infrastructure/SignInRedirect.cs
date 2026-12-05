using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;

namespace DineBook.Web.Infrastructure
{
    // Where a visitor without access is sent to sign in. Used by the cookie handler for a missing session (denied: false)
    // and for an account that lacks the role (denied: true).
    //
    //   /Admin/... -> /admin/login
    //   anything else, restaurant known -> /{restaurant}/login, which forwards to /{restaurant}/{location}/login
    //   anything else, restaurant unknown -> "/", the page that explains how to open a restaurant's address
    //
    // The restaurant is the signed-in account's own, otherwise the one the visitor last opened (RestaurantCookie).
    public static class SignInRedirect
    {
        public static string Url(HttpRequest request, bool denied)
        {
            var returnUrl = Uri.EscapeDataString(request.PathBase + request.Path + request.QueryString);
            var deniedPart = denied ? "&Denied=true" : string.Empty;

            if (request.Path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase))
                return $"{request.PathBase}/admin/login?ReturnUrl={returnUrl}{deniedPart}";

            var slug = CurrentUser.RestaurantSlug(request.HttpContext.User) ?? RestaurantCookie.Recall(request);
            if (string.IsNullOrEmpty(slug))
                return request.PathBase + "/";

            // Keep the location in the address when the page was opened under this same restaurant's slug
            var routeSlug = request.HttpContext.GetRouteValue("slug") as string;
            var locationSlug = string.Equals(routeSlug, slug, StringComparison.OrdinalIgnoreCase)
                ? request.HttpContext.GetRouteValue("locationSlug") as string
                : null;
            var locationPart = string.IsNullOrEmpty(locationSlug) ? string.Empty : "/" + Uri.EscapeDataString(locationSlug);

            return $"{request.PathBase}/{slug}{locationPart}/login?ReturnUrl={returnUrl}{deniedPart}";
        }
    }
}