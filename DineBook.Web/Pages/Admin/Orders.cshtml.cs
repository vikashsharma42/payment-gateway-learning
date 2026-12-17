using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Models;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // Food orders across the platform, newest first, with the same status filter as the reservations page
    public class OrdersModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IReservationService _reservations;

        public OrdersModel(ApplicationDbContext db, IReservationService reservations)
        {
            _db = db;
            _reservations = reservations;
        }

        // One page of orders (newest first), filtered by the status tab
        public PagedResult<Orders> Items { get; private set; } = new(Array.Empty<Orders>(), 1, 20, 0);

        public OrderStatus? Filter { get; private set; }

        public int PlacedCount { get; private set; }

        public int ServedCount { get; private set; }

        public int CancelledCount { get; private set; }

        // Orders placed per day, week, month and year, following the status tab
        public OrderChart Chart { get; private set; } = new(OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData);

        public async Task OnGetAsync([FromQuery] string status, [FromQuery] PageQuery query, CancellationToken ct)
        {
            var orders = _db.Orders.AsNoTracking()
                .Include(o => o.Restaurant)
                .Include(o => o.Payments)
                .AsQueryable();

            if (Enum.TryParse<OrderStatus>(status, true, out var parsed))
            {
                Filter = parsed;
                orders = orders.Where(o => o.Status == parsed);
            }

            // Ordered, so each page is stable; the pager moves through all matching orders
            Items = await orders
                .OrderByDescending(o => o.CreatedDateTime)
                .ThenByDescending(o => o.Id)
                .ToPagedAsync(query.Page, query.PageSize, ct);

            // Status tiles count every order on the platform, not just the rows on this page
            var counts = await _db.Orders.AsNoTracking()
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);
            PlacedCount = counts.FirstOrDefault(c => c.Status == OrderStatus.Placed)?.Count ?? 0;
            ServedCount = counts.FirstOrDefault(c => c.Status == OrderStatus.Served)?.Count ?? 0;
            CancelledCount = counts.FirstOrDefault(c => c.Status == OrderStatus.Cancelled)?.Count ?? 0;

            var localNow = _reservations.LocalNow();
            var selected = Filter;
            var placed = await _db.Orders.AsNoTracking()
                .Where(o => o.CreatedDateTime >= OrderChartBuilder.Since(localNow))
                .Where(o => selected == null || o.Status == selected)
                .Select(o => o.CreatedDateTime)
                .ToListAsync(ct);

            Chart = OrderChartBuilder.Build(placed, localNow);
        }
    }
}
