using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class PlatformMonitorService : IPlatformMonitorService
    {
        // Most recent rows shown on the SuperAdmin pages
        private const int MaxRows = 50;

        private readonly ApplicationDbContext _db;

        public PlatformMonitorService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<PlatformStats> GetStatsAsync(DateTime day, CancellationToken ct = default)
        {
            var dayStart = day.Date;
            var nextDay = dayStart.AddDays(1);

            // Restaurants and users each need a total and a filtered count. Both come from one grouped query
            // per table (an empty table returns no group, so the result can be null).
            var restaurants = await _db.Restaurants.GroupBy(_ => 1)
                .Select(g => new { Total = g.Count(), Active = g.Sum(r => r.Status == RestaurantStatus.Active ? 1 : 0) })
                .FirstOrDefaultAsync(ct);
            var customerCount = await _db.ApplicationUserRoles.CountAsync(r => r.Role == UserRole.Customer, ct);
            var users = await _db.ApplicationUsers.GroupBy(_ => 1)
                .Select(g => new { Total = g.Count() })
                .FirstOrDefaultAsync(ct);
            var bookingsToday = await _db.Reservations.CountAsync(r => r.StartsAt >= dayStart && r.StartsAt < nextDay, ct);
            var placedOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Placed, ct);

            return new PlatformStats(
                restaurants?.Total ?? 0,
                restaurants?.Active ?? 0,
                users?.Total ?? 0,
                customerCount,
                bookingsToday,
                placedOrders);
        }

        public async Task<IReadOnlyList<Reservation>> GetRecentReservationsAsync(int take, CancellationToken ct = default)
        {
            return await _db.Reservations.AsNoTracking()
                .Include(r => r.Restaurant)
                .OrderByDescending(r => r.StartsAt)
                .Take(ClampRows(take))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Orders>> GetRecentOrdersAsync(int take, CancellationToken ct = default)
        {
            return await _db.Orders.AsNoTracking()
                .Include(o => o.Restaurant)
                .Include(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
                .Include(o => o.Payments)
                .OrderByDescending(o => o.CreatedDateTime)
                .Take(ClampRows(take))
                .AsSplitQuery()
                .ToListAsync(ct);
        }

        // The caller asks for the rows it shows; the page never loads more than MaxRows
        private static int ClampRows(int take) => Math.Clamp(take, 1, MaxRows);

        public Task<PagedResult<Payment>> GetPaymentsPageAsync(int page, int pageSize, CancellationToken ct = default) =>
            _db.Payments.AsNoTracking()
                .Include(p => p.Order)
                .ThenInclude(o => o.Restaurant)
                .Include(p => p.Order)
                .ThenInclude(o => o.Reservation)
                .ThenInclude(r => r.Customer)
                .OrderByDescending(p => p.CreatedDateTime)
                .ThenByDescending(p => p.Id)
                .ToPagedAsync(page, pageSize, ct);

        public async Task<IReadOnlyList<Payment>> GetRecentPaymentsAsync(int take, CancellationToken ct = default)
        {
            return await _db.Payments.AsNoTracking()
                .Include(p => p.Order)
                .ThenInclude(o => o.Restaurant)
                .OrderByDescending(p => p.CreatedDateTime)
                .Take(ClampRows(take))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<DailyRevenue>> GetDailyRevenueAsync(int days, CancellationToken ct = default)
        {
            var count = Math.Clamp(days, 1, 31);
            var today = DateTime.UtcNow.Date;
            var firstDay = today.AddDays(-(count - 1));
            var since = new DateTimeOffset(firstDay, TimeSpan.Zero);

            var paid = await _db.Payments.AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Paid && p.PaidDateTime != null && p.PaidDateTime >= since)
                .Select(p => new { p.PaidDateTime, Amount = p.Amount.Amount })
                .ToListAsync(ct);

            var byDay = paid
                .GroupBy(x => x.PaidDateTime!.Value.UtcDateTime.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

            return Enumerable.Range(0, count)
                .Select(i =>
                {
                    var day = firstDay.AddDays(i);
                    return new DailyRevenue(day, byDay.TryGetValue(day, out var amount) ? amount : 0m);
                })
                .ToList();
        }
    }
}
