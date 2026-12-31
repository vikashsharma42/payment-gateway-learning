using DineBook.Common.DataTables.Implementation;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin
{
    // Last 30 days: money received, bookings by status, and paid revenue for each of the last 7 days (UTC days)
    public class ReportsModel : AppPageModel
    {
        // One row of the bookings-by-status table (JSON for DataTables)
        public sealed record StatusRow(string Status, int Count);

        private readonly ApplicationDbContext _db;

        public ReportsModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public decimal Revenue { get; private set; }

        public int PaidPayments { get; private set; }

        // Bookings created in the last 30 days, all statuses
        public int BookingsTotal { get; private set; }

        public IReadOnlyList<(DateTime Day, decimal Amount)> Daily { get; private set; } = Array.Empty<(DateTime, decimal)>();

        // Daily revenue chart data as JSON for the page script
        public string DailyChartJson => System.Text.Json.JsonSerializer.Serialize(new
        {
            labels = Daily.Select(d => d.Day.ToString("dd MMM", System.Globalization.CultureInfo.InvariantCulture)).ToArray(),
            values = Daily.Select(d => d.Amount).ToArray()
        });

        private static DateTimeOffset Since30Days() => new DateTimeOffset(DateTime.UtcNow.Date.AddDays(-29), TimeSpan.Zero);

        public async Task OnGetAsync(CancellationToken ct)
        {
            var sinceOffset = Since30Days();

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

            BookingsTotal = await _db.Reservations.AsNoTracking()
                .CountAsync(r => r.CreatedDateTime >= sinceOffset, ct);
        }

        // Bookings by status for the last 30 days (AJAX, called by the page script)
        public async Task<IActionResult> OnPostBookingsDataAsync(CancellationToken ct)
        {
            var rows = (await _db.Reservations.AsNoTracking()
                    .Where(r => r.CreatedDateTime >= Since30Days())
                    .GroupBy(r => r.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync(ct))
                .Select(x => new StatusRow(x.Status.ToString(), x.Count))
                .ToList();

            return new JsonResult(new { data = rows });
        }
    }
}
