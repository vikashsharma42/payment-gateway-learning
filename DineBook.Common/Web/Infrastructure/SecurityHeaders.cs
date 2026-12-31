using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Infrastructure
{
    public static class SecurityHeadersExtensions
    {
        // Each request gets its own nonce. Inline scripts carry it (nonce="@Context.CspNonce()"); other scripts are refused.
        public const string CspNonceKey = "CspNonce";

        public static string CspNonce(this HttpContext context) =>
            context.Items.TryGetValue(CspNonceKey, out var nonce) && nonce is string value ? value : string.Empty;

        // Production policy. Bootstrap is served from this site (wwwroot/lib), so no third-party CDN is needed.
        // Cashfree: the checkout SDK script and frames, and the form that posts the payment to the Cashfree checkout page.
        private const string ContentSecurityPolicy =
            "default-src 'self'; " +
            "script-src 'self' https://sdk.cashfree.com; " +
            "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
            "font-src 'self' https://fonts.gstatic.com; " +
            "img-src 'self' https: data:; " +
            "connect-src 'self' https://api.cashfree.com https://sandbox.cashfree.com https://*.cashfree.com https://countriesnow.space; " +
            "frame-src https://sdk.cashfree.com https://api.cashfree.com https://sandbox.cashfree.com https://payments.cashfree.com https://payments-test.cashfree.com; " +
            "frame-ancestors 'none'; " +
            "base-uri 'self'; " +
            "object-src 'none'; " +
            "form-action 'self' https://*.cashfree.com";

        // Development adds the local tooling connections: Browser Link (SignalR over http) and browser refresh (websocket).
        // Only the local dev server gets them, so the production policy is unchanged.
        private const string DevelopmentConnectSources = " http://localhost:* ws://localhost:* wss://localhost:*";

        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, bool isDevelopment = false)
        {
            var policy = isDevelopment
                ? ContentSecurityPolicy.Replace("connect-src 'self' ", "connect-src 'self'" + DevelopmentConnectSources + " ")
                : ContentSecurityPolicy;

            return app.Use(async (context, next) =>
            {
                var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
                context.Items[CspNonceKey] = nonce;

                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";
                headers["Content-Security-Policy"] = policy.Replace("script-src 'self' ", "script-src 'self' 'nonce-" + nonce + "' ");

                // Dynamic pages hold per-user or per-order data, so no cache may keep them. Signed-in pages are
                // not stored at all (shared terminals in restaurants); anonymous pages must be revalidated.
                // A page that set its own Cache-Control is left alone, and static files set theirs earlier
                // (Startup.CacheControlFor), so they are not changed here.
                context.Response.OnStarting(() =>
                {
                    if (!headers.ContainsKey("Cache-Control"))
                    {
                        headers["Cache-Control"] = context.User.Identity?.IsAuthenticated == true
                            ? "no-store"
                            : "private, no-cache";
                    }

                    return Task.CompletedTask;
                });

                await next();
            });
        }
    }
}