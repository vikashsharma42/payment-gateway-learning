using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DineBook.Web.Infrastructure
{
    // Labels and counts for one view of a chart, in the same order
    public sealed record OrderSeries(IReadOnlyList<string> Labels, IReadOnlyList<int> Values);

    // Order counts for the four period views: day, week, month and year
    public sealed record OrderChart(OrderSeries Day, OrderSeries Week, OrderSeries Month, OrderSeries Year);

    // A chart panel to render with the _OrderChartPanel partial
    public sealed record OrderChartPanel(OrderChart Chart, string ChartId, string Subtitle);

    public static class OrderChartBuilder
    {
        public static readonly OrderSeries NoData = new(Array.Empty<string>(), Array.Empty<int>());

        // The earliest moment any of the four views needs: 1 January four years back (UTC)
        public static DateTimeOffset Since(DateTime localNow)
        {
            var offset = localNow - DateTime.UtcNow;
            return new DateTimeOffset(new DateTime(localNow.Year - 4, 1, 1) - offset, TimeSpan.Zero);
        }

        // placedUtc: order times (UTC) from Since(localNow) onwards. localNow is the app's local time.
        public static OrderChart Build(IEnumerable<DateTimeOffset> placedUtc, DateTime localNow)
        {
            var today = localNow.Date;
            // India has no daylight saving time, so one fixed offset from UTC is enough
            var offset = localNow - DateTime.UtcNow;
            var dates = placedUtc.Select(c => (c.UtcDateTime + offset).Date).ToList();
            var thisWeek = StartOfWeek(today);

            return new OrderChart(
                Day: BuildSeries(dates, today.AddDays(-29), 30, d => d.Date, d => d.AddDays(1), "dd MMM"),
                Week: BuildSeries(dates, thisWeek.AddDays(-7 * 11), 12, StartOfWeek, d => d.AddDays(7), "dd MMM"),
                Month: BuildSeries(dates, new DateTime(today.Year, today.Month, 1).AddMonths(-11), 12,
                    d => new DateTime(d.Year, d.Month, 1), d => d.AddMonths(1), "MMM yy"),
                Year: BuildSeries(dates, new DateTime(today.Year - 4, 1, 1), 5,
                    d => new DateTime(d.Year, 1, 1), d => d.AddYears(1), "yyyy"));
        }

        // Counts the dates in each bucket, starting at firstStart, for count buckets
        private static OrderSeries BuildSeries(IReadOnlyList<DateTime> dates, DateTime firstStart, int count,
            Func<DateTime, DateTime> bucketOf, Func<DateTime, DateTime> next, string format)
        {
            var counts = dates.GroupBy(bucketOf).ToDictionary(g => g.Key, g => g.Count());
            var labels = new List<string>(count);
            var values = new List<int>(count);

            var start = firstStart;
            for (var i = 0; i < count; i++)
            {
                labels.Add(start.ToString(format, CultureInfo.InvariantCulture));
                values.Add(counts.TryGetValue(start, out var n) ? n : 0);
                start = next(start);
            }

            return new OrderSeries(labels, values);
        }

        // Weeks start on Monday
        private static DateTime StartOfWeek(DateTime d) => d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));
    }
}
