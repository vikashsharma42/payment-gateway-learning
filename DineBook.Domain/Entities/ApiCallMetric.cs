using DineBook.Domain.Abstractions;
using System;

namespace DineBook.Domain.Entities
{
    public class ApiCallMetric : Entity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private ApiCallMetric()
        {
        }

        public ApiCallMetric(string endpoint, string handler, string method, int statusCode, double durationMs)
        {
            Endpoint = Clip(endpoint, 200, "unknown");
            Handler = string.IsNullOrEmpty(handler) ? null : Clip(handler, 60, string.Empty);
            Method = Clip(method, 10, "GET");
            StatusCode = statusCode;
            DurationMs = durationMs;
            Failed = statusCode == 0 || statusCode >= 400;
            OccurredAt = DateTime.UtcNow;
        }

        public string Endpoint { get; private set; }

        public string Handler { get; private set; }

        public string Method { get; private set; }

        public int StatusCode { get; private set; }

        public double DurationMs { get; private set; }

        public bool Failed { get; private set; }

        public DateTime OccurredAt { get; private set; }

        private static string Clip(string value, int max, string fallback) =>
            string.IsNullOrEmpty(value) ? fallback : value.Length <= max ? value : value[..max];
    }
}
