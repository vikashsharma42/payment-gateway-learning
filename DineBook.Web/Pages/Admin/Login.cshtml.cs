using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // /admin/login: the only sign-in for administrators. Customers, staff and managers sign in at their restaurant's address.
    [EnableRateLimiting("auth")]
    public class LoginModel : SignInPageModel
    {
        public LoginModel(IWebAuthenticationService authentication, ISecurityService security)
            : base(authentication, security)
        {
        }

        public IActionResult OnGet()
        {
            WarnIfDenied();

            // Already signed in as an administrator: skip the form
            if (IsAdmin)
                return RedirectAfterSignIn(UserRole.Admin, null, null, ReturnUrl);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Page();

            // Administrators are looked up platform-wide (no restaurant)
            var user = await TrySignInAsync(null, "That email or password is not correct for an administrator account.", ct);
            if (user is null)
                return Page();

            return RedirectAfterSignIn(user.Role, null, null, ReturnUrl);
        }
    }
}
