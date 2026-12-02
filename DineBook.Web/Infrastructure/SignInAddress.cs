using DineBook.Domain.ValueObjects;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using System;
using System.Collections.Generic;

namespace DineBook.Web.Infrastructure
{
    // Where a visitor who is not signed in (or not allowed in) is sent, chosen from the address they asked for:
    //   /admin/...                   /admin/login
    //   /{slug}/{locationSlug}/...   /{slug}/{locationSlug}/login
    //   /{slug}/...                  /{slug}/login, which forwards to the restaurant's default location
    //   /staff, /manager, /customer  the restaurant remembered from the last visit, else the home page
    public static class SignInAddress
    {
        private static readonly string[] AreaPages = { "staff", "manager", "customer" };

        public static string For(HttpRequest request, bool denied)
        {
            var segments = (request.Path.Value ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
            var first = segments.Length > 0 ? segments[0] : string.Empty;

            string target;
            if (string.Equals(first, "admin", StringComparison.OrdinalIgnoreCase))
            {
                target = "/Admin/Login";
            }
            else if (Array.Exists(AreaPages, p => string.Equals(p, first, StringComparison.OrdinalIgnoreCase)))
            {
                var remembered = RestaurantCookie.Recall(request);
                if (remembered is null)
                    return "/";

                target = $"/{remembered}/Login";
            }
            else if (RestaurantSlug.IsValid(first.ToLowerInvariant()))
            {
                var slug = first.ToLowerInvariant();
                target = segments.Length >= 3 && RestaurantSlug.IsValid(segments[1].ToLowerInvariant())
                    ? $"/{slug}/{segments[1].ToLowerInvariant()}/login"
                    : $"/{slug}/Login";
            }
            else
            {
                return "/";
            }

            var query = new Dictionary<string, string>();
            if (HttpMethods.IsGet(request.Method))
                query["ReturnUrl"] = request.PathBase + request.Path + request.QueryString;
            if (denied)
                query["Denied"] = "true";

            return QueryHelpers.AddQueryString(target, query);
        }
    }
}
