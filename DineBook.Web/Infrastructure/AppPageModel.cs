using DineBook.Application.Security;
using DineBook.Domain.Enums;
using DineBook.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;

namespace DineBook.Web.Infrastructure
{
    public abstract class AppPageModel : PageModel
    {
        private const string ToastKey = "Toast";

        protected long CurrentUserId { get; private set; }

        protected long CurrentUserRestaurantId { get; private set; }

        protected string CurrentUserEmail { get; private set; }

        protected string CurrentUserName { get; private set; }

        protected UserRole CurrentUserRole { get; private set; }

        protected bool IsAuthenticated { get; private set; }

        // True only when the signed-in account is a customer registered with this restaurant.
        // The sign-in cookie covers the whole site, so being signed in elsewhere must not open this restaurant's pages.
        protected bool IsCustomerOf(long restaurantId) =>
            IsAuthenticated
            && CurrentUserRole == UserRole.Customer
            && CurrentUserRestaurantId == restaurantId;

        /// <summary>
        /// Fills the current-user properties from the sign-in claims before the page handler runs.
        /// Anonymous requests keep the empty defaults, so no claim is read as null.
        /// </summary>
        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            base.OnPageHandlerExecuting(context);
            LoadCurrentUser();
        }

        private void LoadCurrentUser()
        {
            IsAuthenticated = User.Identity?.IsAuthenticated == true;

            if (!IsAuthenticated)
            {
                CurrentUserId = 0;
                CurrentUserRestaurantId = 0;
                CurrentUserEmail = string.Empty;
                CurrentUserName = string.Empty;
                CurrentUserRole = default;
                return;
            }

            CurrentUserId = long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : 0;
            CurrentUserRestaurantId = long.TryParse(User.FindFirstValue(UserClaimsFactory.RestaurantIdClaim), NumberStyles.Integer, CultureInfo.InvariantCulture, out var restId) ? restId : 0;

            CurrentUserEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            CurrentUserName = $"{User.FindFirstValue(ClaimTypes.GivenName)} {User.FindFirstValue(ClaimTypes.Surname)}".Trim();
            CurrentUserRole = Enum.TryParse<UserRole>(User.FindFirstValue(ClaimTypes.Role), out var role)
                ? role
                : default;
        }

        protected void ToastSuccess(string message) => SetToast("success", message);

        protected void ToastError(string message) => SetToast("danger", message);

        // Used by DomainErrorPageFilter: a business rule refused the post, so its message becomes the toast
        public void ReportBusinessRule(string message) => ToastError(message);

        protected void ToastWarning(string message) => SetToast("warning", message);

        private void SetToast(string type, string message) => TempData[ToastKey] = JsonSerializer.Serialize(new ToastMessage(type, message));

        // Where a signed-in user goes next. Every sign-in page uses this one rule.
        // A safe ReturnUrl wins. Admins go to their dashboard, staff and managers to the staff dashboard,
        // and customers to their restaurant. Null means there is nowhere to go, so the caller keeps the sign-in page.
        // For a customer, pass the location address they signed in from to land on that location.
        protected IActionResult RedirectAfterSignIn(UserRole role, string restaurantSlug, string returnUrl, string locationSlug = null)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            switch (role)
            {
                case UserRole.Admin:
                    return RedirectToPage("/Admin/Dashboard");
                case UserRole.Staff:
                case UserRole.Manager:
                    // The dashboard address needs both parts. Without them, return null so the caller shows its page.
                    if (string.IsNullOrEmpty(restaurantSlug) || string.IsNullOrEmpty(locationSlug))
                        return null;

                    return RedirectToPage("/Dashboard", new { slug = restaurantSlug, locationSlug });
                default:
                    if (string.IsNullOrEmpty(restaurantSlug))
                        return null;

                    return string.IsNullOrEmpty(locationSlug)
                        ? RedirectToPage("/Restaurants/Index", new { slug = restaurantSlug })
                        : RedirectToPage("/Restaurants/Location", new { slug = restaurantSlug, locationSlug });
            }
        }

        public const string RestaurantNotFoundMessage = "We couldn't find a restaurant at this address.";
        public const string LocationNotFoundMessage = "We couldn't find that location at this restaurant.";

        // The address does not resolve. Shows the reason as a toast and answers a plain 404.
        protected IActionResult NotFoundWithToast(string message)
        {
            ToastError(message);
            return NotFound();
        }

        // A page under /{slug}/... remembers that restaurant, so the header can link to it elsewhere.
        // Pages that answer "not found" do not count.
        public override void OnPageHandlerExecuted(PageHandlerExecutedContext context)
        {
            base.OnPageHandlerExecuted(context);

            if (context.Result is NotFoundResult)
                return;

            if (context.RouteData.Values.TryGetValue("slug", out var value)
                && value is string slug
                && RestaurantSlug.IsValid(slug))
            {
                RestaurantCookie.Remember(Response, slug);
            }
        }
    }

    // Read by _Layout.cshtml and shown by app.js
    public sealed record ToastMessage(string Type, string Message);
}
