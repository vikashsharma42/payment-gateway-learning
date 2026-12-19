using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Models;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Pages.Admin.Performance
{
    // Real user monitoring dashboard: Core Web Vitals, navigation timings, API timings and script errors
    // from the browsers of visitors. Shows averages, not 75th percentiles. Dates are UTC.
    // The /Admin folder rule limits this page to administrators.
    public class IndexModel : AppPageModel
    {
        private static readonly string[] MetricNames = { "LCP", "INP", "CLS", "FCP", "TTFB", "NAV" };

        private const int ListRows = 10;
        private const int ErrorRows = 20;
        private const int MaxRangeDays = 90;
        private const int MaxPageSize = 100;
        private const int MaxRouteLength = 200;

        private readonly IPerformanceService _performance;

        public IndexModel(IPerformanceService performance)
        {
            _performance = performance;
        }

        [BindProperty(SupportsGet = true)]
        public PerformanceQuery Query { get; set; } = new();

        public DateTime FromDay { get; private set; }

        public DateTime ToDay { get; private set; }

        public string Metric { get; private set; } = "LCP";

        public PerformanceOverview Overview { get; private set; }

        public IReadOnlyList<PageSummary> SlowestPages { get; private set; } = Array.Empty<PageSummary>();

        public IReadOnlyList<PageSummary> FastestPages { get; private set; } = Array.Empty<PageSummary>();

        public IReadOnlyList<ApiSummary> SlowestApis { get; private set; } = Array.Empty<ApiSummary>();

        public IReadOnlyList<DayTrend> Trend { get; private set; } = Array.Empty<DayTrend>();

        public IReadOnlyList<PageSummary> PageRows { get; private set; } = Array.Empty<PageSummary>();

        public PagedResult<PageViewMetric> RecentViews { get; private set; }

        public IReadOnlyList<ClientScriptError> RecentErrors { get; private set; } = Array.Empty<ClientScriptError>();

        public async Task OnGetAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            NormalizeQuery();

            var filter = new PerformanceFilter(FromDay, ToDay.AddDays(1), NormalizeRoute(Query.Route));

            // Keep these sequential when the service shares one scoped EF Core DbContext.
            // EF Core does not support concurrent operations on the same DbContext.
            Overview = await _performance.GetOverviewAsync(filter, ct);

            PageRows = await _performance.GetPageSummariesAsync(filter, ct) ?? Array.Empty<PageSummary>();

            BuildPageRankings();

            var apis = await _performance.GetApiSummariesAsync(filter, ct);

            SlowestApis = apis
                .OrderByDescending(api => api.AverageMs)
                .Take(ListRows)
                .ToArray();

            Trend = await _performance.GetDailyTrendAsync(filter, ct) ?? Array.Empty<DayTrend>();
            RecentViews = await _performance.GetPageViewsPageAsync(filter, Query.Page, Query.PageSize, ct);
            RecentErrors = await _performance.GetRecentErrorsAsync(filter, ErrorRows, ct) ?? Array.Empty<ClientScriptError>();
        }

        private void NormalizeQuery()
        {
            var today = DateTime.UtcNow.Date;

            var from = ParseDay(Query.From);
            var to = ParseDay(Query.To);

            FromDay = from ?? today.AddDays(-6);
            ToDay = to ?? today;

            if (FromDay > ToDay)
                (FromDay, ToDay) = (ToDay, FromDay);

            // Do not include future dates.
            ToDay = ToDay > today ? today : ToDay;
            FromDay = FromDay > ToDay ? ToDay : FromDay;

            // Maximum 90 calendar days, inclusive.
            if ((ToDay - FromDay).Days >= MaxRangeDays)
                FromDay = ToDay.AddDays(-(MaxRangeDays - 1));

            Metric = MetricNames.FirstOrDefault(
                metric => string.Equals(
                    metric, Query.Metric,
                    StringComparison.OrdinalIgnoreCase)) ?? "LCP";

            Query.Page = Math.Max(1, Query.Page);
            Query.PageSize = Math.Clamp(Query.PageSize, 1, MaxPageSize);
        }

        private void BuildPageRankings()
        {
            var ranked = PageRows
                .Select(page => new
                {
                    Page = page,
                    Value = MetricValue(page, Metric)
                })
                .Where(item => item.Value.HasValue)
                .ToArray();

            SlowestPages = ranked
                .OrderByDescending(item => item.Value)
                .Take(ListRows)
                .Select(item => item.Page)
                .ToArray();

            FastestPages = ranked
                .OrderBy(item => item.Value)
                .Take(ListRows)
                .Select(item => item.Page)
                .ToArray();
        }

        private static double? MetricValue(PageSummary page, string metric) =>
            metric switch
            {
                "INP" => page.Inp,
                "CLS" => page.Cls,
                "FCP" => page.Fcp,
                "TTFB" => page.Ttfb,
                "NAV" => page.NavigationMs,
                _ => page.Lcp
            };

        private static string NormalizeRoute(string route)
        {
            if (string.IsNullOrWhiteSpace(route))
                return null;

            route = route.Trim();

            return route.Length <= MaxRouteLength ? route : route[..MaxRouteLength];
        }

        private static DateTime? ParseDay(string value) =>
            DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
                    ? day.Date : null;

        // Filters of the performance dashboard, from the query string. Dates are yyyy-MM-dd, in UTC.
        public class PerformanceQuery
        {
            [StringLength(10)]
            public string From { get; set; }

            [StringLength(10)]
            public string To { get; set; }

            // Exact page route, for example /Restaurants/Index. Empty means all pages.
            [StringLength(200)]
            public string Route { get; set; }

            // LCP, INP, CLS, FCP, TTFB or NAV. Chooses the metric the page lists are ranked by.
            [StringLength(4)]
            public string Metric { get; set; } = "LCP";

            [Range(1, int.MaxValue)]
            public int Page { get; set; } = 1;

            [Range(1, 100)]
            public int PageSize { get; set; } = 20;
        }
    }
}
