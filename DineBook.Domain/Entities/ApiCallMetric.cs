using DineBook.Domain.Abstractions;
using System;

namespace DineBook.Domain.Entities
{
    // One request from a page to a DineBook endpoint, timed in the browser until the response headers arrive.
    // Endpoint is the path with ids masked (for example /Reservations/:id/Deposit). Handler is the Razor Pages ?handler= name.
    public class ApiCallMetric : Entity
    {
        // Required by EF Core
        private ApiCallMetric()
        {
        }

        public ApiCallMetric(string endpoint, string handler, string method, int statusCode, double durationMs, DateTime occurredAt)
        {
            Endpoint = Clip(endpoint, 200, "unknown");
            Handler = string.IsNullOrEmpty(handler) ? null : Clip(handler, 60, string.Empty);
            Method = Clip(method, 10, "GET");
            StatusCode = statusCode;
            DurationMs = durationMs;

            // 0 means the request never got a response (network error or abort). 4xx and 5xx count as failures.
            Failed = statusCode == 0 || statusCode >= 400;
            OccurredAt = occurredAt;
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
