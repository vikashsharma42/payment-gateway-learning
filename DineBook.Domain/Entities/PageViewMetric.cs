using DineBook.Domain.Abstractions;
using System;

namespace DineBook.Domain.Entities
{
    public class PageViewMetric : Entity
    {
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

        public string DeviceClass { get; private set; }

        public string NavigationType { get; private set; }

        public double? Lcp { get; private set; }

        public double? Inp { get; private set; }

        public double? Cls { get; private set; }

        public double? Fcp { get; private set; }

        public double? Ttfb { get; private set; }

        public double? NavigationMs { get; private set; }

        public DateTime OccurredAt { get; private set; }

        private static string Clip(string value, int max, string fallback) =>
            string.IsNullOrEmpty(value) ? fallback : value.Length <= max ? value : value[..max];
    }
}
