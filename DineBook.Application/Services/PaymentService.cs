using DineBook.Application.Configuration;
using DineBook.Application.Security;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using DineBook.Domain.Specifications;
using DineBook.Domain.ValueObjects;
using DineBook.Email;
using DineBook.Email.EmailModels;
using DineBook.Infrastructure.Database;
using DineBook.Payments.Configuration;
using DineBook.Payments.Gateway;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class PaymentService : IPaymentService
    {
        // A pending food payment older than this is not reused (from DiningOptions). Deposits use the booking's own window.
        private readonly TimeSpan _orderSessionLifetime;

        private const int RefundRetryBatchSize = 50;

        private readonly ApplicationDbContext _db;
        private readonly IPaymentGateway _gateway;
        private readonly IPaymentSecretProtector _secrets;
        private readonly IEmailService _email;
        private readonly ILogger<PaymentService> _logger;

        // The Cashfree mode for new payments, chosen once from the hosting environment: production only when the app runs as Production.
        // Development and Staging use the sandbox account. Each restaurant's keys still come from the database.
        private readonly string _activeEnvironment;

        public PaymentService(
            ApplicationDbContext db,
            IPaymentGateway gateway,
            IPaymentSecretProtector secrets,
            IEmailService email,
                                    IOptions<DiningOptions> options,
            ILogger<PaymentService> logger,
            IHostEnvironment hostEnvironment)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(hostEnvironment);

            _db = db;
            _orderSessionLifetime = TimeSpan.FromMinutes(options.Value.PaymentSessionMinutes);
            _gateway = gateway;
            _secrets = secrets;
            _email = email;
            _logger = logger;
            _activeEnvironment = hostEnvironment.IsProduction() ? "production" : "sandbox";
        }

        // The customer's email, read through the relationship: payment -> order -> reservation -> customer
        // (a booking-advance payment has no order, so it goes payment -> reservation -> customer)
        private async Task<string> CustomerEmailAsync(Payment payment, CancellationToken ct)
        {
            if (payment.OrderId is long orderId)
            {
                return await _db.Orders.AsNoTracking()
                    .Where(o => o.Id == orderId)
                    .Select(o => o.Reservation.Customer.Email)
                    .FirstOrDefaultAsync(ct);
            }

            return await _db.Reservations.AsNoTracking()
                .Where(r => r.Id == payment.ReservationId)
                .Select(r => r.Customer.Email)
                .FirstOrDefaultAsync(ct);
        }

        // Sends an email right after the change is saved. A failed email is logged and never undoes the change.
        private async Task SendEmailAsync(BaseEmailModel model, CancellationToken ct)
        {
            try
            {
                await _email.SendAsync(model, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Email {EmailType} could not be sent", model.GetType().Name);
            }
        }

        // Deposit attempts that failed only because the payment provider did not answer are not counted against the
        // customer's retries, but they are capped so a long outage cannot allow unlimited attempts.
        private const int MaxGatewayErrorDepositAttempts = 5;

        public async Task<bool> IsDepositRefundDueAsync(string reservationCode, CancellationToken ct = default)
        {
            var code = (reservationCode ?? string.Empty).Trim().ToUpperInvariant();
            var reservation = await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.Code == code, ct);
            if (reservation is null || reservation.Status != ReservationStatus.Cancelled)
                return false;

            var deposit = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p =>
                p.ReservationId == reservation.Id && p.OrderId == null && p.Status == PaymentStatus.Paid, ct);
            if (deposit is null)
                return false;

            // Same rules as RefundCancelledBookingAsync: nothing is due once food used the deposit or the refund is done
            if (await UsedAdvanceAsync(reservation.Id, ct) > 0m)
                return false;

            return deposit.Amount.Amount - deposit.RefundedAmount - reservation.CancellationCharge > 0m;
        }

        public async Task<decimal> DepositHeldAsync(long reservationId, CancellationToken ct = default) =>
            await _db.Payments.AsNoTracking()
                .Where(p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Paid)
                .SumAsync(p => p.Amount.Amount - p.RefundedAmount, ct);

        // Deposit that food orders may still use. A deposit with a refund requested or done is excluded, so checkout
        // cannot spend money that is on its way back to the customer (see RefundCancelledBookingAsync).
        private async Task<decimal> AdvanceAvailableAsync(long reservationId, CancellationToken ct) =>
            await _db.Payments.AsNoTracking()
                .Where(p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Paid
                    && p.RefundId == null)
                .SumAsync(p => p.Amount.Amount - p.RefundedAmount, ct);

        // Deposit money already used for food: paid, refunded, or pending and still within the session lifetime
        private async Task<decimal> UsedAdvanceAsync(long reservationId, CancellationToken ct)
        {
            var cutoff = DateTimeOffset.UtcNow - _orderSessionLifetime;

            return await _db.Payments.AsNoTracking()
                .Where(p => p.ReservationId == reservationId
                    && p.OrderId != null
                    && (p.Status == PaymentStatus.Paid
                        || (p.Status == PaymentStatus.Pending && p.CreatedDateTime >= cutoff)))
                .SumAsync(p => p.AdvanceApplied, ct);
        }

        // Orders of the given reservations that are billed (cancelled orders are not), oldest first, with what the bill needs
        private async Task<List<Orders>> LoadBillableOrdersAsync(List<long> reservationIds, CancellationToken ct) =>
            await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Include(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant)
                .Where(o => reservationIds.Contains(o.ReservationId) && o.Status != OrderStatus.Cancelled)
                .OrderBy(o => o.Id)
                .AsSplitQuery()
                .ToListAsync(ct);

        // THE advance rule. Decides how much of the held deposit each order uses, for the whole reservation at once:
        //  - a paid order keeps the advance it already used;
        //  - an order with a payment in progress keeps the advance that attempt holds;
        //  - the rest of the deposit goes to the other unpaid orders in order, never more than each order's bill.
        // Checkout, the bill and the settlement all call this, so they always agree.
        private Dictionary<long, decimal> AllocateAdvance(IReadOnlyList<Orders> orders, decimal held, DateTimeOffset now)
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
                    p.Status == PaymentStatus.Pending && now - p.CreatedDateTime < _orderSessionLifetime);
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
                var credit = Math.Min(available, order.CalculateBill().Total.Amount);
                allocation[order.Id] = credit;
                available -= credit;
            }

            return allocation;
        }

        // The advance this order uses now (see AllocateAdvance). Used by checkout, so the amount charged matches the bill.
        public async Task<decimal> AdvanceCreditAsync(Orders order, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            var orders = await LoadBillableOrdersAsync(new List<long> { order.ReservationId }, ct);
            var held = await AdvanceAvailableAsync(order.ReservationId, ct);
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
            var code = (reservationCode ?? string.Empty).Trim().ToUpperInvariant();
            var reservationId = await _db.Reservations.AsNoTracking()
                .Where(r => r.Code == code)
                .Select(r => (long?)r.Id)
                .FirstOrDefaultAsync(ct)
                ?? throw new DomainException("Booking not found.");

            // Deposits are decided under the same booking lock as checkout and refunds, so two parallel requests
            // (double click, two tabs) cannot both create a Cashfree order for the deposit.
            return await RunUnderReservationLockAsync(reservationId,
                () => CreateDepositUnderLockAsync(reservationId, code, customerEmail, customerPhone, returnUrl, key, ct), ct);
        }

        private async Task<PaymentOrderResult> CreateDepositUnderLockAsync(
            long reservationId, string code, string customerEmail, string customerPhone, string returnUrl,
            string key, CancellationToken ct)
        {
            // Same key means the same payment, but only for this booking's deposit
            var existing = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);
            if (existing is not null)
            {
                if (existing.ReservationId != reservationId || existing.OrderId is not null)
                    throw new DomainException("This idempotency key was already used for another payment.");

                return ToResult(existing);
            }

            var reservation = await _db.Reservations
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Id == reservationId, ct)
                ?? throw new DomainException("Booking not found.");

            // Each failed attempt stays as a Failed deposit payment. The domain decides how many may start.
            var failedAttempts = await _db.Payments.AsNoTracking()
                .CountAsync(p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Failed
                    && p.FailureReason != PaymentFailureReason.GatewayError, ct);

            var gatewayErrors = await _db.Payments.AsNoTracking()
                .CountAsync(p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Failed
                    && p.FailureReason == PaymentFailureReason.GatewayError, ct);
            if (gatewayErrors >= MaxGatewayErrorDepositAttempts)
                throw new DomainException("The payment provider has not responded for several attempts. Please contact the restaurant.");

            if (!ReservationRules.CanStartDepositAttempt(failedAttempts, reservation.MaxDepositRetries))
                throw new DomainException("You have used all the deposit attempts for this booking. Please contact the restaurant.");

            var customer = reservation.Customer
                ?? throw new DomainException("Customer information is not available for this booking.");

            if (customerEmail != customer.Email
                || ApplicationUser.NormalizePhone(customerPhone) != customer.Phone)
                throw new DomainException("Customer details do not match this booking.");

            if (reservation.Status == ReservationStatus.Cancelled || reservation.Status == ReservationStatus.NoShow)
                throw new DomainException("This booking is no longer active.");

            if (reservation.Status == ReservationStatus.PendingPayment
                && !ReservationRules.IsDepositWindowOpen(reservation.CreatedDateTime, DateTimeOffset.UtcNow, reservation.DepositWindowMinutes))
                throw new DomainException("This booking was not paid in time, so the table was released. Please book again.");

            if (!reservation.HasDeposit)
                throw new DomainException("No booking deposit is required.");

            if (await DepositHeldAsync(reservation.Id, ct) > 0m)
                throw new DomainException("The booking deposit is already paid.");

            var now = DateTimeOffset.UtcNow;
            var pending = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p =>
                p.ReservationId == reservation.Id && p.OrderId == null && p.Status == PaymentStatus.Pending
                && p.CreatedDateTime >= now - TimeSpan.FromMinutes(reservation.DepositWindowMinutes), ct);
            if (pending is not null)
                return ToResult(pending);

            // The row is saved BEFORE Cashfree hears about the order, so no order can exist without a row
            var gatewayOrderId = $"dep_{Guid.NewGuid():N}";
            var payment = new Payment(PaymentPurpose.ReservationDeposit, gatewayOrderId, string.Empty, key);
            payment.UpdateAmount(new Money(reservation.DepositAmount, Money.DefaultCurrency));
            reservation.AddPayment(payment);
            payment.RecordGatewayEnvironment(_activeEnvironment);
            _db.Payments.Add(payment);
            await _db.SaveChangesAsync(ct);

            await AttachGatewaySessionAsync(payment, reservation.DepositAmount, $"res_{reservation.Id}",
                customerEmail, customerPhone, returnUrl, ct);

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

            // Food paid online on this cancelled booking goes back first. Its advance comes back with the deposit below.
            await RefundPaidFoodOfBookingAsync(reservation.Id, ct);

            // Step 1, under the booking lock: decide whether a refund is due and store its refund id.
            // Checkout takes the same lock. Once the refund id is stored, AdvanceAvailableAsync no longer counts the
            // deposit, so checkout cannot spend it; and if checkout used it first, UsedAdvanceAsync sees that here.
            // The id is committed before calling the gateway, so a retry reuses it and Cashfree rejects a duplicate.
            var request = await RunUnderReservationLockAsync(reservation.Id,
                () => PrepareDepositRefundAsync(reservation.Id, ct), ct);
            if (request is null)
                return 0m;

            var deposit = request.Deposit;
            var refundId = request.RefundId;
            var refundable = request.Amount;

            // Step 2, outside the lock: the gateway call, with the restaurant's own Cashfree account
            var cashfree = await CredentialsForGatewayOrderAsync(deposit.GatewayOrderId, ct);
            RefundResult result;
            try
            {
                result = await _gateway.CreateRefundAsync(
                    cashfree, deposit.GatewayOrderId, refundId, refundable, "Booking cancelled", ct);
            }
            catch (InvalidOperationException)
            {
                // The gateway already has this refund id from an earlier attempt. Read its status instead.
                result = await _gateway.GetRefundStatusAsync(cashfree, deposit.GatewayOrderId, refundId, ct);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Deposit refund {RefundId} for booking {Code} could not be sent; it is retried later", refundId, code);
                return 0m;
            }

            // Step 3, under the lock again: record the outcome once. Two overlapping requests for the same refund id
            // both reach here; the second sees the refund already recorded and sends no second email.
            var recorded = await RunUnderReservationLockAsync(reservation.Id, async () =>
            {
                await _db.Entry(deposit).ReloadAsync(ct);
                if (deposit.RefundId != refundId)
                    return false;

                // Keep Cashfree's answer for this refund, whatever it says
                deposit.RecordGatewayRefund(result.RawJson);
                await _db.SaveChangesAsync(ct);

                if (!result.IsSuccess)
                {
                    if (result.Status == CashfreeRefundStatus.Cancelled)
                    {
                        deposit.ClearRefundRequest();
                        await _db.SaveChangesAsync(ct);
                    }

                    return false;
                }

                if (deposit.RefundedAmount > 0m)
                    return false; // already recorded by another request

                deposit.RecordPartialRefund(refundable);
                await SendEmailAsync(new RefundIssuedEmailModel((await CustomerEmailAsync(deposit, ct)), deposit.GatewayOrderId, refundable), ct);
                await _db.SaveChangesAsync(ct);
                return true;
            }, ct);

            if (!recorded)
                return 0m;

            _logger.LogInformation("Deposit {GatewayOrderId} partly refunded ({Amount}) for booking {Code}",
                deposit.GatewayOrderId, refundable, code);

            return refundable;
        }

        private sealed record DepositRefundRequest(Payment Deposit, string RefundId, decimal Amount);

        // Runs under the booking lock. Returns null when no refund is due.
        private async Task<DepositRefundRequest> PrepareDepositRefundAsync(long reservationId, CancellationToken ct)
        {
            // Tracked, so the refund id and refunded amount are saved
            var deposit = await _db.Payments.FirstOrDefaultAsync(p =>
                p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Paid, ct);
            if (deposit is null)
                return null;

            // The deposit comes back minus the cancellation charge, even when food was paid from it: that food is cancelled too.

            var cancellationCharge = await _db.Reservations.AsNoTracking()
                .Where(r => r.Id == reservationId)
                .Select(r => r.CancellationCharge)
                .FirstAsync(ct);
            var refundable = Math.Max(0m, deposit.Amount.Amount - deposit.RefundedAmount - cancellationCharge);
            if (refundable <= 0m)
                return null;

            if (deposit.RefundId is null)
            {
                deposit.RecordRefundRequest($"rfnd_{Guid.NewGuid():N}");
                await _db.SaveChangesAsync(ct);
            }

            return new DepositRefundRequest(deposit, deposit.RefundId, refundable);
        }

        public async Task<ReservationBill> GetReservationBillAsync(long reservationId, CancellationToken ct = default)
        {
            var bills = await GetReservationBillsAsync(new List<long> { reservationId }, ct);
            return bills[reservationId];
        }

        // Bills for several reservations in a fixed number of queries (orders, then deposits), so a list of bookings
        // does not cost several queries per booking. Every bill uses the same AllocateAdvance rule.
        public async Task<IReadOnlyDictionary<long, ReservationBill>> GetReservationBillsAsync(IReadOnlyCollection<long> reservationIds, CancellationToken ct = default)
        {
            var ids = reservationIds.Distinct().ToList();
            var bills = new Dictionary<long, ReservationBill>(ids.Count);
            if (ids.Count == 0)
                return bills;

            var orders = await LoadBillableOrdersAsync(ids, ct);
            var ordersByReservation = orders.ToLookup(o => o.ReservationId);

            // One query for all reservations: the deposit held (paid, not refunded), and the part food may still use
            // (no refund requested). Same filters as DepositHeldAsync and AdvanceAvailableAsync.
            var deposits = await _db.Payments.AsNoTracking()
                .Where(p => p.OrderId == null && p.Status == PaymentStatus.Paid && ids.Contains(p.ReservationId))
                .GroupBy(p => p.ReservationId)
                .Select(g => new
                {
                    ReservationId = g.Key,
                    Held = g.Sum(p => p.Amount.Amount - p.RefundedAmount),
                    Available = g.Sum(p => p.RefundId == null ? p.Amount.Amount - p.RefundedAmount : 0m)
                })
                .ToListAsync(ct);
            var depositByReservation = deposits
                .ToDictionary(d => d.ReservationId);

            // Deposits that were refunded, and the latest failed deposit attempt and its reason (for the customer label)
            var refundedIds = (await _db.Payments.AsNoTracking()
                .Where(p => p.OrderId == null && p.Status == PaymentStatus.Refunded && ids.Contains(p.ReservationId))
                .Select(p => p.ReservationId)
                .ToListAsync(ct)).ToHashSet();
            var failedDeposits = await _db.Payments.AsNoTracking()
                .Where(p => p.OrderId == null && p.Status == PaymentStatus.Failed && ids.Contains(p.ReservationId))
                .OrderBy(p => p.FailedDateTime)
                .Select(p => new { p.ReservationId, p.FailureReason })
                .ToListAsync(ct);
            var failureByReservation = failedDeposits
                .GroupBy(f => f.ReservationId)
                .ToDictionary(g => g.Key, g => g.Last().FailureReason);
            var failedCountByReservation = failedDeposits
                .GroupBy(f => f.ReservationId)
                .ToDictionary(g => g.Key, g => g.Count());

            var now = DateTimeOffset.UtcNow;
            foreach (var reservationId in ids)
            {
                depositByReservation.TryGetValue(reservationId, out var deposit);
                failureByReservation.TryGetValue(reservationId, out var failure);
                failedCountByReservation.TryGetValue(reservationId, out var failedCount);
                bills[reservationId] = BuildBill(
                    ordersByReservation[reservationId].ToList(),
                    deposit?.Held ?? 0m,
                    deposit?.Available ?? 0m,
                    now,
                    refundedIds.Contains(reservationId),
                    failure,
                    failedCount);
            }

            return bills;
        }

        // One reservation's bill. depositHeld is shown as the advance paid; available is what food may use (same as checkout).
        private ReservationBill BuildBill(IReadOnlyList<Orders> orders, decimal depositHeld, decimal available, DateTimeOffset now,
            bool depositRefunded, PaymentFailureReason? depositFailure, int failedDepositAttempts)
        {
            var allocation = AllocateAdvance(orders, available, now);

            var lines = new List<ReservationOrderBill>();
            foreach (var order in orders)
            {
                var bill = order.CalculateBill();
                var total = bill.Total.Amount;
                var credit = allocation.TryGetValue(order.Id, out var c) ? c : 0m;
                var paidOnline = order.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount.Amount);
                var due = order.IsPaid ? 0m : Math.Max(0m, total - credit);

                lines.Add(new ReservationOrderBill(
                    order.PublicId, order.Id, bill.subtotal.Amount, bill.tax.Amount, bill.accessFee.Amount,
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
                depositHeld,
                advanceApplied,
                Math.Max(0m, available - advanceApplied),
                previous,
                Math.Max(0m, grandTotal - advanceApplied - previous),
                lines,
                depositRefunded,
                depositFailure,
                failedDepositAttempts);
        }

        // Marks an order paid from the advance alone, when the advance covers all of it. No Cashfree payment is created.
        public async Task SettleFromAdvanceAsync(Guid orderPublicId, long customerId, CancellationToken ct = default)
        {
            var reservationId = await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.PublicId == orderPublicId && o.Reservation.ApplicationUserId == customerId)
                .Select(o => (long?)o.ReservationId)
                .FirstOrDefaultAsync(ct)
                ?? throw new DomainException("We couldn't find that order on your account.");

            await RunUnderReservationLockAsync(reservationId, async () =>
            {
                await SettleUnderLockAsync(orderPublicId, customerId, ct);
                return true;
            }, ct);
        }

        private async Task SettleUnderLockAsync(Guid orderPublicId, long customerId, CancellationToken ct)
        {
            var order = await _db.Orders.IgnoreQueryFilters()
                .Include(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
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

            if (order.Reservation.Status == ReservationStatus.Cancelled || order.Reservation.Status == ReservationStatus.NoShow)
                throw new DomainException("This booking was cancelled, so its food cannot be paid.");

            var now = DateTimeOffset.UtcNow;
            if (order.Payments.Any(p => p.Status == PaymentStatus.Pending && now - p.CreatedDateTime < _orderSessionLifetime))
                throw new DomainException("A payment for this order is already in progress.");

            var orders = await LoadBillableOrdersAsync(new List<long> { order.ReservationId }, ct);
            var deposit = await AdvanceAvailableAsync(order.ReservationId, ct);
            var allocation = AllocateAdvance(orders, deposit, now);

            var total = order.CalculateBill().Total.Amount;
            var credit = allocation.TryGetValue(order.Id, out var c) ? c : 0m;
            if (credit <= 0m || credit < total)
                throw new DomainException("The booking advance doesn't cover this whole order. Please pay the remaining amount.");

            var key = Guid.NewGuid().ToString("N");
            var payment = new Payment(PaymentPurpose.FoodOrderPayment, $"adv_{key}", "booking-advance", $"idem_{key}", credit);
            payment.UpdateAmount(new Money(0m, Money.DefaultCurrency));

            order.AddPayment(payment);
            payment.RecordGatewayEnvironment(_activeEnvironment);
            _db.Payments.Add(payment);
            payment.MarkAsPaid();
            payment.RecordGatewayDetails(null, "Booking advance");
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

        // Runs work in a transaction that holds the booking's row lock (see LockReservationAsync), inside the
        // execution strategy as the database requires. Deposit creation, checkout, settlement and deposit refunds
        // all go through here, so payment decisions for one booking happen one at a time.
        private async Task<T> RunUnderReservationLockAsync<T>(long reservationId, Func<Task<T>> work, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                await LockReservationAsync(reservationId, ct);
                var result = await work();

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                return result;
            });
        }

        // Deposit decisions for one restaurant run one at a time. The restaurant row lock makes the second decision wait for the
        // first to commit, so it sees the first booking as confirmed and cannot confirm the same table. The booking lock is kept too.
        private async Task<T> RunUnderRestaurantLockAsync<T>(long restaurantId, long reservationId, Func<Task<T>> work, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = _db.Database.IsRelational()
                    ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
                    : null;

                if (_db.Database.IsRelational())
                {
                    await _db.Restaurants.Where(r => r.Id == restaurantId)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.UpdatedBy, r => r.UpdatedBy), ct);
                }

                await LockReservationAsync(reservationId, ct);
                var result = await work();

                if (transaction is not null)
                    await transaction.CommitAsync(ct);

                return result;
            });
        }

        // Fills in the transaction id and method once the gateway confirms the payment. A failure here never undoes the payment.
        private async Task EnrichWithGatewayDetailsAsync(Payment payment, CancellationToken ct)
        {
            try
            {
                var details = await _gateway.GetPaidPaymentAsync(await CredentialsForGatewayOrderAsync(payment.GatewayOrderId, ct), payment.GatewayOrderId, ct);
                if (details is not null)
                {
                    payment.RecordGatewayDetails(details.TransactionId, details.PaymentMethod);
                    payment.RecordGatewayPayment(details.RawJson);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Transaction details for payment {GatewayOrderId} are not available yet", payment.GatewayOrderId);
            }
        }

        // The transaction id of THIS payment. The webhook's own payment id is used when Cashfree sent one, so each
        // payment keeps its own id. The order lookup is the fallback (see EnrichWithGatewayDetailsAsync).
        private async Task ApplyGatewayDetailsAsync(Payment payment, PaidPaymentDetails paid, CancellationToken ct)
        {
            if (paid is not null && !string.IsNullOrWhiteSpace(paid.TransactionId))
            {
                payment.RecordGatewayDetails(paid.TransactionId, paid.PaymentMethod);
                payment.RecordGatewayPayment(paid.RawJson);
                return;
            }

            await EnrichWithGatewayDetailsAsync(payment, ct);
        }

        // Keeps the webhook as Cashfree sent it, with the order and payment objects it carries
        private async Task RecordWebhookAsync(string gatewayOrderId, string rawBody, JsonElement root, CancellationToken ct)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null)
                return;

            string orderJson = null;
            string paymentJson = null;
            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            {
                if (data.TryGetProperty("order", out var order) && order.ValueKind == JsonValueKind.Object)
                    orderJson = order.GetRawText();
                if (data.TryGetProperty("payment", out var attempt) && attempt.ValueKind == JsonValueKind.Object)
                    paymentJson = attempt.GetRawText();
            }

            payment.RecordGatewayWebhook(rawBody, orderJson, paymentJson);
            await _db.SaveChangesAsync(ct);
        }

        // Reads the payment that the success webhook reports: its own cf_payment_id and payment_group
        private static PaidPaymentDetails ReadWebhookPayment(JsonElement data)
        {
            if (!data.TryGetProperty("payment", out var payment) || payment.ValueKind != JsonValueKind.Object)
                return null;

            string id = null;
            if (payment.TryGetProperty("cf_payment_id", out var idEl)
                && (idEl.ValueKind == JsonValueKind.Number || idEl.ValueKind == JsonValueKind.String))
                id = idEl.ToString();

            var group = payment.TryGetProperty("payment_group", out var g) && g.ValueKind == JsonValueKind.String
                ? g.GetString()
                : null;

            return string.IsNullOrWhiteSpace(id) ? null : new PaidPaymentDetails(id, group, payment.GetRawText());
        }

        // Fills in the transaction id of paid food payments that still have none (paid before it was stored, or the
        // lookup failed then). The bill calls this, so it shows the id Cashfree issued.
        public async Task RefreshGatewayDetailsAsync(long reservationId, CancellationToken ct = default)
        {
            var missing = await _db.Payments
                .Where(p => p.ReservationId == reservationId && p.OrderId != null
                    && p.Status == PaymentStatus.Paid && p.TransactionId == null)
                .ToListAsync(ct);

            if (missing.Count == 0)
                return;

            foreach (var payment in missing)
                await EnrichWithGatewayDetailsAsync(payment, ct);

            await _db.SaveChangesAsync(ct);
        }

        public async Task<PaymentBookingLinks> GetPaymentLinksAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.AsNoTracking()
                .Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId))
                .FirstOrDefaultAsync(ct);

            if (payment is null)
                return null;

            var reservationId = payment.ReservationId;

            var reservation = await _db.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Include(r => r.Table).ThenInclude(t => t.Location)
                .Include(r => r.Restaurant)
                .FirstOrDefaultAsync(r => r.Id == reservationId, ct);

            return reservation is null
                ? null
                : new PaymentBookingLinks(reservation.Code, reservation.Restaurant?.Slug ?? string.Empty,
                    reservation.Table?.Location?.Slug ?? string.Empty, reservation.ApplicationUserId);
        }

        public async Task<Orders> GetOrderForCustomerAsync(Guid orderPublicId, string restaurantSlug, long customerId, CancellationToken ct = default)
        {
            var order = await _db.Orders
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Include(o => o.Items)
                .ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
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
                .Include(o => o.Reservation).ThenInclude(x => x.Table).ThenInclude(t => t.Location)
                .Include(o => o.Restaurant)
                .AsSplitQuery()
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order is null)
                return null;

            return new PaymentBookingLinks(order.Reservation?.Code ?? string.Empty, order.Restaurant?.Slug ?? string.Empty,
                order.Reservation?.Table?.Location?.Slug ?? string.Empty);
        }

        public async Task<IReadOnlyList<Orders>> GetPayableOrdersAsync(long customerId, string reservationCode, CancellationToken ct = default)
        {
            var code = (reservationCode ?? string.Empty).Trim().ToUpperInvariant();

            // Only the account that owns the booking can see or pay its bill
            var reservation = string.IsNullOrEmpty(code) || customerId <= 0
                ? null
                : await _db.Reservations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Code == code && r.ApplicationUserId == customerId, ct);

            if (reservation is null)
                throw new DomainException("We couldn't find that booking on your account.");

            var orders = await _db.Orders.AsNoTracking()
                .Where(o => o.ReservationId == reservation.Id && o.Status != OrderStatus.Cancelled)
                .Include(o => o.Items)
                .ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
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
            return await RunUnderReservationLockAsync(reservationId.Value,
                () => CreateOrderUnderLockAsync(orderId, customerEmail, customerPhone, returnUrl, key, ct), ct);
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

            var order = await _db.Orders
                .Include(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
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

            var normalizedEmail = EmailText.Normalize(customerEmail);
            var normalizedPhone = ApplicationUser.NormalizePhone(customerPhone);
            if (normalizedEmail != customer.Email || normalizedPhone != customer.Phone)
                throw new DomainException("Customer details do not match this booking.");

            if (order.Status == OrderStatus.Cancelled)
                throw new DomainException("This order was cancelled and cannot be paid.");

            if (order.IsPaid)
                throw new DomainException("This order has already been paid.");

            if (order.Reservation.Status == ReservationStatus.Cancelled || order.Reservation.Status == ReservationStatus.NoShow)
                throw new DomainException("This booking was cancelled, so its food cannot be paid.");

            var now = DateTimeOffset.UtcNow;
            var pending = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Pending && now - p.CreatedDateTime < _orderSessionLifetime);
            if (pending is not null)
                return ToResult(pending);

            // Attempts that outlived their session are ended and closed now, so none of them can still be paid later
            var stale = await _db.Payments
                .Where(p => p.OrderId == order.Id && p.Status == PaymentStatus.Pending)
                .ToListAsync(ct);
            foreach (var attempt in stale)
            {
                await TerminateQuietlyAsync(attempt.GatewayOrderId, ct);
                await MarkCancelledAsync(attempt, PaymentFailureReason.Abandoned, ct);
            }

            // The amount is the bill less the advance this order uses (the same allocation the bill shows).
            // The food must reach the booking's minimum, checked here before any gateway call.
            var bill = order.CalculateBill().Total;
            var remaining = order.Reservation.RemainingFoodAmount(order.Total().Amount);
            if (remaining > 0m)
                throw new DomainException($"Food orders at this table must total at least ₹{order.Reservation.FoodOrderMinimum:0.##}. Add ₹{remaining:0.##} more.");

            var credit = await AdvanceCreditAsync(order, ct);
            var due = new Money(bill.Amount - credit, bill.Currency);

            if (due.Amount > 0m)
            {
                // The row is saved BEFORE Cashfree hears about the order (see AttachGatewaySessionAsync)
                var cashfreeOrderId = $"cust_{Guid.NewGuid():N}";
                var duePayment = new Payment(PaymentPurpose.FoodOrderPayment, cashfreeOrderId, string.Empty, key, credit);
                duePayment.UpdateAmount(due);
                order.AddPayment(duePayment);
                duePayment.RecordGatewayEnvironment(_activeEnvironment);
                _db.Payments.Add(duePayment);
                await _db.SaveChangesAsync(ct);

                await AttachGatewaySessionAsync(duePayment, due.Amount, $"ord_{order.Id}",
                    customerEmail, customerPhone, returnUrl, ct);

                _logger.LogInformation(
                    "Payment {GatewayOrderId} created for order {OrderId} (amount {Amount}, advance {Advance})",
                    duePayment.GatewayOrderId, orderId, duePayment.Amount.Amount, credit);
                return ToResult(duePayment);
            }

            // The booking advance covers the whole order: nothing is sent to the gateway
            var advancePayment = new Payment(PaymentPurpose.FoodOrderPayment, $"adv_{Guid.NewGuid():N}", "booking-advance", key, credit);
            advancePayment.UpdateAmount(due);
            order.AddPayment(advancePayment);
            advancePayment.RecordGatewayEnvironment(_activeEnvironment);
            _db.Payments.Add(advancePayment);
            await _db.SaveChangesAsync(ct);

            advancePayment.MarkAsPaid();
            advancePayment.RecordGatewayDetails(null, "Booking advance");
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Payment {GatewayOrderId} created for order {OrderId} (amount {Amount}, advance {Advance})",
                advancePayment.GatewayOrderId, orderId, advancePayment.Amount.Amount, credit);
            return ToResult(advancePayment);
        }

        public async Task<Payment> GetOrderStatusAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null)
                return null;

            // Already confirmed: no need to call Cashfree for the status again
            if (payment.Status == PaymentStatus.Paid && payment.TransactionId is null && payment.OrderId is not null
                && payment.PaymentSessionId != "booking-advance") // paid from the deposit: no gateway transaction exists
            {
                await EnrichWithGatewayDetailsAsync(payment, ct);
                await _db.SaveChangesAsync(ct);
            }

            if (payment.Status == PaymentStatus.Paid)
            {
                // A paid deposit whose booking is still pending (an earlier request stopped midway) is confirmed now. Idempotent.
                await ConfirmPaidDepositAsync(payment, justPaid: false, ct);
                return payment;
            }

            if (payment.Status == PaymentStatus.Refunded)
                return payment;

            try
            {
                var remote = await _gateway.GetOrderStatusAsync(await CredentialsForGatewayOrderAsync(gatewayOrderId, ct), gatewayOrderId, ct);
                payment.RecordGatewayOrder(remote.RawJson);
                await _db.SaveChangesAsync(ct);

                // Only the signed success webhook marks a payment paid and confirms a booking. A paid status seen here
                // is recorded above but not acted on, so the customer never sees success or gets a table without the webhook.
                if (remote.IsCancelled)
                    await MarkCancelledAsync(payment, PaymentFailureReason.Cancelled, ct);
                else if (remote.Status == CashfreeOrderStatus.Active)
                    await TerminateIfAbandonedAsync(payment, gatewayOrderId, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
            {
                // Cashfree is unreachable or returned an error. Show the stored status;
                // the webhook or the reaper will still update it later.
                _logger.LogWarning(ex, "Status check failed for payment {GatewayOrderId}", gatewayOrderId);
            }

            return payment;
        }

        // The customer left the payment page. Cashfree keeps the order ACTIVE and marks the attempt USER_DROPPED.
        // When no attempt is in progress or succeeded, the order is terminated so it cannot be paid later.
        private async Task TerminateIfAbandonedAsync(Payment payment, string gatewayOrderId, CancellationToken ct)
        {
            var attempts = await _gateway.GetPaymentAttemptStatusesAsync(await CredentialsForGatewayOrderAsync(gatewayOrderId, ct), gatewayOrderId, ct);
            var inProgress = attempts.Any(s => s is CashfreeAttemptStatus.Success or CashfreeAttemptStatus.Pending
                or CashfreeAttemptStatus.NotAttempted or CashfreeAttemptStatus.Flagged);
            if (inProgress)
                return;

            // The customer dropped the page, or every attempt was declined (failed or void)
            var dropped = attempts.Contains(CashfreeAttemptStatus.UserDropped);
            var declined = attempts.Any(s => s is CashfreeAttemptStatus.Failed or CashfreeAttemptStatus.Void);
            if (!dropped && !declined)
                return;

            var reason = dropped ? PaymentFailureReason.Abandoned : PaymentFailureReason.Declined;
            var terminated = await _gateway.TerminateOrderAsync(await CredentialsForGatewayOrderAsync(gatewayOrderId, ct), gatewayOrderId, ct);
            _logger.LogInformation("Payment {GatewayOrderId} ended ({Reason}); Cashfree reports {Status}", gatewayOrderId, reason, terminated.Status);

            // TERMINATION_REQUESTED: the next status check sees TERMINATED and releases the booking
            if (terminated.Status == CashfreeOrderStatus.Terminated)
                await MarkCancelledAsync(payment, reason, ct);
        }

        // Cashfree cancelled or expired the payment before it was paid. The payment is failed. An unpaid deposit
        // releases its booking at once, so the customer books again instead of retrying the same booking.
        public async Task ReleaseIfNotPaidAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null || payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.Refunded)
                return;

            // Only a payment that Cashfree confirms as ended is marked failed. If the gateway refuses or cannot be reached,
            // the payment may still succeed, so it stays pending: the webhook or the status check decides its outcome.
            try
            {
                var terminated = await _gateway.TerminateOrderAsync(await CredentialsForGatewayOrderAsync(gatewayOrderId, ct), gatewayOrderId, ct);

                // TERMINATION_REQUESTED: Cashfree may still take a payment, so the row stays pending
                if (terminated.Status != CashfreeOrderStatus.Terminated)
                {
                    _logger.LogInformation("Order {GatewayOrderId} is {Status} at the gateway; not released", gatewayOrderId, terminated.Status);
                    return;
                }
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Payment {GatewayOrderId} is still in progress at the gateway; not released", gatewayOrderId);
                return;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Gateway unreachable while closing order {GatewayOrderId}; not released", gatewayOrderId);
                return;
            }

            await MarkCancelledAsync(payment, PaymentFailureReason.Cancelled, ct);
        }

        private async Task MarkCancelledAsync(Payment payment, PaymentFailureReason reason, CancellationToken ct)
        {
            var failedAt = DateTimeOffset.UtcNow;
            await _db.Payments
                .Where(p => p.Id == payment.Id && p.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Status, PaymentStatus.Failed)
                    .SetProperty(p => p.FailureReason, reason)
                    .SetProperty(p => p.FailedDateTime, failedAt), ct);
            await _db.Entry(payment).ReloadAsync(ct); // show the stored status, not the stale Pending one

            if (payment.Status != PaymentStatus.Failed || payment.OrderId is not null)
                return;

            var reservationId = payment.ReservationId;

            var booking = await _db.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId, ct);
            if (booking?.Status == ReservationStatus.PendingPayment)
            {
                booking.ReleaseUnpaid();
                await _db.SaveChangesAsync(ct);
            }
        }

        // My dining asks Cashfree about this customer's pending deposits. A paid deposit is then recorded at once,
        // even when the return page or the webhook never reached the server. Each check is a status read only.
        public async Task<int> RefreshPendingDepositsAsync(long customerId, CancellationToken ct = default)
        {
            var ownReservationIds = _db.Reservations.AsNoTracking()
                .Where(r => r.ApplicationUserId == customerId)
                .Select(r => r.Id);

            var gatewayOrderIds = await _db.Payments.AsNoTracking()
                .Where(p => p.OrderId == null && p.Status == PaymentStatus.Pending
                    && ownReservationIds.Contains(p.ReservationId))
                .OrderBy(p => p.Id)
                .Select(p => p.GatewayOrderId)
                .Take(10)
                .ToListAsync(ct);

            foreach (var gatewayOrderId in gatewayOrderIds)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    await GetOrderStatusAsync(gatewayOrderId, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Could not refresh deposit {GatewayOrderId} on My dining", gatewayOrderId);
                }
            }

            return gatewayOrderIds.Count;
        }

        // Checks payments still pending after three minutes with Cashfree. A row with no session means the app stopped
        // before Cashfree answered: the customer cannot pay that order, so it is ended and marked failed.
        public async Task<int> ReconcileStalePendingAsync(CancellationToken ct = default)
        {
            var cutoff = DateTimeOffset.UtcNow - TimeSpan.FromMinutes(3);
            var stale = await _db.Payments.AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Pending && p.CreatedDateTime < cutoff)
                .OrderBy(p => p.Id)
                .Select(p => new { p.GatewayOrderId, p.PaymentSessionId })
                .Take(50)
                .ToListAsync(ct);

            foreach (var row in stale)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    if (string.IsNullOrEmpty(row.PaymentSessionId))
                    {
                        var orphan = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(row.GatewayOrderId))
                            .FirstOrDefaultAsync(ct);
                        if (orphan is null)
                            continue;

                        await TerminateQuietlyAsync(row.GatewayOrderId, ct);
                        await MarkCancelledAsync(orphan, PaymentFailureReason.GatewayError, ct);
                        continue;
                    }

                    await GetOrderStatusAsync(row.GatewayOrderId, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Reconciliation failed for {GatewayOrderId}", row.GatewayOrderId);
                }
            }

            return stale.Count;
        }

        public async Task<bool> HandleWebhookAsync(string rawBody, string timestamp, string signature, CancellationToken ct = default)
        {
            // The order id tells us which restaurant's Cashfree account must have signed this. Nothing is acted on before the signature matches.
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(rawBody);
            }
            catch (JsonException)
            {
                return false;
            }

            using (doc)
            {
                var root = doc.RootElement;
                var webhookOrderId = WebhookOrderId(root);
                if (string.IsNullOrWhiteSpace(webhookOrderId))
                    return false;

                var cashfree = await FindCredentialsForGatewayOrderAsync(webhookOrderId, ct);
                if (cashfree is null)
                {
                    _logger.LogError("Webhook for unknown payment {GatewayOrderId}: the payment row was never saved", webhookOrderId);
                    return false;
                }

                if (!_gateway.VerifyWebhookSignature(cashfree, rawBody, timestamp, signature))
                    return false;

                // A failed attempt does not end the order (the customer may try again). The status check decides what it means.
                if (root.TryGetProperty("type", out var eventType) && eventType.GetString() == "PAYMENT_FAILED_WEBHOOK")
                {
                    await RecordWebhookAsync(webhookOrderId, rawBody, root, ct);
                    await GetOrderStatusAsync(webhookOrderId, ct);
                    return true;
                }

                if (!root.TryGetProperty("type", out var type) || type.GetString() != "PAYMENT_SUCCESS_WEBHOOK")
                    return true; // valid, but an event we do not act on

                var paidAmount = root.GetProperty("data").GetProperty("order").GetProperty("order_amount").GetDecimal();
                var paid = ReadWebhookPayment(root.GetProperty("data"));

                await RecordWebhookAsync(webhookOrderId, rawBody, root, ct);

                var payment = await _db.Payments.AsNoTracking().Matching(new PaymentByGatewayOrderIdSpecification(webhookOrderId)).FirstOrDefaultAsync(ct);
                if (payment is null)
                    return true;

                // The signature proves Cashfree sent it, not that the customer paid the right amount and currency
                var orderCurrency = root.GetProperty("data").GetProperty("order").TryGetProperty("order_currency", out var currencyEl)
                    ? currencyEl.GetString()
                    : null;
                if (!IsExpectedAmount(payment, paidAmount, orderCurrency, "webhook"))
                    return true; // signed, but never mark paid

                try
                {
                    await MarkPaidAsync(webhookOrderId, paid, ct);
                }
                catch (DomainException ex)
                {
                    // Not recorded: the error makes Cashfree send the webhook again
                    _logger.LogError(ex, "Webhook could not change payment {GatewayOrderId}; Cashfree will retry", webhookOrderId);
                    throw;
                }

                return true;
            }
        }

        // The order id of a Cashfree webhook (data.order.order_id), or null when it has none
        private static string WebhookOrderId(JsonElement root)
        {
            if (root.TryGetProperty("data", out var data)
                && data.TryGetProperty("order", out var order)
                && order.TryGetProperty("order_id", out var id)
                && id.ValueKind == JsonValueKind.String)
            {
                return id.GetString();
            }

            return null;
        }

        // One query on the payment row. No keys are read or decrypted: the mode is already stored on the row.
        public async Task<string> EnvironmentForGatewayOrderAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var fallback = _activeEnvironment;
            var environment = await _db.Payments.AsNoTracking()
                .Where(p => p.GatewayOrderId == gatewayOrderId)
                .Select(p => p.GatewayEnvironment ?? fallback)
                .FirstOrDefaultAsync(ct);
            return environment ?? throw new InvalidOperationException($"No payment row has gateway order {gatewayOrderId}.");
        }

        public Task<bool> MarkPaidAsync(string gatewayOrderId, CancellationToken ct = default) =>
            MarkPaidAsync(gatewayOrderId, null, ct);

        public async Task<bool> MarkPaidAsync(string gatewayOrderId, PaidPaymentDetails paid, CancellationToken ct = default)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null || payment.Status == PaymentStatus.Refunded)
                return false;

            // Already paid: an earlier request may have stopped before the booking was confirmed, so confirm again (idempotent)
            if (payment.Status == PaymentStatus.Paid)
            {
                await ConfirmPaidDepositAsync(payment, justPaid: false, ct);
                return false;
            }

            if (payment.OrderId is long paidOrderId)
                return await MarkOrderPaymentPaidAsync(payment, paidOrderId, paid, ct);

            // The Result page and the webhook can arrive together. Only the request whose conditional update
            // changes the row goes on; the other stops here, so the receipt email is sent once.
            if (!await TryClaimPaidAsync(payment, ct))
            {
                await _db.Entry(payment).ReloadAsync(ct); // show the stored (paid) status, not the stale one
                _logger.LogInformation("Payment {GatewayOrderId} was already marked paid by another request", gatewayOrderId);
                await ConfirmPaidDepositAsync(payment, justPaid: false, ct);
                return false;
            }

            // The claim changed the row with a bulk update, so the tracked entity still has the old status and row version.
            // Reload it (now Paid, with the new row version), then raise the event. Saving the old entity would match no row
            // and throw DbUpdateConcurrencyException.
            await _db.Entry(payment).ReloadAsync(ct);
            // A repeated webhook finds the payment already paid: nothing is sent twice
            var justPaid = payment.MarkAsPaid();
            await ApplyGatewayDetailsAsync(payment, paid, ct);
            await _db.SaveChangesAsync(ct);
            if (justPaid)
            {
                await SendEmailAsync(new PaymentReceivedEmailModel((await CustomerEmailAsync(payment, ct)), payment.GatewayOrderId, payment.Amount.Amount), ct);
                _logger.LogInformation("Payment {GatewayOrderId} marked paid", gatewayOrderId);
            }

            await ConfirmPaidDepositAsync(payment, justPaid: justPaid, ct);
            return true;
        }

        // A food payment is kept only while its order is still open and no other payment for it was kept. Otherwise the money
        // is refunded. The decision runs under the booking lock, so two payments for one order cannot both be kept.
        private async Task<bool> MarkOrderPaymentPaidAsync(Payment payment, long orderId, PaidPaymentDetails paid, CancellationToken ct)
        {
            var reservationId = await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.Id == orderId)
                .Select(o => o.ReservationId)
                .FirstAsync(ct);

            var kept = await RunUnderReservationLockAsync(reservationId, async () =>
            {
                if (!await TryClaimPaidAsync(payment, ct))
                    return false; // another request already decided this payment

                var takesNoMore = await OrderTakesNoMorePaymentAsync(orderId, payment.Id, ct);
                // The claim changed the row with a bulk update, so reload the entity (now Paid, with the new row version)
                // before changing it again. Saving the stale entity matches no row and throws DbUpdateConcurrencyException.
                await _db.Entry(payment).ReloadAsync(ct);
                payment.MarkAsPaid();
                if (takesNoMore)
                {
                    payment.MarkRefundPending(); // the money goes back, see below
                }

                await _db.SaveChangesAsync(ct);
                return !takesNoMore;
            }, ct);

            if (!kept)
            {
                var owed = await _db.Payments.AsNoTracking()
                    .AnyAsync(p => p.Id == payment.Id && p.Status == PaymentStatus.RefundPending, ct);
                if (owed)
                {
                    _logger.LogWarning("Payment {GatewayOrderId} arrived after its order was settled or cancelled; refunding it", payment.GatewayOrderId);
                    try
                    {
                        await RefundAsync(payment.GatewayOrderId, ct);
                    }
                    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
                    {
                        _logger.LogWarning(ex, "Refund of {GatewayOrderId} is retried later", payment.GatewayOrderId);
                    }
                }

                return false;
            }

            await ApplyGatewayDetailsAsync(payment, paid, ct);
            await _db.SaveChangesAsync(ct);
            await SendEmailAsync(new PaymentReceivedEmailModel((await CustomerEmailAsync(payment, ct)), payment.GatewayOrderId, payment.Amount.Amount), ct);
            _logger.LogInformation("Payment {GatewayOrderId} marked paid", payment.GatewayOrderId);
            return true;
        }

        // True when the order is cancelled, or another payment for it was already kept
        private async Task<bool> OrderTakesNoMorePaymentAsync(long orderId, long paymentId, CancellationToken ct) =>
            await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.Id == orderId)
                .AnyAsync(o => o.Status == OrderStatus.Cancelled
                    || o.Payments.Any(p => p.Id != paymentId && p.Status == PaymentStatus.Paid), ct);

        private enum DepositOutcome
        {
            None,
            Confirmed,
            RefundDue
        }

        private sealed record DepositDecision(DepositOutcome Outcome, Reservation Booking);

        // A paid deposit confirms its booking. Food payments do not touch bookings.
        // The booking was held as PendingPayment until now. Under the booking lock it is confirmed when its table is still free.
        // Otherwise it is released and the deposit is refunded in full. A booking the customer cancelled while paying gets
        // the same full refund, but only once, on the request that marked the payment paid, so a cancellation fee is never refunded here.
        private async Task ConfirmPaidDepositAsync(Payment payment, bool justPaid, CancellationToken ct)
        {
            if (payment.OrderId is not null)
                return;

            var reservationId = payment.ReservationId;

            var restaurantId = await _db.Reservations.AsNoTracking()
                .Where(r => r.Id == reservationId)
                .Select(r => r.RestaurantId)
                .FirstOrDefaultAsync(ct);

            var decision = await RunUnderRestaurantLockAsync(restaurantId, reservationId,
                () => DecideDepositAsync(reservationId, justPaid, ct), ct);

            switch (decision.Outcome)
            {
                case DepositOutcome.Confirmed:
                    // The confirmation email was written to the outbox with the booking; the outbox job sends it
                    _logger.LogInformation("Booking {Code} confirmed after its deposit was paid", decision.Booking.Code);
                    break;

                case DepositOutcome.RefundDue:
                    try
                    {
                        await RefundAsync(payment.GatewayOrderId, ct);
                    }
                    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
                    {
                        // The deposit stays RefundPending. RetryPendingRefundsAsync tries again later.
                        _logger.LogError(ex, "Deposit {GatewayOrderId} could not be refunded after its booking was not confirmed", payment.GatewayOrderId);
                    }
                    break;
            }
        }

        private async Task<DepositDecision> DecideDepositAsync(long reservationId, bool justPaid, CancellationToken ct)
        {
            var booking = await _db.Reservations
                .Include(r => r.Customer)
                .Include(r => r.HeldTables)
                .FirstOrDefaultAsync(r => r.Id == reservationId, ct)
                ?? throw new DomainException("Booking not found.");

            if (booking.Status == ReservationStatus.Confirmed || booking.Status == ReservationStatus.Seated)
            {
                // A deposit paid on top of the one that holds the booking goes back in full. Decisions run under the
                // restaurant lock, so two deposits paid together are decided one after the other.
                if (justPaid && await HeldDepositCountAsync(reservationId, ct) > 1)
                    return new DepositDecision(DepositOutcome.RefundDue, booking);

                return new DepositDecision(DepositOutcome.None, booking);
            }

            if (booking.Status == ReservationStatus.PendingPayment)
            {
                // Pending bookings hold no table, so the table may have been given to someone else meanwhile
                if (await TableTakenAsync(booking, ct))
                {
                    booking.ReleaseUnpaid();
                    await MarkDepositRefundPendingAsync(reservationId, ct);
                    await _db.SaveChangesAsync(ct);
                    return new DepositDecision(DepositOutcome.RefundDue, booking);
                }

                booking.ConfirmDeposit();
                await EnqueueBookingConfirmedAsync(booking, ct);
                await _db.SaveChangesAsync(ct);
                return new DepositDecision(DepositOutcome.Confirmed, booking);
            }

            // Cancelled while the payment was in progress: refund the deposit in full, once
            var refundDue = justPaid && booking.Status == ReservationStatus.Cancelled;
            if (refundDue)
            {
                await MarkDepositRefundPendingAsync(reservationId, ct);
                await _db.SaveChangesAsync(ct);
            }

            return new DepositDecision(refundDue ? DepositOutcome.RefundDue : DepositOutcome.None, booking);
        }

        private async Task<int> HeldDepositCountAsync(long reservationId, CancellationToken ct) =>
            await _db.Payments.AsNoTracking()
                .CountAsync(p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Paid, ct);

        // The deposit is owed back: its status shows that, so a failed gateway refund stays visible and is retried
        private async Task MarkDepositRefundPendingAsync(long reservationId, CancellationToken ct)
        {
            var deposit = await _db.Payments.FirstOrDefaultAsync(
                p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Paid, ct);

            deposit?.MarkRefundPending();
        }

        // The confirmation email is written in the same save as the confirmed booking, so it is never lost
        private async Task EnqueueBookingConfirmedAsync(Reservation booking, CancellationToken ct)
        {
            var restaurantName = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == booking.RestaurantId)
                .Select(r => r.Name)
                .FirstOrDefaultAsync(ct) ?? "your restaurant";

            await SendEmailAsync(
                new ReservationConfirmedEmailModel(booking.Customer.Email, $"{booking.Customer.FirstName} {booking.Customer.LastName}".Trim(), restaurantName,
                    booking.Code, booking.StartsAt, booking.Guests),
                ct);
        }

        // True when another confirmed or seated booking holds this table at an overlapping time
        private async Task<bool> TableTakenAsync(Reservation booking, CancellationToken ct)
        {
            var end = booking.StartsAt.AddMinutes(booking.DurationMinutes);
            var tableIds = booking.HeldTables.Select(h => h.TableId).ToList();
            var others = await _db.Reservations.AsNoTracking()
                .Where(r => r.RestaurantId == booking.RestaurantId && r.Id != booking.Id
                    && r.HeldTables.Any(h => tableIds.Contains(h.TableId))
                    && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Seated
                        || r.Status == ReservationStatus.AwaitingManagerConfirmation)
                    && r.StartsAt >= booking.StartsAt.AddDays(-1) && r.StartsAt < end)
                .Select(r => new { r.StartsAt, r.DurationMinutes })
                .ToListAsync(ct);

            return others.Any(o => ReservationRules.Overlaps(o.StartsAt, o.DurationMinutes, booking.StartsAt, booking.DurationMinutes));
        }

        // UPDATE ... SET Status = 'Paid' WHERE Id = @id AND Status NOT IN ('Paid', 'Refunded').
        // True when this request made the change. Providers without ExecuteUpdate (in-memory tests) always win.
        private async Task<bool> TryClaimPaidAsync(Payment payment, CancellationToken ct)
        {
            if (!_db.Database.IsRelational())
                return true;

            var now = DateTimeOffset.UtcNow;
            var rows = await _db.Payments
                .Where(p => p.Id == payment.Id && p.Status != PaymentStatus.Paid && p.Status != PaymentStatus.Refunded
                    && p.Status != PaymentStatus.RefundPending)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Status, PaymentStatus.Paid)
                    .SetProperty(p => p.PaidDateTime, (DateTimeOffset?)now)
                    .SetProperty(p => p.UpdatedDateTime, now), ct);

            return rows == 1;
        }

        // The amount (and currency, when the gateway reports one) must match what this payment asked for
        private bool IsExpectedAmount(Payment payment, decimal? amount, string currency, string source)
        {
            var amountMatches = amount.HasValue && amount.Value == payment.Amount.Amount;
            var currencyMatches = string.IsNullOrWhiteSpace(currency)
                || string.Equals(currency, payment.Amount.Currency, StringComparison.OrdinalIgnoreCase);

            if (amountMatches && currencyMatches)
                return true;

            _logger.LogError(
                "Amount mismatch for payment {GatewayOrderId} ({Source}): expected {Expected} {ExpectedCurrency}, gateway reported {Paid} {PaidCurrency}",
                payment.GatewayOrderId, source, payment.Amount.Amount, payment.Amount.Currency, amount, currency);
            return false;
        }

        public async Task<Payment> RefundAsync(string gatewayOrderId, CancellationToken ct = default)
        {
            var payment = await _db.Payments.Matching(new PaymentByGatewayOrderIdSpecification(gatewayOrderId)).FirstOrDefaultAsync(ct);
            if (payment is null)
                return null;

            if (payment.Status == PaymentStatus.Refunded)
                return payment;

            // Money already sent back in part is not refunded again in full: that would pay out the same money twice
            if (payment.RefundedAmount > 0m)
                throw new DomainException("This payment was already partly refunded. Refund the rest from the booking, not in full.");

            // The refund id is stored before calling Cashfree, so a retry reuses the same id.
            // Cashfree rejects a duplicate id, which means a refund can never be issued twice.
            // Two requests can reach this point together: only the first to store an id keeps it, and the other reloads it.
            if (payment.RefundId is null)
            {
                payment.RecordRefundRequest($"rfnd_{Guid.NewGuid():N}"); // throws unless the payment is paid
                var claimed = await _db.Payments
                    .Where(p => p.Id == payment.Id && p.RefundId == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.RefundId, payment.RefundId), ct);

                if (claimed == 0)
                    await _db.Entry(payment).ReloadAsync(ct); // another request stored its id first: use that one
                else
                    await _db.SaveChangesAsync(ct);
            }

            var refundId = payment.RefundId;

            var cashfree = await CredentialsForGatewayOrderAsync(payment.GatewayOrderId, ct);
            RefundResult result;
            try
            {
                result = await _gateway.CreateRefundAsync(
                    cashfree, payment.GatewayOrderId, refundId, payment.Amount.Amount, "Refund issued by merchant", ct);
            }
            catch (InvalidOperationException)
            {
                // Cashfree already has this refund id from an earlier attempt. Read its status instead.
                result = await _gateway.GetRefundStatusAsync(cashfree, payment.GatewayOrderId, refundId, ct);
            }

            payment.RecordGatewayRefund(result.RawJson);
            await _db.SaveChangesAsync(ct);

            if (result.IsSuccess)
            {
                if (payment.MarkAsRefunded())
                {
                    await SendEmailAsync(
                        new RefundIssuedEmailModel((await CustomerEmailAsync(payment, ct)), payment.GatewayOrderId, payment.Amount.Amount), ct);
                    await _db.SaveChangesAsync(ct);
                    _logger.LogInformation("Payment {GatewayOrderId} refunded (refund {RefundId})", gatewayOrderId, refundId);
                }

                return payment;
            }

            if (result.Status == CashfreeRefundStatus.Cancelled)
            {
                // Cashfree cancelled this attempt, so the next request may use a new refund id
                payment.ClearRefundRequest();
                await _db.SaveChangesAsync(ct);
            }

            // PENDING: the payment stays Paid with its refund id. Call RefundAsync again later to reconcile.
            _logger.LogInformation("Refund {RefundId} for payment {GatewayOrderId} is {Status}", refundId, gatewayOrderId, result.Status);
            return payment;
        }

        // Refunds every paid food payment of a cancelled booking, in full. A refund that fails stays owed and is retried
        // by the next cancel-refund request or the background job.
        private async Task RefundPaidFoodOfBookingAsync(long reservationId, CancellationToken ct)
        {
            var orderIds = await _db.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.ReservationId == reservationId)
                .Select(o => o.Id)
                .ToListAsync(ct);
            if (orderIds.Count == 0)
                return;

            var paidFood = await _db.Payments.AsNoTracking()
                .Where(p => p.OrderId != null && orderIds.Contains(p.OrderId.Value)
                    && p.Status == PaymentStatus.Paid && p.Amount.Amount > 0m)
                .Select(p => p.GatewayOrderId)
                .ToListAsync(ct);

            foreach (var gatewayOrderId in paidFood)
            {
                try
                {
                    await RefundAsync(gatewayOrderId, ct);
                }
                catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or DomainException)
                {
                    _logger.LogWarning(ex, "Food refund for {GatewayOrderId} on a cancelled booking is retried later", gatewayOrderId);
                }
            }
        }

        // Retries deposits that are owed back but not yet refunded. Called by the background job.
        public async Task<int> RetryPendingRefundsAsync(CancellationToken ct = default)
        {
            var gatewayOrderIds = await _db.Payments.AsNoTracking()
                .Where(p => p.Status == PaymentStatus.RefundPending)
                .OrderBy(p => p.UpdatedDateTime)
                .Select(p => p.GatewayOrderId)
                .Take(RefundRetryBatchSize)
                .ToListAsync(ct);

            var refunded = 0;
            foreach (var gatewayOrderId in gatewayOrderIds)
            {
                try
                {
                    var payment = await RefundAsync(gatewayOrderId, ct);
                    if (payment?.Status == PaymentStatus.Refunded)
                        refunded++;
                }
                catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
                {
                    // Still pending: the next run tries again
                    _logger.LogError(ex, "Refund retry failed for {GatewayOrderId}", gatewayOrderId);
                }
            }

            // Cancelled bookings whose deposit refund was sent but is still pending at Cashfree: ask again through the booking path
            var depositCodes = await _db.Reservations.AsNoTracking()
                .Where(r => r.Status == ReservationStatus.Cancelled
                    && _db.Payments.Any(p => p.ReservationId == r.Id && p.OrderId == null && p.Status == PaymentStatus.Paid
                        && p.RefundId != null && p.RefundedAmount < p.Amount.Amount))
                .OrderBy(r => r.Id)
                .Select(r => r.Code)
                .Take(RefundRetryBatchSize)
                .ToListAsync(ct);

            foreach (var code in depositCodes)
            {
                try
                {
                    if (await RefundCancelledBookingAsync(code, ct) > 0m)
                        refunded++;
                }
                catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
                {
                    _logger.LogError(ex, "Deposit refund retry failed for booking {Code}", code);
                }
            }

            return refunded;
        }


        // Calls Cashfree for a row that is already saved. On success the session is stored. On failure the row
        // ends as GatewayError and the order is ended at Cashfree, so nothing can be paid that we do not track.
        private async Task AttachGatewaySessionAsync(
            Payment payment, decimal amount, string customerId, string customerEmail, string customerPhone,
            string returnUrl, CancellationToken ct)
        {
            var cashfree = await CredentialsForGatewayOrderAsync(payment.GatewayOrderId, ct);
            try
            {
                var session = await _gateway.CreateOrderAsync(
                    cashfree, amount, customerId, customerEmail, customerPhone, returnUrl, payment.GatewayOrderId, ct);
                payment.AttachSession(session.PaymentSessionId);
                await _db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not DomainException && !ct.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "No payment session for {GatewayOrderId}", payment.GatewayOrderId);
                payment.MarkAsFailed(PaymentFailureReason.GatewayError);
                await _db.SaveChangesAsync(ct);

                await TerminateQuietlyAsync(payment.GatewayOrderId, ct);
                throw new DomainException("The payment provider did not respond. Please try again in a moment.");
            }
        }

        private async Task TerminateQuietlyAsync(string gatewayOrderId, CancellationToken ct)
        {
            try
            {
                await _gateway.TerminateOrderAsync(await CredentialsForGatewayOrderAsync(gatewayOrderId, ct), gatewayOrderId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Could not end order {GatewayOrderId}", gatewayOrderId);
            }
        }

        // The Cashfree account of the restaurant that owns a gateway order, or null when no payment row has that order id
        private async Task<CashfreeCredentials> FindCredentialsForGatewayOrderAsync(string gatewayOrderId, CancellationToken ct)
        {
            // One query: the payment row with its order's or booking's restaurant (a payment has one or the other)
            var owner = await _db.Payments.AsNoTracking()
                .Where(p => p.GatewayOrderId == gatewayOrderId)
                .Select(p => new
                {
                    p.GatewayEnvironment,
                    OrderRestaurantId = (long?)p.Order.RestaurantId,
                    ReservationRestaurantId = (long?)p.Reservation.RestaurantId
                })
                .FirstOrDefaultAsync(ct);
            if (owner is null)
                return null;

            var restaurantId = owner.OrderRestaurantId ?? owner.ReservationRestaurantId;
            if (restaurantId is null)
                return null;

            return await CredentialsForRestaurantAsync(restaurantId.Value, owner.GatewayEnvironment, ct);
        }

        private async Task<CashfreeCredentials> CredentialsForGatewayOrderAsync(string gatewayOrderId, CancellationToken ct) =>
            await FindCredentialsForGatewayOrderAsync(gatewayOrderId, ct)
            ?? throw new InvalidOperationException($"No payment row has gateway order {gatewayOrderId}.");

        // The secret is decrypted here, in memory, only for the call that needs it
        private async Task<CashfreeCredentials> CredentialsForRestaurantAsync(long restaurantId, string paymentEnvironment, CancellationToken ct)
        {
            // Only the four key columns are read
            var account = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == restaurantId)
                .Select(r => new
                {
                    r.SandboxAppId,
                    r.SandboxSecretKeyEncrypted,
                    r.ProductionAppId,
                    r.ProductionSecretKeyEncrypted
                })
                .FirstOrDefaultAsync(ct)
                ?? throw new DomainException("Restaurant not found.");

            // The environment the payment was made in. A booking-advance row has none and takes the active one.
            var environment = paymentEnvironment ?? _activeEnvironment;
            var production = environment == "production";
            var appId = production ? account.ProductionAppId : account.SandboxAppId;
            var protectedSecret = production ? account.ProductionSecretKeyEncrypted : account.SandboxSecretKeyEncrypted;

            if (appId is null || protectedSecret is null)
                throw new DomainException($"This restaurant has no {environment} Cashfree keys.");

            return new CashfreeCredentials(appId, _secrets.Unprotect(protectedSecret), environment);
        }

        // A row without a session cannot be paid by the customer, so it is never returned as a payment to make.
        private static PaymentOrderResult ToResult(Payment payment)
        {
            if (payment.Status == PaymentStatus.Pending && string.IsNullOrEmpty(payment.PaymentSessionId))
                throw new DomainException("Your payment is still being prepared. Please try again in a minute.");

            return new PaymentOrderResult(payment.GatewayOrderId, payment.PaymentSessionId, payment.Amount.Amount, payment.Amount.Currency);
        }
    }
}
