using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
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
    // Every booking across the platform, newest visit first. Rows load from IndexData into DataTables; the status filter is a dropdown.
    public class ReservationsModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;

        public ReservationsModel(ApplicationDbContext db)
        {
            _db = db;
        }

        // The status the dropdown and the table show. Null means all statuses.
        public ReservationStatus? Filter { get; private set; }

        // Status dropdown options. The empty value means all statuses.
        public SelectList StatusOptions { get; private set; } = new SelectList(Array.Empty<SelectListItem>(), "Value", "Text");

        // Summary counts for every booking on the platform (not only the filtered rows)
        public int TotalCount { get; private set; }

        public int ConfirmedCount { get; private set; }

        public int PendingPaymentCount { get; private set; }

        public int CancelledCount { get; private set; }

        public async Task OnGetAsync([FromQuery] string status, CancellationToken ct)
        {
            if (Enum.TryParse<ReservationStatus>(status, true, out var parsed))
                Filter = parsed;

            StatusOptions = new SelectList(new[] { new SelectListItem("All statuses", "", Filter is null) }
                .Concat(Enum.GetValues<ReservationStatus>().Select(s => new SelectListItem(s.ToString(), s.ToString(), Filter == s)))
                .ToList(), "Value", "Text");

            var counts = await _db.Reservations.AsNoTracking()
                .GroupBy(r => r.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);
            TotalCount = counts.Sum(c => c.Count);
            ConfirmedCount = counts.FirstOrDefault(c => c.Status == ReservationStatus.Confirmed)?.Count ?? 0;
            PendingPaymentCount = counts.FirstOrDefault(c => c.Status == ReservationStatus.PendingPayment)?.Count ?? 0;
            CancelledCount = counts.FirstOrDefault(c => c.Status == ReservationStatus.Cancelled)?.Count ?? 0;
        }

        // Booking rows for the table (AJAX, called by the page script). The status comes from the dropdown.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, string status, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            ReservationStatus? filter = Enum.TryParse<ReservationStatus>(status, true, out var parsed) ? parsed : null;

            IQueryable<dynamic> query = _db.Reservations.AsNoTracking()
                .Where(r => filter == null || r.Status == filter)
                .Select(r => new
                {
                    id = r.Id,
                    code = r.Code,
                    startsAt = r.StartsAt,
                    restaurantName = r.Restaurant.Name,
                    customerName = r.Customer.FirstName + " " + r.Customer.LastName,
                    guests = r.Guests,
                    status = r.Status
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "code,restaurantName,customerName");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }
    }
}
