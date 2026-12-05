using DineBook.Application.Paging;
using DineBook.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    // Browser performance samples: one batch per page view, plus API timings and script errors.
    public interface IPerformanceService
    {
        // Validates and stores one batch. Invalid values are dropped one by one. Returns the number of rows stored.
        Task<int> RecordAsync(TelemetryBatch batch, DateTime nowUtc, CancellationToken ct = default);

        Task<PerformanceOverview> GetOverviewAsync(PerformanceFilter filter, CancellationToken ct = default);

        Task<IReadOnlyList<PageSummary>> GetPageSummariesAsync(PerformanceFilter filter, CancellationToken ct = default);

        Task<IReadOnlyList<ApiSummary>> GetApiSummariesAsync(PerformanceFilter filter, CancellationToken ct = default);

        Task<IReadOnlyList<DayTrend>> GetDailyTrendAsync(PerformanceFilter filter, CancellationToken ct = default);

        Task<PagedResult<PageViewMetric>> GetPageViewsPageAsync(PerformanceFilter filter, int page, int pageSize, CancellationToken ct = default);

        Task<IReadOnlyList<ClientScriptError>> GetRecentErrorsAsync(PerformanceFilter filter, int count, CancellationToken ct = default);

        // Removes samples older than the cut-off from all three tables. Returns the number of rows removed.
        Task<int> DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default);
    }

    public sealed record PageViewInput(string Route, string Device, string Navigation, double? Lcp, double? Inp,
        double? Cls, double? Fcp, double? Ttfb, double? NavigationMs);

    public sealed record ApiCallInput(string Endpoint, string Handler, string Method, int StatusCode, double DurationMs);

    public sealed record ClientErrorInput(string Route, string Message, string Source);

    // One batch from the browser. Page is null for a batch that only carries API timings or errors.
    public sealed record TelemetryBatch(PageViewInput Page, IReadOnlyList<ApiCallInput> Api, IReadOnlyList<ClientErrorInput> Errors);

    // Date range is UTC: FromUtc is inclusive, ToUtcExclusive is not. Route is an exact page route, or null for all pages.
    public sealed record PerformanceFilter(DateTime FromUtc, DateTime ToUtcExclusive, string Route);

    // Averages of each measure. Null when there is no sample for it.
    public sealed record PageAverages(int Views, double? Lcp, double? Inp, double? Cls, double? Fcp, double? Ttfb, double? NavigationMs);

    public sealed record ApiAverages(int Calls, double? AverageMs, int Failures);

    public sealed record PerformanceOverview(PageAverages Pages, ApiAverages Api, int ClientErrors);

    public sealed record PageSummary(string Route, int Views, double? Lcp, double? Inp, double? Cls, double? Fcp, double? Ttfb, double? NavigationMs);

    public sealed record ApiSummary(string Endpoint, string Handler, int Calls, double AverageMs, int Failures);

    public sealed record DayTrend(DateTime Day, int Views, double? Lcp, double? Inp, double? Ttfb, int ApiCalls, double? ApiAverageMs);
}
