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

        public LoginModel(IWebAuthenticationService authentication, ISecurityService security)
        {
            _authentication = authentication;
            _security = security;
        }

        [BindProperty]
        public InputModal Input { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Denied { get; set; }

        public IActionResult OnGet()
        {
            if (Denied)
                ToastWarning("This account doesn't have access to that page. Try signing in with a different account.");

            // Already signed in as an administrator: skip the form
            if (IsAuthenticated && CurrentUserRole == UserRole.Admin)
                return RedirectAfterSignIn(UserRole.Admin, null, ReturnUrl);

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
                ToastError("Too many unsuccessful sign-in attempts. Please wait 15 minutes and try again.");
                return Page();
            }

            var user = await _authentication.LoginAsync(Input.Email.Trim(), Input.Password, null, ct);
            if (user is null)
            {
                await _security.RecordAsync(SecurityEventKind.LoginFailed, address, agent, Request.Method, path, email,
                    "Wrong email or password", false, ct);
                ToastError("That email or password is not correct for an administrator account.");
                return Page();
            }

            ToastSuccess($"Welcome back, {user.FirstName}.");
            return RedirectAfterSignIn(user.Role, null, ReturnUrl) ?? Page();
        }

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
