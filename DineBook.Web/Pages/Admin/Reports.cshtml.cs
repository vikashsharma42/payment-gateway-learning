using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // Last 30 days: money received, bookings by status, and paid revenue for each of the last 7 days (UTC days)
    public class ReportsModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;

        public ReportsModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public decimal Revenue { get; private set; }

        public int PaidPayments { get; private set; }

        public IReadOnlyList<(string Status, int Count)> Bookings { get; private set; } = Array.Empty<(string, int)>();

        public IReadOnlyList<(DateTime Day, decimal Amount)> Daily { get; private set; } = Array.Empty<(DateTime, decimal)>();

        // The largest day, used to scale the bars
        public decimal MaxDay { get; private set; } = 1m;

        public async Task OnGetAsync(CancellationToken ct)
        {
            var since = DateTime.UtcNow.Date.AddDays(-29);
            var sinceOffset = new DateTimeOffset(since, TimeSpan.Zero);

            var paid = await _db.Payments.AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Paid && p.PaidDateTime != null && p.PaidDateTime >= sinceOffset)
                .Select(p => new { p.PaidDateTime, Amount = p.Amount.Amount })
                .ToListAsync(ct);

            Revenue = paid.Sum(x => x.Amount);
            PaidPayments = paid.Count;

            var local = paid.Select(x => new { When = x.PaidDateTime!.Value.UtcDateTime.Date, x.Amount }).ToList();
            Daily = Enumerable.Range(0, 7)
                .Select(i => DateTime.UtcNow.Date.AddDays(-6 + i))
                .Select(day => (day, local.Where(x => x.When == day).Sum(x => x.Amount)))
                .ToList();
            MaxDay = Math.Max(1m, Daily.Count == 0 ? 0m : Daily.Max(d => d.Amount));

            Bookings = (await _db.Reservations.AsNoTracking()
                    .Where(r => r.CreatedDateTime >= sinceOffset)
                    .GroupBy(r => r.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync(ct))
                .Select(x => (x.Status.ToString(), x.Count))
                .ToList();
        }
    }
}
