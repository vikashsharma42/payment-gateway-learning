using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public class PerformanceService : IPerformanceService
    {
        // Limits for one batch. The web layer also limits what it reads, so these are a second check.
        public const int MaxApiPerBatch = 25;
        public const int MaxErrorsPerBatch = 10;

        // Largest value accepted for a timing (two minutes). CLS is a score, so it has its own limit.
        private const double MaxMilliseconds = 120_000;
        private const double MaxCls = 10;

        // Rows returned per list on the dashboard
        private const int MaxRouteRows = 200;

        private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

        // Page routes and endpoint paths: letters, digits, slash, dot, underscore and hyphen only
        private static readonly Regex PathRule = new(@"^/[A-Za-z0-9/_.\-]{0,199}$", RegexOptions.Compiled, RegexTimeout);

        // Razor Pages handler names
        private static readonly Regex HandlerRule = new(@"^[A-Za-z0-9_]{1,60}$", RegexOptions.Compiled, RegexTimeout);

        // Web addresses and e-mail addresses are removed from error messages
        private static readonly Regex AddressRule = new(@"https?://\S+|\S+@\S+", RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout);

        private static readonly Regex ControlRule = new(@"\p{Cc}+", RegexOptions.Compiled, RegexTimeout);

        private static readonly string[] Methods = { "GET", "POST" };
        private static readonly string[] Devices = { "mobile", "desktop" };
        private static readonly string[] NavigationTypes = { "navigate", "reload", "back_forward", "prerender" };

        private readonly ApplicationDbContext _db;

        public PerformanceService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<int> RecordAsync(TelemetryBatch batch, DateTime nowUtc, CancellationToken ct = default)
        {
            var stored = 0;

            if (batch.Page is { } page && ValidPath(page.Route) is { } route)
            {
                _db.PageViewMetrics.Add(new PageViewMetric(
                    route,
                    Devices.Contains(page.Device) ? page.Device : "other",
                    NavigationTypes.Contains(page.Navigation) ? page.Navigation : "other",
                    Range(page.Lcp, MaxMilliseconds, 2),
                    Range(page.Inp, MaxMilliseconds, 2),
                    Range(page.Cls, MaxCls, 4),
                    Range(page.Fcp, MaxMilliseconds, 2),
                    Range(page.Ttfb, MaxMilliseconds, 2),
                    Range(page.NavigationMs, MaxMilliseconds, 2),
                    nowUtc));
                stored++;
            }

            foreach (var call in batch.Api.Take(MaxApiPerBatch))
            {
                var endpoint = ValidPath(call.Endpoint);
                var handler = call.Handler is null ? null : HandlerRule.IsMatch(call.Handler) ? call.Handler : null;
                var duration = Range(call.DurationMs, MaxMilliseconds, 2);

                if (endpoint is null || duration is null || !Methods.Contains(call.Method)
                    || call.StatusCode is < 0 or > 599)
                    continue;

                _db.ApiCallMetrics.Add(new ApiCallMetric(endpoint, handler, call.Method, call.StatusCode, duration.Value, nowUtc));
                stored++;
            }

            foreach (var error in batch.Errors.Take(MaxErrorsPerBatch))
            {
                var routes = ValidPath(error.Route) ?? "unknown";
                var message = CleanText(error.Message, 300);
                if (message is null)
                    continue;

                _db.ClientScriptErrors.Add(new ClientScriptError(routes, message, CleanText(error.Source, 200), nowUtc));
                stored++;
            }

            if (stored > 0)
                await _db.SaveChangesAsync(ct);

            return stored;
        }

        public async Task<PerformanceOverview> GetOverviewAsync(PerformanceFilter filter, CancellationToken ct = default)
        {
            var pages = await PageViews(filter).GroupBy(_ => 1)
                .Select(g => new
                {
                    Views = g.Count(),
                    Lcp = g.Average(x => x.Lcp),
                    Inp = g.Average(x => x.Inp),
                    Cls = g.Average(x => x.Cls),
                    Fcp = g.Average(x => x.Fcp),
                    Ttfb = g.Average(x => x.Ttfb),
                    Nav = g.Average(x => x.NavigationMs)
                })
                .FirstOrDefaultAsync(ct);

            var api = await ApiCalls(filter).GroupBy(_ => 1)
                .Select(g => new { Calls = g.Count(), Avg = g.Average(x => x.DurationMs), Failures = g.Sum(x => x.Failed ? 1 : 0) })
                .FirstOrDefaultAsync(ct);

            var errors = await ClientErrors(filter).CountAsync(ct);

            return new PerformanceOverview(
                new PageAverages(pages?.Views ?? 0, pages?.Lcp, pages?.Inp, pages?.Cls, pages?.Fcp, pages?.Ttfb, pages?.Nav),
                new ApiAverages(api?.Calls ?? 0, api?.Avg, api?.Failures ?? 0),
                errors);
        }

        public async Task<IReadOnlyList<PageSummary>> GetPageSummariesAsync(PerformanceFilter filter, CancellationToken ct = default)
        {
            var rows = await PageViews(filter).GroupBy(x => x.Route)
                .Select(g => new
                {
                    Route = g.Key,
                    Views = g.Count(),
                    Lcp = g.Average(x => x.Lcp),
                    Inp = g.Average(x => x.Inp),
                    Cls = g.Average(x => x.Cls),
                    Fcp = g.Average(x => x.Fcp),
                    Ttfb = g.Average(x => x.Ttfb),
                    Nav = g.Average(x => x.NavigationMs)
                })
                .OrderByDescending(x => x.Views).ThenBy(x => x.Route)
                .Take(MaxRouteRows)
                .ToListAsync(ct);

            return rows.Select(r => new PageSummary(r.Route, r.Views, r.Lcp, r.Inp, r.Cls, r.Fcp, r.Ttfb, r.Nav)).ToList();
        }

        public async Task<IReadOnlyList<ApiSummary>> GetApiSummariesAsync(PerformanceFilter filter, CancellationToken ct = default)
        {
            // The API table has no page route, so this list is not narrowed by the route filter
            var rows = await ApiCalls(filter).GroupBy(x => new { x.Endpoint, x.Handler })
                .Select(g => new
                {
                    g.Key.Endpoint,
                    g.Key.Handler,
                    Calls = g.Count(),
                    Avg = g.Average(x => x.DurationMs),
                    Failures = g.Sum(x => x.Failed ? 1 : 0)
                })
                .OrderByDescending(x => x.Calls).ThenBy(x => x.Endpoint)
                .Take(MaxRouteRows)
                .ToListAsync(ct);

            return rows.Select(r => new ApiSummary(r.Endpoint, r.Handler, r.Calls, r.Avg, r.Failures)).ToList();
        }

        public async Task<IReadOnlyList<DayTrend>> GetDailyTrendAsync(PerformanceFilter filter, CancellationToken ct = default)
        {
            var pageDays = await PageViews(filter).GroupBy(x => x.OccurredAt.Date)
                .Select(g => new { Day = g.Key, Views = g.Count(), Lcp = g.Average(x => x.Lcp), Inp = g.Average(x => x.Inp), Ttfb = g.Average(x => x.Ttfb) })
                .ToListAsync(ct);

            var apiDays = await ApiCalls(filter).GroupBy(x => x.OccurredAt.Date)
                .Select(g => new { Day = g.Key, Calls = g.Count(), Avg = g.Average(x => x.DurationMs) })
                .ToListAsync(ct);

            var days = pageDays.Select(d => d.Day).Union(apiDays.Select(d => d.Day)).OrderBy(d => d).ToList();

            return days.Select(day =>
            {
                var p = pageDays.FirstOrDefault(d => d.Day == day);
                var a = apiDays.FirstOrDefault(d => d.Day == day);
                return new DayTrend(day, p?.Views ?? 0, p?.Lcp, p?.Inp, p?.Ttfb, a?.Calls ?? 0, a?.Avg);
            }).ToList();
        }

        public Task<PagedResult<PageViewMetric>> GetPageViewsPageAsync(PerformanceFilter filter, int page, int pageSize, CancellationToken ct = default) =>
            PageViews(filter).AsNoTracking()
                .OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id)
                .ToPagedAsync(page, pageSize, ct);

        public async Task<IReadOnlyList<ClientScriptError>> GetRecentErrorsAsync(PerformanceFilter filter, int count, CancellationToken ct = default) =>
            await ClientErrors(filter).AsNoTracking()
                .OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id)
                .Take(count)
                .ToListAsync(ct);

        public async Task<int> DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default)
        {
            var pages = await _db.PageViewMetrics.Where(x => x.OccurredAt < cutoffUtc).ExecuteDeleteAsync(ct);
            var apis = await _db.ApiCallMetrics.Where(x => x.OccurredAt < cutoffUtc).ExecuteDeleteAsync(ct);
            var errors = await _db.ClientScriptErrors.Where(x => x.OccurredAt < cutoffUtc).ExecuteDeleteAsync(ct);
            return pages + apis + errors;
        }

        private IQueryable<PageViewMetric> PageViews(PerformanceFilter filter)
        {
            var query = _db.PageViewMetrics.AsNoTracking()
                .Where(x => x.OccurredAt >= filter.FromUtc && x.OccurredAt < filter.ToUtcExclusive);

            return string.IsNullOrEmpty(filter.Route) ? query : query.Where(x => x.Route == filter.Route);
        }

        // API calls have no page route, so the route filter does not apply to them
        private IQueryable<ApiCallMetric> ApiCalls(PerformanceFilter filter) =>
            _db.ApiCallMetrics.AsNoTracking()
                .Where(x => x.OccurredAt >= filter.FromUtc && x.OccurredAt < filter.ToUtcExclusive);

        private IQueryable<ClientScriptError> ClientErrors(PerformanceFilter filter)
        {
            var query = _db.ClientScriptErrors.AsNoTracking()
                .Where(x => x.OccurredAt >= filter.FromUtc && x.OccurredAt < filter.ToUtcExclusive);

            return string.IsNullOrEmpty(filter.Route) ? query : query.Where(x => x.Route == filter.Route);
        }

        // A timing or score is kept only when it is a finite number in range. Anything else is dropped (null).
        private static double? Range(double? value, double max, int decimals) =>
            value is { } v && double.IsFinite(v) && v >= 0 && v <= max ? Math.Round(v, decimals) : null;

        private static string ValidPath(string path) =>
            !string.IsNullOrEmpty(path) && PathRule.IsMatch(path) ? path : null;

        // Removes control characters and any web or e-mail address, then limits the length
        internal static string CleanText(string text, int max)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            var cleaned = ControlRule.Replace(text, " ");
            cleaned = AddressRule.Replace(cleaned, "[removed]").Trim();
            if (cleaned.Length > max)
                cleaned = cleaned[..max];

            return cleaned.Length == 0 ? null : cleaned;
        }
    }
}
