using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Payments
{
    // Cashfree calls this server to server when a payment succeeds. Anonymous, and no form token.
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting("webhook")]
    public class WebhookModel : PageModel
    {
        private const int MaxBodyBytes = 64 * 1024;

        private readonly IPaymentService _payments;
        private readonly ILogger<WebhookModel> _logger;

        public WebhookModel(IPaymentService payments, ILogger<WebhookModel> logger)
        {
            _payments = payments;
            _logger = logger;
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (Request.ContentLength is > MaxBodyBytes)
            {
                _logger.LogWarning("Webhook rejected: body of {Length} bytes is over the {Max} byte limit", Request.ContentLength, MaxBodyBytes);
                return StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            // Read in chunks and stop at the cap, so a request without Content-Length cannot fill memory first
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int read;
            while ((read = await Request.Body.ReadAsync(chunk.AsMemory(0, chunk.Length), ct)) > 0)
            {
                if (buffer.Length + read > MaxBodyBytes)
                {
                    _logger.LogWarning("Webhook rejected: body is over the {Max} byte limit", MaxBodyBytes);
                    return StatusCode(StatusCodes.Status413PayloadTooLarge);
                }

                await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
            }

            var body = Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);

            var timestamp = Request.Headers["x-webhook-timestamp"].ToString();
            var signature = Request.Headers["x-webhook-signature"].ToString();

            try
            {
                // Returns false when the signature does not match. Payments are only marked paid after the amount is checked.
                var accepted = await _payments.HandleWebhookAsync(body, timestamp, signature, ct);
                if (accepted)
                    return StatusCode(StatusCodes.Status200OK);

                // Not signed by Cashfree (or stale, or for an unknown payment). Logged so repeated failures are visible.
                _logger.LogWarning("Webhook rejected: signature, timestamp or payment check failed");
                return StatusCode(StatusCodes.Status401Unauthorized);
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                // Signed but malformed body. Retrying the same body will not succeed, so answer 200 and log it
                // instead of making the gateway retry in a loop.
                _logger.LogWarning(ex, "Webhook body could not be processed");
                return StatusCode(StatusCodes.Status200OK);
            }
        }
    }
}