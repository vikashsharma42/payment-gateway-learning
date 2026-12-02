using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Infrastructure
{
    // What both sign-in pages share: the email and password fields, the brute-force lock and the failed-attempt log.
    //   /{slug}/{locationSlug}/login   customers, staff and managers of that restaurant
    //   /admin/login                   administrators
    public abstract class SignInPageModel : AppPageModel
    {
        private readonly IWebAuthenticationService _authentication;
        private readonly ISecurityService _security;

        protected SignInPageModel(IWebAuthenticationService authentication, ISecurityService security)
        {
            _authentication = authentication;
            _security = security;
        }

        // The shared sign-in fields (email and password) and their rules
        [BindProperty]
        public CredentialsInput Input { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Denied { get; set; }

        // Shown as a toast at the top of the page, like the other messages
        protected void WarnIfDenied()
        {
            if (Denied)
                ToastWarning("This account doesn't have access to that page. Try signing in with a different account.");
        }

        // Signs the account in. Null means it failed: the toast is already set, so the caller shows the page again.
        // Administrators have no restaurant (null). Everyone else signs in within one restaurant.
        protected async Task<ApplicationUser> TrySignInAsync(long? restaurantId, string wrongCredentialsMessage, CancellationToken ct)
        {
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
                return null;
            }

            var user = await _authentication.LoginAsync(Input.Email.Trim(), Input.Password, restaurantId, ct);

            if (user is null)
            {
                await _security.RecordAsync(SecurityEventKind.LoginFailed, address, agent, Request.Method, path, email,
                    "Wrong email or password", false, ct);
                ToastError(wrongCredentialsMessage);
                return null;
            }

            ToastSuccess($"Welcome back, {user.FirstName}.");
            return user;
        }
    }
}
