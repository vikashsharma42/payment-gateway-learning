using DineBook.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    public interface IWebAuthenticationService
    {
        /// <summary>
        /// Signs in a user. Customers and staff sign in within one restaurant (restaurantId).
        /// Admins are platform-wide: pass null.
        /// </summary>
        Task<ApplicationUser> LoginAsync(string email, string password, long? restaurantId, CancellationToken ct = default);

        /// <summary>
        /// Loads the account for an email in one restaurant (or the platform, when restaurantId is null), with its roles.
        /// </summary>
        Task<ApplicationUser> FindAccountAsync(string email, long? restaurantId, CancellationToken ct = default);

        /// <summary>
        /// Checks the password for an account from FindAccountAsync and issues the cookie. A null account returns null.
        /// </summary>
        Task<ApplicationUser> SignInAsync(ApplicationUser user, string password, CancellationToken ct = default);

        Task LogoutAsync(CancellationToken ct = default);
    }
}