using System.Collections.Generic;

namespace DineBook.Web.Dtos
{
    // One batch from wwwroot/js/rum.js. Every field is optional on the wire; the service checks each value.
    public class TelemetryBatchDto
    {
        public TelemetryPageDto Page { get; set; }

        public IReadOnlyList<TelemetryApiDto> Api { get; set; }

        public IReadOnlyList<TelemetryErrorDto> Errors { get; set; }
    }

    public class TelemetryPageDto
    {
        public string Route { get; set; }

        public string Device { get; set; }

        public string Navigation { get; set; }

        public double? Lcp { get; set; }

        public double? Inp { get; set; }

        public double? Cls { get; set; }

        public double? Fcp { get; set; }

        public double? Ttfb { get; set; }

        public double? NavigationMs { get; set; }
    }

    public class TelemetryApiDto
    {
        public string Endpoint { get; set; }

        public string Handler { get; set; }

        public string Method { get; set; }

        public int? Status { get; set; }

        public double? DurationMs { get; set; }
    }

    public class TelemetryErrorDto
    {
        public string Route { get; set; }

        public string Message { get; set; }

        public string Source { get; set; }
    }
}
