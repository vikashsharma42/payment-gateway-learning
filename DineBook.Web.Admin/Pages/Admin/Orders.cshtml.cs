using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin
{
    // Food orders across the platform, newest first. Rows load from IndexData into DataTables; the status filter is a dropdown.
    public class OrdersModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IReservationService _reservations;

        public OrdersModel(ApplicationDbContext db, IReservationService reservations)
        {
            _db = db;
            _reservations = reservations;
        }

        // The status the dropdown and the table show. Null means all statuses.
        public OrderStatus? Filter { get; private set; }

        // Status dropdown options. The empty value means all statuses.
        public SelectList StatusOptions { get; private set; } = new SelectList(Array.Empty<SelectListItem>(), "Value", "Text");

        // Summary counts for every order on the platform (not only the filtered rows)
        public int TotalCount { get; private set; }

        public int PlacedCount { get; private set; }

        public int ServedCount { get; private set; }

        public int CancelledCount { get; private set; }

        // Orders placed per day, week, month and year, following the status filter
        public OrderChart Chart { get; private set; } = new(OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData, OrderChartBuilder.NoData);

        // Chart data for the four periods, as JSON for the page script (the browser switches periods without a reload)
        public string OrderChartJson => System.Text.Json.JsonSerializer.Serialize(new
        {
            type = "bar",
            defaultPeriod = "day",
            periods = new
            {
                day = new { labels = Chart.Day.Labels, values = Chart.Day.Values },
                week = new { labels = Chart.Week.Labels, values = Chart.Week.Values },
                month = new { labels = Chart.Month.Labels, values = Chart.Month.Values },
                year = new { labels = Chart.Year.Labels, values = Chart.Year.Values }
            }
        });

        public async Task OnGetAsync([FromQuery] string status, CancellationToken ct)
        {
            if (Enum.TryParse<OrderStatus>(status, true, out var parsed))
                Filter = parsed;

            StatusOptions = new SelectList(new[] { new SelectListItem("All statuses", "", Filter is null) }
                .Concat(Enum.GetValues<OrderStatus>().Select(s => new SelectListItem(s.ToString(), s.ToString(), Filter == s)))
                .ToList(), "Value", "Text");

            // Status tiles count every order on the platform, not just the filtered rows
            var counts = await _db.Orders.AsNoTracking()
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);
            TotalCount = counts.Sum(c => c.Count);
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

        // Order rows for the table (AJAX, called by the page script). The status comes from the dropdown.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, string status, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            OrderStatus? filter = Enum.TryParse<OrderStatus>(status, true, out var parsed) ? parsed : null;

            // IsPaid is a computed property over a private field, so the projection reads the Payments navigation for SQL
            IQueryable<dynamic> query = _db.Orders.AsNoTracking()
                .Where(o => filter == null || o.Status == filter)
                .Select(o => new
                {
                    id = o.Id,
                    orderNo = o.OrderNo,
                    restaurantName = o.Restaurant.Name,
                    createdDateTime = o.CreatedDateTime,
                    status = o.Status,
                    isPaid = o.Payments.Any(p => p.Status == PaymentStatus.Paid)
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "orderNo,restaurantName");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }
    }
}
