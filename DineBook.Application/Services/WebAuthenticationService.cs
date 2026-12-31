
using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class WebAuthenticationService : IWebAuthenticationService
    {
        private static readonly Lazy<string> UnknownAccountHash = new(() => new PasswordHasher().Hash(Guid.NewGuid().ToString("N")));

        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _hasher;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public WebAuthenticationService(ApplicationDbContext db, IPasswordHasher hasher, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _hasher = hasher;
            _httpContextAccessor = httpContextAccessor;
        }

        // Loads the account once, with its roles, so the page can check it before the password and the sign-in reuse it.
        // The same email can belong to different restaurants, so a restaurant must be named.
        // Admins have no restaurant and are looked up platform-wide.
        public async Task<ApplicationUser> FindAccountAsync(string email, long? restaurantId, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);

            var normalizedEmail = email.Trim().ToLowerInvariant();

            return restaurantId is null
                ? await _db.ApplicationUsers.AsNoTracking().Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == normalizedEmail && u.RestaurantId == null, ct)
                : await _db.ApplicationUsers.AsNoTracking().Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == normalizedEmail && u.RestaurantId == restaurantId.Value, ct);
        }

        public async Task<ApplicationUser> LoginAsync(string email, string password, long? restaurantId, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            ApplicationUser account = await FindAccountAsync(email, restaurantId, ct);

            return await SignInAsync(account, password, ct);
        }

        // Checks the password for an account already loaded by FindAccountAsync, and issues the cookie.
        // A null user (unknown email) does the same hashing work, then returns null.
        public async Task<ApplicationUser> SignInAsync(ApplicationUser user, string password, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            if (user is null)
            {
                // Same hashing work as a real account, so the response time does not show which emails have an account
                _hasher.Verify(password, UnknownAccountHash.Value);
                return null;
            }

            var passwordValid = _hasher.Verify(password, user.PasswordHash);

            if (!passwordValid || user.Status != Status.Active)
                return null;

            // The address of the account's own restaurant and, for staff, their one location, so the header can tell where this account belongs
            var locationId = user.Roles.FirstOrDefault()?.LocationId;

            var data = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == user.RestaurantId)
                .Select(r => new
                {
                    RestaurantSlug = r.Slug,
                    LocationSlug = r.Locations.Where(l => l.Id == locationId).Select(l => l.Slug).FirstOrDefault()
                })
                .FirstOrDefaultAsync(ct);

            // Generate user claims.
            var claims = UserClaimsFactory.Create(user, data?.RestaurantSlug, data?.LocationSlug, locationId);

            // Create identity.
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            // Create principal.
            var principal = new ClaimsPrincipal(identity);

            var context = _httpContextAccessor.HttpContext ?? throw new InvalidOperationException("HTTP context is unavailable.");

            // Issue authentication cookie.
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return user;
        }

        public async Task LogoutAsync(CancellationToken ct = default)
        {
            // SignOutAsync takes no token, so honour cancellation before starting
            ct.ThrowIfCancellationRequested();

            var context = _httpContextAccessor.HttpContext ?? throw new InvalidOperationException("HTTP context is unavailable.");

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
