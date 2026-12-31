using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Security;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Monitoring
{
    // Security log, risky addresses and 24-hour counts. The /Admin folder rule limits this page to administrators.
    // Both tables load by AJAX (RiskData and EventsData); Unblock is an AJAX POST that answers with JSON.
    public class IndexModel : AppPageModel
    {
        // One row of the risky addresses table
        public sealed record RiskRow(string IpAddress, int Score, DateTimeOffset LastSeen, string Level, double RiskPercent);

        private readonly ISecurityService _security;
        private readonly ApplicationDbContext _db;

        public IndexModel(ISecurityService security, ApplicationDbContext db)
        {
            _security = security;
            _db = db;
        }

        public SecuritySummary Summary { get; private set; } = new(0, 0);

        // How many addresses are in the risky table (the table shows the top ten)
        public int RiskCount { get; private set; }

        public async Task OnGetAsync(CancellationToken ct)
        {
            Summary = await _security.GetSummaryAsync(ct);
            RiskCount = (await _security.GetTopRiskAsync(10, ct)).Count;
        }

        // Top risky addresses (AJAX). The bar width is each score as a share of the riskiest one (at least 1, so an empty list cannot divide by zero).
        public async Task<IActionResult> OnPostRiskDataAsync(CancellationToken ct)
        {
            var top = await _security.GetTopRiskAsync(10, ct);
            var peak = Math.Max(1d, top.Count == 0 ? 1d : top.Max(r => (double)r.Score));
            var rows = top
                .Select(r => new RiskRow(r.IpAddress, r.Score, r.LastSeen, RiskScoring.LevelOf(r.Score).ToString(), Math.Round(r.Score / peak * 100, 1)))
                .ToList();
            return new JsonResult(new { data = rows });
        }

        // Security events, newest first (AJAX, DataTables server side)
        public async Task<IActionResult> OnPostEventsDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            IQueryable<dynamic> query = _db.SecurityEvents.AsNoTracking()
                .Select(e => new
                {
                    id = e.Id,
                    occurredAt = e.OccurredAt,
                    kind = e.Kind,
                    ipAddress = e.IpAddress,
                    method = e.Method,
                    path = e.Path,
                    subject = e.Subject,
                    detail = e.Detail,
                    blocked = e.Blocked,
                    points = e.Points
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "ipAddress,path,subject");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }

        // Unblock one address. Called by the page script; answers with JSON for the toast.
        public async Task<IActionResult> OnPostUnblockAsync(string ipAddress, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(ipAddress) || ipAddress.Length > 45)
                return new JsonResult(new { ok = false, message = "This address could not be found." }) { StatusCode = 400 };

            var address = ipAddress.Trim();
            await _security.UnblockAddressAsync(address, User.Identity?.Name ?? "administrator", ct);
            return new JsonResult(new { ok = true, message = $"{address} is unblocked. Its risk starts again from zero." });
        }
    }
}
