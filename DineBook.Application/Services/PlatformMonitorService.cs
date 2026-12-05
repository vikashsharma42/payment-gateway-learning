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
            var users = await _db.Users.GroupBy(_ => 1)
                .Select(g => new { Total = g.Count(), Customers = g.Sum(u => u.Role == UserRole.Customer ? 1 : 0) })
                .FirstOrDefaultAsync(ct);
            var bookingsToday = await _db.Reservations.CountAsync(r => r.StartsAt >= dayStart && r.StartsAt < nextDay, ct);
            var placedOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Placed, ct);

            return new PlatformStats(
                restaurants?.Total ?? 0,
                restaurants?.Active ?? 0,
                users?.Total ?? 0,
                users?.Customers ?? 0,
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
                .Include(o => o.Items)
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
    }
}
