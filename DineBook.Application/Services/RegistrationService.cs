using DineBook.Application.Paging;
using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class RegistrationService : IRegistrationService
    {

        // Roles an admin can assign. Customers sign up themselves.
        private static readonly UserRole[] StaffRoles = { UserRole.Staff, UserRole.Manager, UserRole.Admin };

        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _hasher;

        public RegistrationService(ApplicationDbContext db, IPasswordHasher hasher)
        {
            _db = db;
            _hasher = hasher;
        }

        public async Task<ApplicationUser> RegisterCustomerAsync(CustomerRegistrationRequest request, CancellationToken ct = default)
        {
            // A customer registers with one active restaurant and can then book at any of its locations
            var restaurantOpen = await _db.Restaurants.AnyAsync(r => r.Id == request.RestaurantId && r.Status == RestaurantStatus.Active, ct);
            if (!restaurantOpen)
                throw new DomainException("Choose a restaurant to register with.");

            var email = EmailText.Normalize(request.Email);
            await EnsureEmailFreeAsync(email, request.RestaurantId, ct);

            // Stored form: dial code + national number, digits only. The web layer resolves what the guest typed.
            var phone = ApplicationUser.NormalizePhone(request.Phone);

            // Phone is unique per restaurant, so the same number can register at another restaurant
            if (await _db.ApplicationUsers.AnyAsync(u => u.RestaurantId == request.RestaurantId && u.Phone == phone, ct))
                throw new DomainException("An account already exists for this phone number at this restaurant.");

            var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == request.RestaurantId, ct)
                ?? throw new DomainException("Restaurant not found.");

            var user = new ApplicationUser(
                email,
                _hasher.Hash(request.Password),
                request.FirstName,
                request.LastName,
                request.CountryCode,
                phone);

            // The restaurant sets the login's restaurant; the login sets its role (and checks the phone)
            restaurant.AddUser(user);
            user.AddRole(new ApplicationUserRole(UserRole.Customer));

            _db.ApplicationUsers.Add(user);
            await SaveAsync(ct);

            return user;
        }

        public async Task<ApplicationUser> CreateStaffUserAsync(StaffUserRequest request, CancellationToken ct = default)
        {
            if (!StaffRoles.Contains(request.Role))
                throw new DomainException("Choose Staff, Manager or Admin.");

            var email = EmailText.Normalize(request.Email);

            // Staff and managers work at one location of a restaurant. Admins are not tied to one.
            var restaurantId = request.Role == UserRole.Admin ? (long?)null : request.RestaurantId;
            if (restaurantId is null && request.Role != UserRole.Admin)
                throw new DomainException("Choose the restaurant for this staff member.");

            if (restaurantId is not null && !await _db.Restaurants.AnyAsync(r => r.Id == restaurantId.Value, ct))
                throw new DomainException("Restaurant not found.");

            var locationId = request.Role == UserRole.Admin ? (long?)null : request.LocationId;
            if (locationId is null && request.Role != UserRole.Admin)
                throw new DomainException("Choose the location for this staff member.");

            var location = locationId is null ? null
                : await _db.Locations.FirstOrDefaultAsync(l => l.Id == locationId.Value, ct)
                    ?? throw new DomainException("Location not found.");

            if (location is not null && location.RestaurantId != restaurantId)
                throw new DomainException("That location is not at the chosen restaurant.");

            await EnsureEmailFreeAsync(email, restaurantId, ct);

            // Staff phone is optional, so it is not asked for here
            var user = new ApplicationUser(
                email,
                _hasher.Hash(request.Password),
                request.FirstName,
                request.LastName,
                countryCode: CountryRules.Default,
                phone: null);

            // The restaurant sets the login's restaurant (none for an admin), the login sets its role,
            // and the location sets the staff member's location
            if (restaurantId is { } staffRestaurantId)
            {
                var staffRestaurant = await _db.Restaurants.FirstAsync(r => r.Id == staffRestaurantId, ct);
                staffRestaurant.AddUser(user);
            }

            user.AddRole(new ApplicationUserRole(request.Role));

            if (location is not null)
                location.AddStaff(user);

            _db.ApplicationUsers.Add(user);
            await SaveAsync(ct);

            return user;
        }

        public Task<PagedResult<ApplicationUser>> GetUsersAsync(string search, int page, int pageSize, CancellationToken ct = default)
        {
            var term = (search ?? string.Empty).Trim();

            var query = _db.ApplicationUsers.AsNoTracking().AsQueryable();
            if (term.Length > 0)
            {
                query = query.Where(u =>
                    u.Email.Contains(term) ||
                    u.FirstName.Contains(term) ||
                    u.LastName.Contains(term) ||
                    (u.Phone != null && u.Phone.Contains(term)));
            }

            // Stable order so that paging never repeats or skips a user
            return query
                .OrderBy(u => u.Roles.Select(r => r.Role).FirstOrDefault())
                .ThenBy(u => u.FirstName)
                .ThenBy(u => u.Id)
                .ToPagedAsync(page, pageSize, ct);
        }

        public async Task<bool> IsEmailAvailableAsync(string email, long? restaurantId, CancellationToken ct = default)
        {
            var normalized = EmailText.Normalize(email);
            if (normalized.Length == 0)
                return true; // nothing to check yet; the form's required rule handles empty input

            return !await EmailTakenAsync(normalized, restaurantId, ct);
        }

        public async Task SetUserActiveAsync(long userId, bool isActive, CancellationToken ct = default)
        {
            var user = await _db.ApplicationUsers.FirstOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new DomainException("User not found.");

            if (isActive)
                user.Activate();
            else
                user.Deactivate();

            await _db.SaveChangesAsync(ct);
        }

        private async Task EnsureEmailFreeAsync(string email, long? restaurantId, CancellationToken ct)
        {
            if (await EmailTakenAsync(email, restaurantId, ct))
                throw new DomainException("An account with this email already exists at this restaurant.");
        }

        // Email is unique per restaurant. Admins (no restaurant) are checked against other admins only.
        private Task<bool> EmailTakenAsync(string email, long? restaurantId, CancellationToken ct) =>
            restaurantId is null
                ? _db.ApplicationUsers.AnyAsync(u => u.Email == email && u.RestaurantId == null, ct)
                : _db.ApplicationUsers.AnyAsync(u => u.Email == email && u.RestaurantId == restaurantId.Value, ct);

        // A concurrent sign-up can take the same email or phone between the check and the save
        private async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                throw new DomainException("That email or phone number is already registered.");
            }
        }
    }
}
