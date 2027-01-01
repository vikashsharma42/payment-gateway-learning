using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Performance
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

        // Badge for each Core Web Vital card on the overview (CSS class and label)
        public (string Css, string Label) LcpRating => Rated("LCP", Overview.Pages.Lcp);

        public (string Css, string Label) InpRating => Rated("INP", Overview.Pages.Inp);

        public (string Css, string Label) ClsRating => Rated("CLS", Overview.Pages.Cls);

        public (string Css, string Label) FcpRating => Rated("FCP", Overview.Pages.Fcp);

        public (string Css, string Label) TtfbRating => Rated("TTFB", Overview.Pages.Ttfb);

        // Metric choices for the ranking dropdown (value, text)
        public SelectList MetricOptions { get; } = new SelectList(new List<SelectListItem>
        {
            new("LCP (ms)", "LCP"),
            new("INP (ms)", "INP"),
            new("CLS (score)", "CLS"),
            new("FCP (ms)", "FCP"),
            new("TTFB (ms)", "TTFB"),
            new("Page load (ms)", "NAV")
        }, "Value", "Text");

        // The overview cards load with the page. Every list loads by AJAX from ListData, with the same filters.
        public async Task OnGetAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            NormalizeQuery();

            var filter = new PerformanceFilter(FromDay, ToDay.AddDays(1), NormalizeRoute(Query.Route));
            Overview = await _performance.GetOverviewAsync(filter, ct);
        }

        // One table of the page, as DataTables JSON. table is trend, slowestPages, fastestPages, pageRows, apis, views or errors.
        // views is paged on the server (start and length); the others are short lists and load in one go.
        public async Task<IActionResult> OnPostListDataAsync(string table, string from, string to, string route, string metric,
            int draw, int start, int length, CancellationToken ct)
        {
            Query.From = from;
            Query.To = to;
            Query.Route = route;
            Query.Metric = metric;
            Query.PageSize = length <= 0 ? 20 : length;
            Query.Page = start / Query.PageSize + 1;
            NormalizeQuery();

            var filter = new PerformanceFilter(FromDay, ToDay.AddDays(1), NormalizeRoute(Query.Route));
            object[] rows;
            var total = 0;

            switch (table)
            {
                case "trend":
                    var trend = await _performance.GetDailyTrendAsync(filter, ct) ?? Array.Empty<DayTrend>();
                    rows = trend.Select(day => (object)new
                    {
                        day = day.Day.ToString("dd MMM yyyy", CultureInfo.InvariantCulture),
                        views = day.Views,
                        apiCalls = day.ApiCalls,
                        lcp = Ms(day.Lcp),
                        inp = Ms(day.Inp),
                        ttfb = Ms(day.Ttfb),
                        api = Ms(day.ApiAverageMs)
                    }).ToArray();
                    break;

                case "slowestPages":
                case "fastestPages":
                    var ranked = Rank(await PagesAsync(filter, ct), Metric, slowest: table == "slowestPages");
                    rows = ranked.Select(page => (object)PageRow(page, Metric)).ToArray();
                    break;

                case "pageRows":
                    rows = (await PagesAsync(filter, ct)).Select(page => (object)new
                    {
                        route = page.Route,
                        views = page.Views,
                        lcp = Ms(page.Lcp),
                        inp = Ms(page.Inp),
                        cls = Score(page.Cls),
                        fcp = Ms(page.Fcp),
                        ttfb = Ms(page.Ttfb),
                        load = Ms(page.NavigationMs)
                    }).ToArray();
                    break;

                case "apis":
                    var apis = await _performance.GetApiSummariesAsync(filter, ct);
                    rows = apis
                        .OrderByDescending(api => api.AverageMs)
                        .Take(ListRows)
                        .Select(api => (object)new
                        {
                            endpoint = api.Endpoint,
                            handler = api.Handler ?? "—",
                            calls = api.Calls,
                            average = Ms(api.AverageMs),
                            failures = api.Failures,
                            failureRate = Rate(api.Calls, api.Failures)
                        }).ToArray();
                    break;

                case "views":
                    var views = await _performance.GetPageViewsPageAsync(filter, Query.Page, Query.PageSize, ct);
                    total = views.TotalCount;
                    rows = views.Items.Select(view => (object)new
                    {
                        route = view.Route,
                        device = view.DeviceClass,
                        navigation = view.NavigationType,
                        occurredAt = Stamp(view.OccurredAt),
                        lcp = Ms(view.Lcp),
                        inp = Ms(view.Inp),
                        cls = Score(view.Cls),
                        ttfb = Ms(view.Ttfb)
                    }).ToArray();
                    break;

                case "errors":
                    var errors = await _performance.GetRecentErrorsAsync(filter, ErrorRows, ct) ?? Array.Empty<ClientScriptError>();
                    rows = errors.Select(error => (object)new
                    {
                        route = error.Route,
                        message = error.Message,
                        occurredAt = Stamp(error.OccurredAt),
                        source = error.Source ?? "—"
                    }).ToArray();
                    break;

                default:
                    return BadRequest();
            }

            if (table != "views")
                total = rows.Length;

            return new JsonResult(new { draw, recordsTotal = total, recordsFiltered = total, data = rows });
        }

        private async Task<IReadOnlyList<PageSummary>> PagesAsync(PerformanceFilter filter, CancellationToken ct) =>
            await _performance.GetPageSummariesAsync(filter, ct) ?? Array.Empty<PageSummary>();

        // Pages with a value for the metric, best first (fastest) or worst first (slowest), up to ListRows
        private static PageSummary[] Rank(IReadOnlyList<PageSummary> pages, string metric, bool slowest)
        {
            var ranked = pages
                .Select(page => new { Page = page, Value = MetricValue(page, metric) })
                .Where(item => item.Value.HasValue);

            var ordered = slowest
                ? ranked.OrderByDescending(item => item.Value)
                : ranked.OrderBy(item => item.Value);

            return ordered
                .Take(ListRows)
                .Select(item => item.Page)
                .ToArray();
        }

        private object PageRow(PageSummary page, string metric) => new
        {
            route = page.Route,
            views = page.Views,
            value = metric == "CLS" ? Score(MetricValue(page, metric)) : Ms(MetricValue(page, metric))
        };

        public string Ms(double? value) => value is null ? "—" : Math.Round(value.Value).ToString("0", CultureInfo.InvariantCulture) + " ms";

        public string Score(double? value) => value is null ? "—" : value.Value.ToString("0.000", CultureInfo.InvariantCulture);

        public string Rate(int calls, int failures) => calls == 0 ? "—" : (100.0 * failures / calls).ToString("0.0", CultureInfo.InvariantCulture) + " %";

        public string Stamp(DateTime utc) => utc.ToString("dd MMM HH:mm", CultureInfo.InvariantCulture) + " UTC";

        // Good, needs work or poor, for a KPI badge. Standard Core Web Vitals limits (ms, or a score for CLS).
        public (string Css, string Label) Rated(string metric, double? value)
        {
            var (good, poor) = metric switch
            {
                "LCP" => (2500d, 4000d),
                "INP" => (200d, 500d),
                "CLS" => (0.1d, 0.25d),
                "FCP" => (1800d, 3000d),
                "TTFB" => (800d, 1800d),
                _ => (0d, 0d)
            };
            if (value is null || poor == 0) return ("badge-light", "No data");
            if (value <= good) return ("badge-success", "Good");
            return value <= poor ? ("badge-warning", "Needs work") : ("badge-danger", "Poor");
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

            // Set by the server from start and length in ListData and paging code. Never bound from the request:
            // Razor Pages puts the page path in the route value "page", which would bind here and fail as an int.
            [BindNever]
            [Range(1, int.MaxValue)]
            public int Page { get; set; } = 1;

            [Range(1, 100)]
            public int PageSize { get; set; } = 20;
        }
    }
}
