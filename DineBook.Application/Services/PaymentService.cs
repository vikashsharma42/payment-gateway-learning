using DineBook.Application.Configuration;
using DineBook.Application.Events;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Specifications;
using DineBook.Domain.ValueObjects;
using DineBook.Email;
using DineBook.Email.EmailModels;
using DineBook.Infrastructure.Database;
using DineBook.Payments.Gateway;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using System;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class PaymentService : IPaymentService
    {
        // Cashfree payment sessions expire. A pending payment older than this is not reused.
        private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

        private readonly ApplicationDbContext _db;
        private readonly IPaymentGateway _gateway;
        private readonly IEmailService _email;
        private readonly IDomainEventDispatcher _events;
        private readonly ILogger<PaymentService> _logger;
        private readonly decimal _bookingAdvance;
        private readonly decimal _cancellationFee;

        public PaymentService(
            ApplicationDbContext db,
            IPaymentGateway gateway,
            IEmailService email,
            IDomainEventDispatcher events,
            ILogger<PaymentService> logger,
            IOptions<DiningOptions> dining)
        {
            _db = db;
            _bookingAdvance = dining.Value.BookingAdvance;
            _cancellationFee = dining.Value.CancellationFee;
            _gateway = gateway;
            _email = email;
            _events = events;
            _logger = logger;
        }

        public decimal BookingAdvance => _bookingAdvance;

        public decimal CancellationFee => _cancellationFee;

        // Deposits paid for this booking that are not refunded
        public async Task<decimal> DepositHeldAsync(long reservationId, CancellationToken ct = default) =>
            await _db.Payments.AsNoTracking()
                .Where(p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Paid)
                .SumAsync(p => p.Amount.Amount - p.RefundedAmount, ct);

        // Deposit money already used for food: paid, refunded, or pending and still within the session lifetime
        private async Task<decimal> UsedAdvanceAsync(long reservationId, CancellationToken ct)
        {
            var cutoff = DateTimeOffset.UtcNow - SessionLifetime;

            return await _db.Payments.AsNoTracking()
                .Where(p => p.ReservationId == reservationId
                    && p.OrderId != null
                    && (p.Status == PaymentStatus.Paid
                        || p.Status == PaymentStatus.Refunded
                        || (p.Status == PaymentStatus.Pending && p.CreatedDateTime >= cutoff)))
                .SumAsync(p => p.AdvanceApplied, ct);
        }

        // Orders of one reservation that are billed (cancelled orders are not), oldest first, with what the bill needs
        private async Task<List<Orders>> LoadBillableOrdersAsync(long reservationId, CancellationToken ct) =>
            await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant)
                .Where(o => o.ReservationId == reservationId && o.Status != OrderStatus.Cancelled)
                .OrderBy(o => o.Id)
                .AsSplitQuery()
                .ToListAsync(ct);

        // THE advance rule. Decides how much of the held deposit each order uses, for the whole reservation at once:
        //  - a paid order keeps the advance it already used;
        //  - an order with a payment in progress keeps the advance that attempt holds;
        //  - the rest of the deposit goes to the other unpaid orders in order, never more than each order's bill.
        // Checkout, the bill and the settlement all call this, so they always agree.
        private static Dictionary<long, decimal> AllocateAdvance(IReadOnlyList<Orders> orders, decimal held, DateTimeOffset now)
        {
            var allocation = new Dictionary<long, decimal>();
            var unpaidOpen = new List<Orders>();
            var committed = 0m;

            foreach (var order in orders)
            {
                if (order.IsPaid)
                {
                    var used = order.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.AdvanceApplied);
                    allocation[order.Id] = used;
                    committed += used;
                    continue;
                }

                var live = order.Payments.FirstOrDefault(p =>
                    p.Status == PaymentStatus.Pending && now - p.CreatedDateTime < SessionLifetime);
                if (live is not null)
                {
                    allocation[order.Id] = live.AdvanceApplied;
                    committed += live.AdvanceApplied;
                    continue;
                }

                unpaidOpen.Add(order);
            }

            var available = Math.Max(0m, held - committed);
            foreach (var order in unpaidOpen)
            {
                var credit = Math.Min(available, order.BillFor(order.Restaurant).Total.Amount);
                allocation[order.Id] = credit;
                available -= credit;
            }

            return allocation;
        }

        // The advance this order uses now (see AllocateAdvance). Used by checkout, so the amount charged matches the bill.
        public async Task<decimal> AdvanceCreditAsync(Orders order, CancellationToken ct = default)
        {
            var orders = await LoadBillableOrdersAsync(order.ReservationId, ct);
            var held = await DepositHeldAsync(order.ReservationId, ct);
            var allocation = AllocateAdvance(orders, held, DateTimeOffset.UtcNow);

            return allocation.TryGetValue(order.Id, out var credit) ? credit : 0m;
        }

        public async Task<PaymentOrderResult> CreateDepositAsync(
            string reservationCode, string customerEmail, string customerPhone, string returnUrl,
            string idempotencyKey, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Trim().Length > 64)
                throw new DomainException("A valid idempotency key is required.");

            var key = idempotencyKey.Trim();
            var existing = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);
            if (existing is not null)
                return ToResult(existing);

            var code = (reservationCode ?? string.Empty).Trim().ToUpperInvariant();
            var reservation = await _db.Reservations.AsNoTracking()
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Code == code, ct)
                ?? throw new DomainException("Booking not found.");

            var customer = reservation.Customer
                ?? throw new DomainException("Customer information is not available for this booking.");

            if (ApplicationUser.NormalizeEmail(customerEmail) != customer.Email
                || ApplicationUser.NormalizePhone(customerPhone) != customer.Phone)
                throw new DomainException("Customer details do not match this booking.");

            if (reservation.Status == ReservationStatus.Cancelled || reservation.Status == ReservationStatus.NoShow)
                throw new DomainException("This booking is no longer active.");

            if (_bookingAdvance <= 0m)
                throw new DomainException("No booking deposit is required.");

            if (await DepositHeldAsync(reservation.Id, ct) > 0m)
                throw new DomainException("The booking deposit is already paid.");

            var now = DateTimeOffset.UtcNow;
            var pending = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p =>
                p.ReservationId == reservation.Id && p.OrderId == null && p.Status == PaymentStatus.Pending
                && p.CreatedDateTime >= now - SessionLifetime, ct);
            if (pending is not null)
                return ToResult(pending);

            var session = await _gateway.CreateOrderAsync(
                _bookingAdvance,
                $"dep_{Guid.NewGuid():N}",
                customerEmail,
                customerPhone,
                returnUrl,
                ct);

            var payment = new Payment(
                reservation.Id,
                Money.Create(_bookingAdvance, Money.DefaultCurrency),
                session.OrderId,
                session.PaymentSessionId,
                key,
                customerEmail);
            _db.Payments.Add(payment);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Deposit {GatewayOrderId} created for booking {Code} (amount {Amount})",
                payment.GatewayOrderId, code, payment.Amount.Amount);

            return ToResult(payment);
        }

        public async Task<decimal> RefundCancelledBookingAsync(string reservationCode, CancellationToken ct = default)
        {
            var code = (reservationCode ?? string.Empty).Trim().ToUpperInvariant();
            var reservation = await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.Code == code, ct);
            if (reservation is null || reservation.Status != ReservationStatus.Cancelled)
                return 0m;

            // Tracked, so the refund id and refunded amount are saved
            var deposit = await _db.Payments.FirstOrDefaultAsync(p =>
                p.ReservationId == reservation.Id && p.OrderId == null && p.Status == PaymentStatus.Paid, ct);
            if (deposit is null)
                return 0m;

            // Once food has been paid from the deposit, it is not refunded
            if (await UsedAdvanceAsync(reservation.Id, ct) > 0m)
                return 0m;

            var refundable = Math.Max(0m, deposit.Amount.Amount - deposit.RefundedAmount - _cancellationFee);
            if (refundable <= 0m)
                return 0m;

            // The refund id is stored before calling the gateway, so a retry reuses it
            if (deposit.RefundId is null)
            {
                deposit.RecordRefundRequest($"rfnd_{Guid.NewGuid():N}");
                await _db.SaveChangesAsync(ct);
            }

            var refundId = deposit.RefundId;
            RefundResult result;
            try
            {
                result = await _gateway.CreateRefundAsync(
                    deposit.GatewayOrderId, refundId, refundable, "Booking cancelled", ct);
            }
            catch (InvalidOperationException)
            {
                // The gateway already has this refund id from an earlier attempt. Read its status instead.
                result = await _gateway.GetRefundStatusAsync(deposit.GatewayOrderId, refundId, ct);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Deposit refund {RefundId} for booking {Code} could not be sent; it is retried later", refundId, code);
                return 0m;
            }

            if (!result.IsSuccess)
            {
                if (result.Status == "CANCELLED")
                {
                    deposit.ClearRefundRequest();
                    await _db.SaveChangesAsync(ct);
                }

                return 0m;
            }

            deposit.RecordPartialRefund(refundable);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Deposit {GatewayOrderId} partly refunded ({Amount}) for booking {Code}",
                deposit.GatewayOrderId, refundable, code);

            await SendEmailSafelyAsync(
                new RefundIssuedEmailModel(deposit.CustomerEmail, deposit.GatewayOrderId, refundable), ct);

            return refundable;
        }

        public async Task<ReservationBill> GetReservationBillAsync(long reservationId, CancellationToken ct = default)
        {
            var orders = await LoadBillableOrdersAsync(reservationId, ct);
            var deposit = await DepositHeldAsync(reservationId, ct);
            var allocation = AllocateAdvance(orders, deposit, DateTimeOffset.UtcNow);

            var lines = new List<ReservationOrderBill>();
            foreach (var order in orders)
            {
                var bill = order.BillFor(order.Restaurant);
                var total = bill.Total.Amount;
                var credit = allocation.TryGetValue(order.Id, out var c) ? c : 0m;
                var paidOnline = order.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount.Amount);
                var due = order.IsPaid ? 0m : Math.Max(0m, total - credit);

                lines.Add(new ReservationOrderBill(
                    order.PublicId, order.Id, bill.Subtotal.Amount, bill.Tax.Amount, bill.AccessFee.Amount,
                    total, credit, paidOnline, due, order.IsPaid));
            }

            var grandTotal = lines.Sum(l => l.Total);
            var advanceApplied = lines.Sum(l => l.AdvanceApplied);
            var previous = lines.Sum(l => l.PaidOnline);

            return new ReservationBill(
                lines.Sum(l => l.Subtotal),
                lines.Sum(l => l.Tax),
                lines.Sum(l => l.AccessFee),
                grandTotal,
                deposit,
                advanceApplied,
                Math.Max(0m, deposit - advanceApplied),
                previous,
                Math.Max(0m, grandTotal - advanceApplied - previous),
                lines);
        }

        // Marks an order paid from the advance alone, when the advance covers all of it. No Cashfree payment is created.
        public async Task SettleFromAdvanceAsync(Guid orderPublicId, long customerId, CancellationToken ct = default)
        {
            var reservationId = await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.PublicId == orderPublicId && o.Reservation.ApplicationUserId == customerId)
                .Select(o => (long?)o.ReservationId)
                .FirstOrDefaultAsync(ct)
                ?? throw new DomainException("We couldn't find that order on your account.");

            var strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                await LockReservationAsync(reservationId, ct);
                await SettleUnderLockAsync(orderPublicId, customerId, ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);
            });
        }

        private async Task SettleUnderLockAsync(Guid orderPublicId, long customerId, CancellationToken ct)
        {
            var order = await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant)
                .Include(o => o.Reservation).ThenInclude(r => r.Customer)
                .AsSplitQuery()
                .FirstOrDefaultAsync(o => o.PublicId == orderPublicId && o.Reservation.ApplicationUserId == customerId, ct)
                ?? throw new DomainException("We couldn't find that order on your account.");

            if (order.Status == OrderStatus.Cancelled)
                throw new DomainException("This order was cancelled and cannot be paid.");

            if (order.IsPaid)
                throw new DomainException("This order has already been paid.");

            var now = DateTimeOffset.UtcNow;
            if (order.Payments.Any(p => p.Status == PaymentStatus.Pending && now - p.CreatedDateTime < SessionLifetime))
                throw new DomainException("A payment for this order is already in progress.");

            var orders = await LoadBillableOrdersAsync(order.ReservationId, ct);
            var deposit = await DepositHeldAsync(order.ReservationId, ct);
            var allocation = AllocateAdvance(orders, deposit, now);

            var total = order.BillFor(order.Restaurant).Total.Amount;
            var credit = allocation.TryGetValue(order.Id, out var c) ? c : 0m;
            if (credit <= 0m || credit < total)
                throw new DomainException("The booking advance doesn't cover this whole order. Please pay the remaining amount.");

            var key = Guid.NewGuid().ToString("N");
            var payment = new Payment(
                order, Money.Create(0m, Money.DefaultCurrency), $"adv_{key}", "booking-advance",
                $"idem_{key}", order.Reservation.Customer.Email, credit);

            _db.Payments.Add(payment);
            payment.MarkAsPaid();
            payment.RecordGatewayDetails(null, "Booking advance");
            payment.ClearDomainEvents(); // no receipt for a settlement that needed no payment, as in CreateOrderAsync
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Order {OrderId} settled from the booking advance ({Amount})", order.Id, credit);
        }

        // Takes a row lock on the booking until the transaction ends. Other payment decisions for the same booking wait.
        private async Task LockReservationAsync(long reservationId, CancellationToken ct)
        {
            if (!_db.Database.IsRelational())
                return;

            await _db.Reservations.Where(r => r.Id == reservationId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.UpdatedBy, r => r.UpdatedBy), ct);
        }

        // Fills in the transaction id and method once the gateway confirms the payment. A failure here never undoes the payment.
        private async Task EnrichWithGatewayDetailsAsync(Payment payment, CancellationToken ct)
        {
            try
            {
                var details = await _gateway.GetPaidPaymentAsync(payment.GatewayOrderId, ct);
                if (details is not null)
                    payment.RecordGatewayDetails(details.TransactionId, details.PaymentMethod);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
            {
                _logger.LogWarning(ex, "Transaction details for payment {GatewayOrderId} are not available yet", payment.GatewayOrderId);
            }
        }

        public async Task<PaymentBookingLinks> GetPaymentLinksAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.AsNoTracking()
                .Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId))
                .FirstOrDefaultAsync(ct);

            if (payment?.ReservationId is not long reservationId)
                return null;

            var reservation = await _db.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Include(r => r.Table)
                .Include(r => r.Restaurant).ThenInclude(x => x.Locations)
                .FirstOrDefaultAsync(r => r.Id == reservationId, ct);

            return reservation is null
                ? null
                : new PaymentBookingLinks(reservation.Code, reservation.Restaurant?.Slug ?? string.Empty,
                    reservation.Restaurant?.LocationSlugFor(reservation) ?? string.Empty);
        }

        public async Task<Orders> GetOrderForCustomerAsync(Guid orderPublicId, string restaurantSlug, long customerId, CancellationToken ct = default)
        {
            var order = await _db.Orders
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Include(o => o.Items)
                .ThenInclude(i => i.MenuItem)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant).ThenInclude(x => x.Locations)
                .Include(o => o.Reservation).ThenInclude(x => x.Table)
                .AsSingleQuery()
                .FirstOrDefaultAsync(o => o.PublicId == orderPublicId, ct);

            // The order must belong to this restaurant's address and to the signed-in owner of the booking.
            if (order is null
                || !string.Equals(order.Restaurant?.Slug, restaurantSlug, StringComparison.OrdinalIgnoreCase)
                || order.Reservation?.ApplicationUserId != customerId)
                return null;

            return order;
        }

        public async Task<PaymentBookingLinks> GetBookingLinksAsync(long orderId, CancellationToken ct = default)
        {
            var order = await _db.Orders
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Include(o => o.Reservation).ThenInclude(x => x.Table)
                .Include(o => o.Restaurant).ThenInclude(x => x.Locations)
                .AsSplitQuery()
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order is null)
                return null;

            return new PaymentBookingLinks(order.Reservation?.Code ?? string.Empty, order.Restaurant?.Slug ?? string.Empty,
                order.Restaurant?.LocationSlugFor(order.Reservation) ?? string.Empty);
        }

        public async Task<IReadOnlyList<Orders>> GetPayableOrdersAsync(string reservationCode, string phone, CancellationToken ct = default)
        {
            var code = (reservationCode ?? string.Empty).Trim().ToUpperInvariant();
            var normalizedPhone = ApplicationUser.NormalizePhone(phone);

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(normalizedPhone))
                throw new DomainException("We couldn't find a booking with that code and phone number. Please check them and try again.");

            var reservation = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Code == code, ct);

            if (reservation?.Customer is null || reservation.Customer.Phone != normalizedPhone)
                throw new DomainException("We couldn't find a booking with that code and phone number. Please check them and try again.");

            var orders = await _db.Orders.AsNoTracking()
                .Where(o => o.ReservationId == reservation.Id && o.Status != OrderStatus.Cancelled)
                .Include(o => o.Items)
                .ThenInclude(i => i.MenuItem)
                .Include(o => o.Payments)
                .AsSplitQuery()
                .OrderBy(o => o.Id)
                .ToListAsync(ct);

            if (orders.Count == 0)
                throw new DomainException("There is nothing to pay yet. Order some food first.");

            return orders;
        }

        public async Task<PaymentOrderResult> CreateOrderAsync(
            long orderId, string customerEmail, string customerPhone, string returnUrl,
            string idempotencyKey, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Trim().Length > 64)
                throw new DomainException("A valid idempotency key is required.");

            var key = idempotencyKey.Trim();

            var reservationId = await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.Id == orderId)
                .Select(o => (long?)o.ReservationId)
                .FirstOrDefaultAsync(ct);
            if (reservationId is null)
                return null;

            // Payments for one booking are decided one at a time: the advance each order uses cannot be taken twice.
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                await LockReservationAsync(reservationId.Value, ct);

                var result = await CreateOrderUnderLockAsync(orderId, customerEmail, customerPhone, returnUrl, key, ct);

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                return result;
            });
        }

        private async Task<PaymentOrderResult> CreateOrderUnderLockAsync(
            long orderId, string customerEmail, string customerPhone, string returnUrl, string key, CancellationToken ct)
        {
            // Same key means the same payment: retries, double clicks and browser "back" all land here.
            // Checked under the lock, so two parallel requests cannot both create a payment.
            var existing = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);
            if (existing is not null)
            {
                if (existing.OrderId != orderId)
                    throw new DomainException("This idempotency key was already used for another order.");

                return ToResult(existing);
            }

            var order = await _db.Orders.AsNoTracking()
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant)
                .Include(o => o.Reservation).ThenInclude(r => r.Customer)
                .AsSplitQuery()
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order is null)
                return null;

            var customer = order.Reservation?.Customer;
            if (customer is null)
                throw new DomainException("Customer information is not available for this booking.");

            var normalizedEmail = ApplicationUser.NormalizeEmail(customerEmail);
            var normalizedPhone = ApplicationUser.NormalizePhone(customerPhone);
            if (normalizedEmail != customer.Email || normalizedPhone != customer.Phone)
                throw new DomainException("Customer details do not match this booking.");

            if (order.Status == OrderStatus.Cancelled)
                throw new DomainException("This order was cancelled and cannot be paid.");

            if (order.IsPaid)
                throw new DomainException("This order has already been paid.");

            var now = DateTimeOffset.UtcNow;
            var pending = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Pending && now - p.CreatedDateTime < SessionLifetime);
            if (pending is not null)
                return ToResult(pending);

            // The amount is the bill less the advance this order uses (the same allocation the bill shows)
            var bill = order.BillFor(order.Restaurant).Total;
            var credit = await AdvanceCreditAsync(order, ct);
            var due = Money.Create(bill.Amount - credit, bill.Currency);

            string gatewayOrderId;
            string paymentSessionId;
            if (due.Amount > 0m)
            {
                var session = await _gateway.CreateOrderAsync(
                    due.Amount,
                    $"cust_{Guid.NewGuid():N}",
                    customerEmail,
                    customerPhone,
                    returnUrl,
                    ct);

                gatewayOrderId = session.OrderId;
                paymentSessionId = session.PaymentSessionId;
            }
            else
            {
                // The booking advance covers the whole order: nothing is sent to the gateway
                gatewayOrderId = $"adv_{Guid.NewGuid():N}";
                paymentSessionId = "booking-advance";
            }

            var payment = new Payment(order, due, gatewayOrderId, paymentSessionId, key, customerEmail, credit);
            _db.Payments.Add(payment);
            await _db.SaveChangesAsync(ct);

            if (due.Amount == 0m)
            {
                payment.MarkAsPaid();
                payment.RecordGatewayDetails(null, "Booking advance");
                payment.ClearDomainEvents();
                await _db.SaveChangesAsync(ct);
            }

            _logger.LogInformation(
                "Payment {GatewayOrderId} created for order {OrderId} (amount {Amount}, advance {Advance})",
                payment.GatewayOrderId, orderId, payment.Amount.Amount, credit);

            return ToResult(payment);
        }

        public async Task<Payment> GetOrderStatusAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null)
                return null;

            // Already confirmed: no need to call Cashfree for the status again
            if (payment.Status == PaymentStatus.Paid && payment.TransactionId is null && payment.OrderId is not null)
            {
                await EnrichWithGatewayDetailsAsync(payment, ct);
                await _db.SaveChangesAsync(ct);
            }

            if (payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.Refunded)
                return payment;

            try
            {
                var remote = await _gateway.GetOrderStatusAsync(gatewayOrderId, ct);
                if (remote.IsPaid)
                    await MarkPaidAsync(gatewayOrderId, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
            {
                // Cashfree is unreachable or returned an error. Show the stored status;
                // the webhook or the reaper will still update it later.
                _logger.LogWarning(ex, "Status check failed for payment {GatewayOrderId}", gatewayOrderId);
            }

            return payment;
        }

        public async Task<bool> HandleWebhookAsync(string rawBody, string timestamp, string signature, CancellationToken ct = default)
        {
            if (!_gateway.VerifyWebhookSignature(rawBody, timestamp, signature))
                return false;

            using var doc = JsonDocument.Parse(rawBody);
            var root = doc.RootElement;

            if (!root.TryGetProperty("type", out var type) || type.GetString() != "PAYMENT_SUCCESS_WEBHOOK")
                return true; // valid, but an event we do not act on

            var orderJson = root.GetProperty("data").GetProperty("order");
            var gatewayOrderId = orderJson.GetProperty("order_id").GetString();
            var paidAmount = orderJson.GetProperty("order_amount").GetDecimal();

            if (string.IsNullOrWhiteSpace(gatewayOrderId))
                return true;

            var payment = await _db.Payments.AsNoTracking().Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null)
            {
                _logger.LogWarning("Webhook for unknown payment {GatewayOrderId}", gatewayOrderId);
                return true;
            }

            // The signature proves Cashfree sent it, not that the customer paid the right amount
            if (paidAmount != payment.Amount.Amount)
            {
                _logger.LogError(
                    "Amount mismatch for payment {GatewayOrderId}: expected {Expected}, webhook reported {Paid}",
                    gatewayOrderId, payment.Amount.Amount, paidAmount);
                return true; // signed, but never mark paid
            }

            try
            {
                await MarkPaidAsync(gatewayOrderId, ct);
            }
            catch (DomainException ex)
            {
                _logger.LogWarning(ex, "Webhook could not change payment {GatewayOrderId}", gatewayOrderId);
            }

            return true;
        }

        public async Task<bool> MarkPaidAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null || !payment.MarkAsPaid())
                return false;

            await EnrichWithGatewayDetailsAsync(payment, ct);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Payment {GatewayOrderId} marked paid", gatewayOrderId);

            // The receipt email is a side effect of the saved change. It runs from the domain event.
            await _events.DispatchAsync(payment.DomainEvents, ct);
            payment.ClearDomainEvents();

            return true;
        }

        public async Task<Payment> RefundAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null)
                return null;

            if (payment.Status == PaymentStatus.Refunded)
                return payment;

            // The refund id is stored before calling Cashfree, so a retry reuses the same id.
            // Cashfree rejects a duplicate id, which means a refund can never be issued twice.
            if (payment.RefundId is null)
            {
                payment.RecordRefundRequest($"rfnd_{Guid.NewGuid():N}"); // throws unless the payment is paid
                await _db.SaveChangesAsync(ct);
            }

            var refundId = payment.RefundId;

            RefundResult result;
            try
            {
                result = await _gateway.CreateRefundAsync(
                    payment.GatewayOrderId, refundId, payment.Amount.Amount, "Refund issued by merchant", ct);
            }
            catch (InvalidOperationException)
            {
                // Cashfree already has this refund id from an earlier attempt. Read its status instead.
                result = await _gateway.GetRefundStatusAsync(payment.GatewayOrderId, refundId, ct);
            }

            if (result.IsSuccess)
            {
                if (payment.MarkAsRefunded())
                {
                    await _db.SaveChangesAsync(ct);
                    _logger.LogInformation("Payment {GatewayOrderId} refunded (refund {RefundId})", gatewayOrderId, refundId);

                    await SendEmailSafelyAsync(
                        new RefundIssuedEmailModel(payment.CustomerEmail, payment.GatewayOrderId, payment.Amount.Amount), ct);
                }

                return payment;
            }

            if (result.Status == "CANCELLED")
            {
                // Cashfree cancelled this attempt, so the next request may use a new refund id
                payment.ClearRefundRequest();
                await _db.SaveChangesAsync(ct);
            }

            // PENDING: the payment stays Paid with its refund id. Call RefundAsync again later to reconcile.
            _logger.LogInformation("Refund {RefundId} for payment {GatewayOrderId} is {Status}", refundId, gatewayOrderId, result.Status);
            return payment;
        }

        private async Task SendEmailSafelyAsync(BaseEmailModel message, CancellationToken ct)
        {
            try
            {
                await _email.SendAsync(message, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A failed email must never undo a payment or refund that already succeeded
                _logger.LogWarning(ex, "Email '{Subject}' could not be sent", message.Subject);
            }
        }

        private static PaymentOrderResult ToResult(Payment payment) =>
            new PaymentOrderResult(payment.GatewayOrderId, payment.PaymentSessionId, payment.Amount.Amount, payment.Amount.Currency);
    }
}
