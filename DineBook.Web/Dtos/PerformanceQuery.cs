using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Dtos
{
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
