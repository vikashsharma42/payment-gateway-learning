using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class CustomerService : ICustomerService
    {
        // Most recent rows shown on each customer page
        private const int MaxRows = 100;

        private readonly ApplicationDbContext _db;

        public CustomerService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<ApplicationUser> FindProfileAsync(long customerId, CancellationToken ct = default)
        {
            return await _db.ApplicationUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == customerId, ct);
        }

        public async Task<ApplicationUser> GetProfileAsync(long customerId, CancellationToken ct = default)
        {
            return await _db.ApplicationUsers.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == customerId && u.Roles.Any(r => r.Role == UserRole.Customer), ct)
                ?? throw new DomainException("Account not found. Please sign in again.");
        }

        public async Task UpdateProfileAsync(long customerId, string firstName, string lastName, Country countryCode, string phone, CancellationToken ct = default)
        {
            var user = await _db.ApplicationUsers.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == customerId && u.Roles.Any(r => r.Role == UserRole.Customer), ct)
                ?? throw new DomainException("Account not found. Please sign in again.");

            // The domain validates and normalizes the name and phone
            user.Update(firstName, lastName, countryCode, phone);

            // Phone is unique per restaurant, so another account at the same restaurant cannot use it
            var phoneTaken = await _db.ApplicationUsers.AnyAsync(
                u => u.Id != user.Id && u.RestaurantId == user.RestaurantId && u.Phone == user.Phone, ct);
            if (phoneTaken)
                throw new DomainException("An account already exists for this phone number at this restaurant.");

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                throw new DomainException("That phone number is already registered at this restaurant.");
            }
        }

        public async Task<IReadOnlyList<Reservation>> GetReservationsAsync(long customerId, CancellationToken ct = default)
        {
            return await _db.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Include(r => r.Table)
                .Include(r => r.Restaurant)
                .ThenInclude(x => x.Locations)
                .Include(r => r.FoodOrders).ThenInclude(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
                .Include(r => r.FoodOrders).ThenInclude(o => o.Payments)
                .Where(r => r.ApplicationUserId == customerId)
                .OrderByDescending(r => r.StartsAt)
                .Take(MaxRows)
                .AsSplitQuery()
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Orders>> GetOrdersAsync(long customerId, CancellationToken ct = default)
        {
            return await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Include(o => o.Restaurant).ThenInclude(x => x.Locations)
                .Include(o => o.Reservation).ThenInclude(x => x.Table)
                .Include(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
                .Where(o => o.Reservation.ApplicationUserId == customerId)
                .OrderByDescending(o => o.CreatedDateTime)
                .Take(MaxRows)
                .AsSplitQuery()
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Orders>> GetRestaurantOrdersAsync(long customerId, long restaurantId, CancellationToken ct = default)
        {
            return await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Include(o => o.Restaurant).ThenInclude(x => x.Locations)
                .Include(o => o.Reservation).ThenInclude(x => x.Table)
                .Include(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
                .Where(o => o.Reservation.ApplicationUserId == customerId && o.RestaurantId == restaurantId)
                .Include(o => o.Payments)
                .OrderByDescending(o => o.CreatedDateTime)
                .Take(MaxRows)
                .AsSplitQuery()
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Payment>> GetPaymentsAsync(long customerId, CancellationToken ct = default)
        {
            return await _db.Payments.AsNoTracking()
                .Include(p => p.Order)
                .ThenInclude(o => o.Restaurant)
                // Food payments and booking deposits both belong to one of the customer's bookings
                .Where(p => _db.Reservations.Any(r => r.Id == p.ReservationId && r.ApplicationUserId == customerId))
                .OrderByDescending(p => p.CreatedDateTime)
                .Take(MaxRows)
                .ToListAsync(ct);
        }
    }
}
