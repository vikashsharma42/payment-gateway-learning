using DineBook.Payments.Configuration;
using DineBook.Payments.Gateway;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Payments.Cashfree
{
    public class CashfreeGateway : IPaymentGateway
    {
        // Status checks are safe to repeat, so only these calls are retried.
        // Order creation is NOT retried: a retry could create a second Cashfree order.
        private const int MaxStatusAttempts = 2;

        private readonly HttpClient _http;

        public CashfreeGateway(HttpClient http)
        {
            _http = http;
        }

        public async Task<PaymentOrderResult> CreateOrderAsync(CashfreeCredentials credentials,
            decimal amount, string customerId, string customerEmail, string customerPhone,
            string returnUrl, string orderId, CancellationToken ct = default)
        {
            // The caller saves this id before the call, so a lost response can still be matched by the webhook.

            var body = new
            {
                order_id = orderId,
                order_amount = amount,
                order_currency = "INR",
                customer_details = new
                {
                    customer_id = customerId,
                    customer_email = customerEmail,
                    customer_phone = customerPhone
                },
                order_meta = new { return_url = returnUrl + "?order_id={order_id}" }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{credentials.BaseUrl}/orders")
            {
                Content = JsonContent.Create(body)
            };
            AddHeaders(req, credentials);
            // Same order id, same key: a repeated request for one order is recognised, never a second order
            req.Headers.TryAddWithoutValidation("x-idempotency-key", orderId);

            using var res = await _http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);

            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Cashfree create order failed: {raw}");

            using var doc = JsonDocument.Parse(raw);
            var sessionId = doc.RootElement.GetProperty("payment_session_id").GetString()!;

            return new PaymentOrderResult(orderId, sessionId, amount, "INR");
        }

        // Cashfree's GUID for an order (cf_order_id). The /orders/{id}/payments and terminate calls use this GUID,
        // so we look it up from the order that we stored under our own order_id.
        private async Task<string> ResolveCfOrderIdAsync(CashfreeCredentials credentials, string orderId, CancellationToken ct)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{credentials.BaseUrl}/orders/{orderId}");
            AddHeaders(req, credentials);

            using var res = await _http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Cashfree get order failed: {raw}");

            using var doc = JsonDocument.Parse(raw);
            if (!doc.RootElement.TryGetProperty("cf_order_id", out var cf) || cf.ValueKind != JsonValueKind.String)
                throw new InvalidOperationException("Cashfree order has no cf_order_id.");

            return cf.GetString()!;
        }

        // GET /orders/{order_id}/payments: the payment_status of every attempt on the order
        public async Task<IReadOnlyList<CashfreeAttemptStatus>> GetPaymentAttemptStatusesAsync(CashfreeCredentials credentials, string orderId, CancellationToken ct = default)
        {
            // The payments endpoint takes the merchant order id (the same id used for GET /orders/{id}).
            // The numeric cf_order_id gives "order_not_found" here.
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{credentials.BaseUrl}/orders/{orderId}/payments");
            AddHeaders(req, credentials);

            using var res = await _http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Cashfree get payments failed: {raw}");

            using var doc = JsonDocument.Parse(raw);
            var statuses = new List<CashfreeAttemptStatus>();
            foreach (var payment in doc.RootElement.EnumerateArray())
                statuses.Add(CashfreeStatus.ParseAttemptStatus(payment.TryGetProperty("payment_status", out var s) ? s.GetString() : null));

            return statuses;
        }

        // PATCH /orders/{id} with order_status TERMINATED. Cashfree may answer TERMINATION_REQUESTED and finish later.
        public async Task<PaymentStatusResult> TerminateOrderAsync(CashfreeCredentials credentials, string orderId, CancellationToken ct = default)
        {
            var cfOrderId = await ResolveCfOrderIdAsync(credentials, orderId, ct);
            using var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"{credentials.BaseUrl}/orders/{cfOrderId}")
            {
                Content = new StringContent("{\"order_status\":\"TERMINATED\"}", Encoding.UTF8, "application/json")
            };
            AddHeaders(req, credentials);
            req.Headers.Add("x-idempotency-key", Guid.NewGuid().ToString());

            using var res = await _http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Cashfree terminate order failed: {raw}");

            using var doc = JsonDocument.Parse(raw);
            var status = CashfreeStatus.ParseOrderStatus(doc.RootElement.TryGetProperty("order_status", out var s) ? s.GetString() : null);
            return new PaymentStatusResult(orderId, status);
        }

        // GET /orders/{order_id}/payments: the first successful payment's cf_payment_id and payment_group
        public async Task<PaidPaymentDetails> GetPaidPaymentAsync(CashfreeCredentials credentials, string orderId, CancellationToken ct = default)
        {
            // The payments endpoint takes the merchant order id (the same id used for GET /orders/{id}).
            // The numeric cf_order_id gives "order_not_found" here.
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{credentials.BaseUrl}/orders/{orderId}/payments");
            AddHeaders(req, credentials);

            using var res = await _http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Cashfree get payments failed: {raw}");

            using var doc = JsonDocument.Parse(raw);
            foreach (var payment in doc.RootElement.EnumerateArray())
            {
                var status = payment.TryGetProperty("payment_status", out var s) ? s.GetString() : null;
                if (CashfreeStatus.ParseAttemptStatus(status) != CashfreeAttemptStatus.Success)
                    continue;

                var id = payment.TryGetProperty("cf_payment_id", out var idEl) ? idEl.ToString() : null;
                var group = payment.TryGetProperty("payment_group", out var g) ? g.GetString() : null;
                return new PaidPaymentDetails(id, group, payment.GetRawText());
            }

            return null;
        }

        public async Task<PaymentStatusResult> GetOrderStatusAsync(CashfreeCredentials credentials, string orderId, CancellationToken ct = default)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"{credentials.BaseUrl}/orders/{orderId}");
                    AddHeaders(req, credentials);

                    using var res = await _http.SendAsync(req, ct);
                    var raw = await res.Content.ReadAsStringAsync(ct);

                    if (res.IsSuccessStatusCode)
                    {
                        using var doc = JsonDocument.Parse(raw);
                        var root = doc.RootElement;
                        var status = CashfreeStatus.ParseOrderStatus(root.GetProperty("order_status").GetString());

                        // order_amount is what Cashfree will collect. PaymentService checks it against the stored
                        // amount, as the webhook does, so a PAID status alone never marks a payment paid.
                        decimal? amount = root.TryGetProperty("order_amount", out var a) && a.ValueKind == JsonValueKind.Number
                            ? a.GetDecimal()
                            : null;
                        var currency = root.TryGetProperty("order_currency", out var c) && c.ValueKind == JsonValueKind.String
                            ? c.GetString()
                            : null;

                        return new PaymentStatusResult(orderId, status, amount, currency, raw);
                    }

                    if (!IsTransient(res.StatusCode) || attempt == MaxStatusAttempts)
                        throw new InvalidOperationException($"Cashfree get order failed: {raw}");
                }
                catch (HttpRequestException) when (attempt < MaxStatusAttempts)
                {
                    // Network blip: fall through to the delay and try again
                }

                // Short back-off: 300 ms, then 600 ms
                await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), ct);
            }
        }

        public async Task<RefundResult> CreateRefundAsync(CashfreeCredentials credentials,
            string orderId, string refundId, decimal amount, string note, CancellationToken ct = default)
        {
            var body = new
            {
                refund_amount = amount,
                refund_id = refundId,
                refund_note = note
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{credentials.BaseUrl}/orders/{orderId}/refunds")
            {
                Content = JsonContent.Create(body)
            };
            AddHeaders(req, credentials);

            // Not retried here. Callers retry through the same refund id, which Cashfree de-duplicates.
            using var res = await _http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);

            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Cashfree create refund failed: {raw}");

            return ParseRefund(raw, refundId);
        }

        public async Task<RefundResult> GetRefundStatusAsync(CashfreeCredentials credentials, string orderId, string refundId, CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{credentials.BaseUrl}/orders/{orderId}/refunds/{refundId}");
            AddHeaders(req, credentials);

            using var res = await _http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);

            if (!res.IsSuccessStatusCode)
                throw new InvalidOperationException($"Cashfree get refund failed: {raw}");

            return ParseRefund(raw, refundId);
        }

        private static RefundResult ParseRefund(string raw, string refundId)
        {
            using var doc = JsonDocument.Parse(raw);
            var status = CashfreeStatus.ParseRefundStatus(doc.RootElement.GetProperty("refund_status").GetString());
            return new RefundResult(refundId, status, raw);
        }

        // Cashfree signature = base64(HMAC_SHA256(signedPayload, secretKey)).
        // The docs show two forms: "timestamp.rawBody" (pseudocode) and "timestamp" + rawBody (code samples).
        // Both are accepted; the secret key is still required, so either form proves the sender.
        public bool VerifyWebhookSignature(CashfreeCredentials credentials, string rawBody, string timestamp, string signature)
        {
            // A captured webhook cannot be replayed later: its signed timestamp must be recent
            if (!IsFreshWebhookTimestamp(timestamp))
                return false;

            var provided = Encoding.UTF8.GetBytes(signature ?? string.Empty);
            return SignatureMatches(timestamp + rawBody, provided, credentials)
                || SignatureMatches(timestamp + "." + rawBody, provided, credentials);
        }

        private static bool SignatureMatches(string signedPayload, byte[] provided, CashfreeCredentials credentials)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(credentials.SecretKey));
            var computed = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload)));
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(computed), provided);
        }

        // Accepts a timestamp within five minutes of now. Cashfree sends epoch milliseconds; seconds are also accepted.
        private static bool IsFreshWebhookTimestamp(string timestamp)
        {
            if (!long.TryParse(timestamp, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var value))
                return false;

            try
            {
                var sent = value > 100_000_000_000L
                    ? DateTimeOffset.FromUnixTimeMilliseconds(value)
                    : DateTimeOffset.FromUnixTimeSeconds(value);
                return Math.Abs((DateTimeOffset.UtcNow - sent).TotalMinutes) <= 5;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        private static bool IsTransient(HttpStatusCode code) =>
            code == HttpStatusCode.TooManyRequests || (int)code >= 500;

        private static void AddHeaders(HttpRequestMessage req, CashfreeCredentials credentials)
        {
            req.Headers.Add("x-client-id", credentials.AppId);
            req.Headers.Add("x-client-secret", credentials.SecretKey);
            req.Headers.Add("x-api-version", CashfreeCredentials.ApiVersion);
        }
    }
}
