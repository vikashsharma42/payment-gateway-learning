using DineBook.Domain.Abstractions;
using System;

namespace DineBook.Domain.Entities
{
    // One page view measured in the visitor's browser: Core Web Vitals and navigation timings.
    // Route is the page route (for example /Restaurants/Index). It never holds a query string or a record id.
    public class PageViewMetric : Entity
    {
        // Required by EF Core
        private PageViewMetric()
        {
        }

        public PageViewMetric(
            string route,
            string deviceClass,
            string navigationType,
            double? lcp,
            double? inp,
            double? cls,
            double? fcp,
            double? ttfb,
            double? navigationMs,
            DateTime occurredAt)
        {
            Route = Clip(route, 200, "unknown");
            DeviceClass = Clip(deviceClass, 10, "other");
            NavigationType = Clip(navigationType, 20, "other");
            Lcp = lcp;
            Inp = inp;
            Cls = cls;
            Fcp = fcp;
            Ttfb = ttfb;
            NavigationMs = navigationMs;
            OccurredAt = occurredAt;
        }

        public string Route { get; private set; }

        // "mobile", "desktop" or "other"
        public string DeviceClass { get; private set; }

        // "navigate", "reload", "back_forward", "prerender" or "other"
        public string NavigationType { get; private set; }

        // Milliseconds. CLS is a unitless score.
        public double? Lcp { get; private set; }

        public double? Inp { get; private set; }

        public double? Cls { get; private set; }

        public double? Fcp { get; private set; }

        public double? Ttfb { get; private set; }

        public double? NavigationMs { get; private set; }

        // UTC. Set by the server when the batch arrives, never by the browser
        public DateTime OccurredAt { get; private set; }

        private static string Clip(string value, int max, string fallback) =>
            string.IsNullOrEmpty(value) ? fallback : value.Length <= max ? value : value[..max];
    }
}
