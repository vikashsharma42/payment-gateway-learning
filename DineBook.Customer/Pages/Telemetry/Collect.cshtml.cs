using DineBook.Application.Configuration;
using DineBook.Application.Services;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Telemetry
{
    // Receives performance batches from wwwroot/js/rum.js (navigator.sendBeacon, or fetch as a fallback).
    // Anonymous, and no form token, because a beacon cannot send one. The request is protected by these checks instead:
    //   - the body must be JSON, so a cross-site form cannot send it;
    //   - the Origin must be this site (a cross-site page would also need a CORS preflight, which this site never allows);
    //   - the body is capped and every value is checked by PerformanceService;
    //   - the address is rate limited ("telemetry" policy in Startup.cs).
    // The answer is always 204 when the batch is well formed, even if storing it fails, so a page is never affected.
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting("telemetry")]
    public class CollectModel : PageModel
    {
        private const int MaxBodyBytes = 16 * 1024;

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        private readonly IPerformanceService _performance;
        private readonly IOptions<MonitoringOptions> _options;
        private readonly ILogger<CollectModel> _logger;

        public CollectModel(IPerformanceService performance, IOptions<MonitoringOptions> options, ILogger<CollectModel> logger)
        {
            _performance = performance;
            _options = options;
            _logger = logger;
        }

        // Only POST is used. A GET gets no page.
        public IActionResult OnGet() => NotFound();

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!_options.Value.Enabled)
                return ProblemAnswer(StatusCodes.Status404NotFound, "Not found");

            if (!IsSameSiteJson())
                return ProblemAnswer(StatusCodes.Status403Forbidden, "Request refused");

            if (Request.ContentLength is > MaxBodyBytes)
                return ProblemAnswer(StatusCodes.Status413PayloadTooLarge, "Batch too large");

            byte[] body;
            try
            {
                body = await ReadBodyAsync(ct);
            }
            catch (InvalidDataException)
            {
                return ProblemAnswer(StatusCodes.Status413PayloadTooLarge, "Batch too large");
            }

            TelemetryBatchDto dto;
            try
            {
                dto = JsonSerializer.Deserialize<TelemetryBatchDto>(body, JsonOptions);
            }
            catch (JsonException)
            {
                return ProblemAnswer(StatusCodes.Status400BadRequest, "Malformed batch");
            }

            if (dto is null)
                return ProblemAnswer(StatusCodes.Status400BadRequest, "Malformed batch");

            try
            {
                await _performance.RecordAsync(ToBatch(dto), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Only the exception type is logged: messages can contain database details
                _logger.LogWarning("Performance batch not stored: {ErrorType}", ex.GetType().Name);
            }

            return new NoContentResult();
        }

        // Errors use ProblemDetails with the trace id. The browser ignores the body of a beacon answer.
        private ObjectResult ProblemAnswer(int status, string title) =>
            StatusCode(status, new ProblemDetails
            {
                Status = status,
                Title = title,
                Extensions = { ["traceId"] = HttpContext.TraceIdentifier }
            });

        // JSON content type, and an Origin header whose host is this site
        private bool IsSameSiteJson()
        {
            var contentType = Request.ContentType ?? string.Empty;
            if (!contentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
                return false;

            var origin = Request.Headers["Origin"].ToString();
            return Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                   && string.Equals(uri.Authority, Request.Host.Value, StringComparison.OrdinalIgnoreCase);
        }

        // Reads at most MaxBodyBytes. A longer body (with no Content-Length) is refused.
        private async Task<byte[]> ReadBodyAsync(CancellationToken ct)
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[4096];
            int read;
            while ((read = await Request.Body.ReadAsync(chunk.AsMemory(), ct)) > 0)
            {
                if (buffer.Length + read > MaxBodyBytes)
                    throw new InvalidDataException("Body too large");

                await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
            }

            return buffer.ToArray();
        }

        // Maps the wire format to the service input. Lists are cut to the batch limits here as well.
        private static TelemetryBatch ToBatch(TelemetryBatchDto dto)
        {
            var page = dto.Page is null
                ? null
                : new PageViewInput(
                    Cut(dto.Page.Route, 200),
                    Cut(dto.Page.Device, 10),
                    Cut(dto.Page.Navigation, 20),
                    dto.Page.Lcp,
                    dto.Page.Inp,
                    dto.Page.Cls,
                    dto.Page.Fcp,
                    dto.Page.Ttfb,
                    dto.Page.NavigationMs);

            var api = (dto.Api ?? Array.Empty<TelemetryApiDto>())
                .Where(a => a is not null)
                .Take(PerformanceService.MaxApiPerBatch)
                .Select(a => new ApiCallInput(
                    Cut(a.Endpoint, 200),
                    Cut(a.Handler, 60),
                    Cut(a.Method, 10)?.ToUpperInvariant(),
                    a.Status ?? -1,
                    a.DurationMs ?? -1))
                .ToList();

            var errors = (dto.Errors ?? Array.Empty<TelemetryErrorDto>())
                .Where(e => e is not null)
                .Take(PerformanceService.MaxErrorsPerBatch)
                .Select(e => new ClientErrorInput(Cut(e.Route, 200), Cut(e.Message, 1000), Cut(e.Source, 200)))
                .ToList();

            return new TelemetryBatch(page, api, errors);
        }

        private static string Cut(string value, int max) =>
            value is null ? null : value.Length > max ? value[..max] : value;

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
}
