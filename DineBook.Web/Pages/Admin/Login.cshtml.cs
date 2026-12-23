using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // /admin/login: the only sign-in for administrators (looked up platform-wide, no restaurant).
    // Customers, staff and managers sign in at their restaurant's address (Restaurants/LocationLogin).
    [EnableRateLimiting("auth")]
    public class LoginModel : AppPageModel
    {
        private readonly IWebAuthenticationService _authentication;
        private readonly ISecurityService _security;
        private readonly IReservationService _reservations;

        public LoginModel(IWebAuthenticationService authentication, ISecurityService security, IReservationService reservations)
        {
            _authentication = authentication;
            _security = security;
            _reservations = reservations;
        }

        [BindProperty]
        public InputModal Input { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Denied { get; set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            if (Denied)
                ToastWarning("This account does not have access to that page. Sign in with a different account.");

            // Already signed in: skip the form and go to the page for the account's role.
            // Administrators go to their dashboard. Customers go to their restaurant, staff and managers to the staff dashboard.
            if (IsAuthenticated)
            {
                if (CurrentUserRole == UserRole.Admin)
                    return RedirectAfterSignIn(UserRole.Admin, string.Empty, ReturnUrl, string.Empty);

                var restaurant = CurrentUserRestaurantId == 0
                    ? null
                    : await _reservations.GetRestaurantAsync(CurrentUserRestaurantId, ct);

                var redirect = RedirectAfterSignIn(CurrentUserRole, restaurant?.Slug, ReturnUrl, string.Empty);
                if (redirect is not null)
                    return redirect;
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Page();

            var email = Input.Email.Trim().ToLowerInvariant();
            var address = ClientInfo.Address(HttpContext);
            var agent = ClientInfo.Agent(HttpContext);
            var path = Request.Path.Value ?? string.Empty;

            // Brute-force protection: repeated failures for this account or address pause sign-in for a while
            if (await _security.IsSignInLockedAsync(email, address, ct))
            {
                await _security.RecordAsync(SecurityEventKind.LoginLocked, address, agent, Request.Method, path, email,
                    "Sign-in paused after repeated failures", true, ct);
                ToastError("Too many failed sign-in attempts. Wait 15 minutes, then try again.");
                return Page();
            }

            var user = await _authentication.LoginAsync(Input.Email.Trim(), Input.Password, null, ct);
            if (user is null)
            {
                await _security.RecordAsync(SecurityEventKind.LoginFailed, address, agent, Request.Method, path, email,
                    "Wrong email or password", false, ct);
                ToastError("The email or password is incorrect.");
                return Page();
            }

            ToastSuccess($"Welcome back, {user.FirstName}.");
            return RedirectAfterSignIn(UserClaimsFactory.RoleOf(user), string.Empty, ReturnUrl, string.Empty) ?? Page();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            [Required(ErrorMessage = "Enter your email.")]
            [EmailAddress(ErrorMessage = "Enter a valid email.")]
            [StringLength(254)]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Enter your password.")]
            [StringLength(128)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }
        }
    }
}