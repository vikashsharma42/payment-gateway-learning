using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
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
        private const int Rows = 100;

        private readonly ApplicationDbContext _db;

        public OrdersModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public IReadOnlyList<Orders> Items { get; private set; } = Array.Empty<Orders>();

        public OrderStatus? Filter { get; private set; }

        public int PlacedCount { get; private set; }

        public int ServedCount { get; private set; }

        public int CancelledCount { get; private set; }

        public async Task OnGetAsync([FromQuery] string status, CancellationToken ct)
        {
            var query = _db.Orders.AsNoTracking()
                .Include(o => o.Restaurant)
                .Include(o => o.Payments)
                .AsQueryable();

            if (Enum.TryParse<OrderStatus>(status, true, out var parsed))
            {
                Filter = parsed;
                query = query.Where(o => o.Status == parsed);
            }

            Items = await query.OrderByDescending(o => o.CreatedDateTime).Take(Rows).ToListAsync(ct);

            PlacedCount = Items.Count(o => o.Status == OrderStatus.Placed);
            ServedCount = Items.Count(o => o.Status == OrderStatus.Served);
            CancelledCount = Items.Count(o => o.Status == OrderStatus.Cancelled);
        }
    }
}
