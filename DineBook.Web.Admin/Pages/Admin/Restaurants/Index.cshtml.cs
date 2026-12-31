using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    // Every restaurant on the platform, open or closed. The table loads by AJAX (IndexData, server side).
    public class IndexModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;

        public IndexModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public int TotalCount { get; private set; }

        public int ActiveCount { get; private set; }

        public int ClosedCount { get; private set; }

        // Restaurants with no sandbox or production app id saved yet
        public int PaymentsNotSetCount { get; private set; }

        public async Task OnGetAsync(CancellationToken ct)
        {
            var summary = await _db.Restaurants.AsNoTracking()
                .Select(r => new { r.Status, r.SandboxAppId, r.ProductionAppId })
                .ToListAsync(ct);

            TotalCount = summary.Count;
            ActiveCount = summary.Count(r => r.Status == RestaurantStatus.Active);
            ClosedCount = summary.Count(r => r.Status != RestaurantStatus.Active);
            PaymentsNotSetCount = summary.Count(r => string.IsNullOrWhiteSpace(r.SandboxAppId) && string.IsNullOrWhiteSpace(r.ProductionAppId));
        }

        // Restaurant rows for the table (AJAX, DataTables server side)
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            IQueryable<dynamic> query = _db.Restaurants.AsNoTracking()
                .Select(r => new
                {
                    id = r.Id,
                    name = r.Name,
                    slug = r.Slug,
                    ownerName = r.OwnerName,
                    email = r.Email,
                    phone = r.Phone,
                    opensAt = r.OpensAt,
                    closesAt = r.ClosesAt,
                    status = r.Status,
                    sandboxAppId = r.SandboxAppId,
                    productionAppId = r.ProductionAppId,
                    activeLocations = r.Locations.Where(l => l.Status == Status.Active).Select(l => l.Name).ToList(),
                    tableCount = r.Tables.Count
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "name,slug,ownerName,email,phone");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            var rows = pageRecords.Select(r => (object)new
            {
                r.id,
                r.name,
                r.slug,
                r.ownerName,
                locations = r.activeLocations,
                hours = r.opensAt.ToString("HH:mm") + " to " + r.closesAt.ToString("HH:mm"),
                r.tableCount,
                isActive = r.status == RestaurantStatus.Active,
                sandboxSet = !string.IsNullOrWhiteSpace(r.sandboxAppId),
                productionSet = !string.IsNullOrWhiteSpace(r.productionAppId)
            }).ToList();

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, rows), true);
        }
    }
}
