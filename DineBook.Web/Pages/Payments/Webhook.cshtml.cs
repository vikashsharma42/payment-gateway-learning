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

namespace DineBook.Web.Pages.Payments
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
                return StatusCode(StatusCodes.Status413PayloadTooLarge);

            string body;
            using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
            {
                body = await reader.ReadToEndAsync(ct);
            }

            if (Encoding.UTF8.GetByteCount(body) > MaxBodyBytes)
                return StatusCode(StatusCodes.Status413PayloadTooLarge);

            var timestamp = Request.Headers["x-webhook-timestamp"].ToString();
            var signature = Request.Headers["x-webhook-signature"].ToString();

            try
            {
                // Returns false when the signature does not match. Payments are only marked paid after the amount is checked.
                var accepted = await _payments.HandleWebhookAsync(body, timestamp, signature, ct);
                return accepted ? StatusCode(StatusCodes.Status200OK) : StatusCode(StatusCodes.Status401Unauthorized);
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
