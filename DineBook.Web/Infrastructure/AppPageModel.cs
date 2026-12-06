using DineBook.Application.Security;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.ValueObjects;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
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

        protected bool IsAdmin => IsAuthenticated && CurrentUserRole == UserRole.Admin;

        protected long UserId => CurrentUserId;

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
                    return RedirectToPage("/Staff/Dashboard");
                default:
                    if (string.IsNullOrEmpty(restaurantSlug))
                        return null;

                    return string.IsNullOrEmpty(locationSlug)
                        ? RedirectToPage("/Restaurants/Index", new { slug = restaurantSlug })
                        : RedirectToPage("/Restaurants/Location", new { slug = restaurantSlug, locationSlug });
            }
        }

        // The address names no restaurant (unknown slug, or a restaurant that is closed to the public).
        // Answers 404 with its own page, at the address that was asked for.
        protected IActionResult RestaurantNotFound() =>
            TenantNotFoundView("/Pages/Shared/_RestaurantNotFound.cshtml", null);

        // The restaurant exists but the address names none of its open locations.
        // Answers 404 with its own page, which links back to the restaurant.
        protected IActionResult LocationNotFound(Restaurant restaurant) =>
            TenantNotFoundView("/Pages/Shared/_LocationNotFound.cshtml", restaurant);

        // For a page that resolves the restaurant and then its location in one step and gets nothing back:
        // the restaurant is checked first, so a missing location is only reported for a restaurant that exists.
        protected IActionResult TenantNotFound(Restaurant restaurant) =>
            restaurant is null || !restaurant.IsActive
                ? RestaurantNotFound()
                : LocationNotFound(restaurant);

        private TenantNotFoundResult TenantNotFoundView(string viewName, Restaurant restaurant)
        {
            var viewData = new ViewDataDictionary(ViewData);
            viewData["RestaurantName"] = restaurant?.Name;
            viewData["RestaurantSlug"] = restaurant?.Slug;

            return new TenantNotFoundResult
            {
                ViewName = viewName,
                ViewData = viewData,
                TempData = TempData,
                StatusCode = StatusCodes.Status404NotFound
            };
        }

        // A page under /{slug}/... remembers that restaurant, so the header can link to it elsewhere.
        // Pages that answer "not found" do not count.
        public override void OnPageHandlerExecuted(PageHandlerExecutedContext context)
        {
            base.OnPageHandlerExecuted(context);

            if (context.Result is NotFoundResult or TenantNotFoundResult)
                return;

            if (context.RouteData.Values.TryGetValue("slug", out var value)
                && value is string slug
                && RestaurantSlug.IsValid(slug))
            {
                RestaurantCookie.Remember(Response, slug);
            }
        }
    }

    // The 404 page for a restaurant or location address that does not resolve (see AppPageModel.RestaurantNotFound).
    // A type of its own so OnPageHandlerExecuted can tell it apart and not remember an unknown restaurant.
    public sealed class TenantNotFoundResult : ViewResult
    {
    }

    // Read by _Layout.cshtml and shown by app.js
    public sealed record ToastMessage(string Type, string Message);
}
