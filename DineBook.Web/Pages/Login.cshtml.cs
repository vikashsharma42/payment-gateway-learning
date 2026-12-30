using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace DineBook.Web.Pages
{
    public class LoginModel : AppPageModel
    {
        private readonly IWebAuthenticationService _authentication;
        private readonly ISecurityService _security;
        private readonly ApplicationDbContext _db;

        public LoginModel(IWebAuthenticationService authentication, ISecurityService security, ApplicationDbContext db)
        {
            _authentication = authentication;
            _security = security;
            _db = db;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Please enter your email")]
            [EmailAddress(ErrorMessage = "Invalid email")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Please enter your password")]
            public string Password { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated && HasAdminAccess())
            {
                return RedirectToPage("/Admin/Dashboard");
            }

            var (isValid, _) = await ResolveLocationAsync();
            if (!isValid)
            {
                ToastError("This login link is not valid.");
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            var (isValid, location) = await ResolveLocationAsync();
            if (!isValid)
            {
                ToastError("This login link is not valid.");
                return Page();
            }

            var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;

            // Brute-force protection: repeated failures for this account or address pause sign-in
            if (await _security.IsSignInLockedAsync(Input.Email, ip))
            {
                await RecordSignInEventAsync(SecurityEventKind.LoginLocked, Input.Email, "Sign-in paused after repeated failures", blocked: true);

                ToastError("Too many failed sign-in attempts. Wait 15 minutes, then try again.");
                return Page();
            }

            var restaurantId = location?.RestaurantId;
            var email = Input.Email.Trim().ToLowerInvariant();

            // Find the account first so an inactive user gets their own message
            var account = await _db.ApplicationUsers.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == email && u.RestaurantId == restaurantId);

            if (account is not null && account.Status != Status.Active)
            {
                await RecordSignInEventAsync(SecurityEventKind.LoginFailed, Input.Email, "Inactive account", blocked: false);

                ToastError("Your account is inactive. Please contact the administrator.");
                return Page();
            }

            // Checks the password and issues the cookie. Returns null on any other failure.
            var user = await _authentication.LoginAsync(Input.Email, Input.Password, restaurantId);

            if (user is null)
            {
                await RecordSignInEventAsync(SecurityEventKind.LoginFailed, Input.Email,
                    "Wrong email or password", blocked: false);

                ToastError("The email or password you entered is incorrect. Please check your credentials.");
                return Page();
            }

            ToastSuccess($"Welcome back, {user.FirstName} {user.LastName}.");

            return RedirectAfterSignIn(UserClaimsFactory.RoleOf(user), location?.RestaurantSlug, returnUrl, location?.LocationSlug)
                ?? Page();
        }

        // Records a sign-in event using this request's address, user agent, method and path
        private Task RecordSignInEventAsync(SecurityEventKind kind, string email, string detail, bool blocked)
        {
            var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
            var agent = Request.Headers["User-Agent"].ToString();

            return _security.RecordAsync(kind, ip, agent, Request.Method, Request.Path, email, detail, blocked);
        }

        // The sign-in location, read from /Login?slug=downtown-branch.
        // Empty for platform admins. Staff and managers must use their location's link.
        private sealed record LocationContext(long RestaurantId, string RestaurantSlug, string LocationSlug);

        private async Task<(bool IsValid, LocationContext Location)> ResolveLocationAsync()
        {
            var slug = Request.Query["slug"].ToString().Trim().ToLowerInvariant();

            if (string.IsNullOrEmpty(slug))
                return (true, null);

            var location = await _db.Locations.AsNoTracking()
                .Where(l => l.Slug == slug)
                .Select(l => new LocationContext(l.RestaurantId, l.Restaurant.Slug, l.Slug))
                .FirstOrDefaultAsync();

            return location is null ? (false, null) : (true, location);
        }

        private bool HasAdminAccess() => User.IsInRole(UserRole.Admin.ToString());
    }
}