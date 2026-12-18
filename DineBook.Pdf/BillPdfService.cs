using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Pdf
{
    // Loads one booking for its owner and renders its bill. The figures come from the same bill calculation
    // the customer sees on My dining, so the PDF and the page always agree.
    public sealed class BillPdfService : IBillPdfService
    {
        private static readonly TimeZoneInfo IndiaZone = FindIndiaZone();

        private readonly ApplicationDbContext _db;
        private readonly IPaymentService _payments;
        private readonly IBillLogoProvider _logos;

        public BillPdfService(ApplicationDbContext db, IPaymentService payments, IBillLogoProvider logos)
        {
            _db = db;
            _payments = payments;
            _logos = logos;
        }

        public async Task<BillFile> GenerateReservationBillAsync(long customerId, string reservationCode, CancellationToken ct = default)
        {
            var code = (reservationCode ?? string.Empty).Trim().ToUpperInvariant();
            if (code.Length == 0 || customerId <= 0)
                return null;

            // Payments paid before their transaction id was stored get it now, from the gateway
            var reservationId = await _db.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Where(r => r.Code == code && r.ApplicationUserId == customerId)
                .Select(r => r.Id)
                .FirstOrDefaultAsync(ct);
            if (reservationId == 0)
                return null;

            await _payments.RefreshGatewayDetailsAsync(reservationId, ct);

            // Only the owner's booking is loaded. Soft-deleted tables are included, because a booking keeps its table.
            var reservation = await _db.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Include(r => r.Restaurant).ThenInclude(x => x.Locations)
                .Include(r => r.Table)
                .Include(r => r.Customer)
                .Include(r => r.FoodOrders).ThenInclude(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
                .Include(r => r.FoodOrders).ThenInclude(o => o.Payments)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Code == code && r.ApplicationUserId == customerId, ct);

            if (reservation is null)
                return null;

            var orders = reservation.FoodOrders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .OrderBy(o => o.CreatedDateTime)
                .ToList();
            if (orders.Count == 0)
                return null;

            var totals = await _payments.GetReservationBillAsync(reservation.Id, ct);
            var restaurant = reservation.Restaurant;
            var location = LocationOf(reservation);

            var orderModels = new List<BillOrderModel>();
            foreach (var order in orders)
            {
                var line = totals.Orders.FirstOrDefault(l => l.OrderPublicId == order.PublicId);
                if (line is null)
                    continue;

                var lines = order.Items
                    .OrderBy(i => i.MenuItem.MenuCategory?.Name ?? "Other")
                    .ThenBy(i => i.MenuItem.Name)
                    .Select(i => new BillLineModel(i.MenuItem.MenuCategory?.Name ?? "Other", i.MenuItem.Name, i.Quantity,
                        i.UnitPrice.Amount, i.LineTotal().Amount))
                    .ToList();

                orderModels.Add(new BillOrderModel(
                    order.OrderNo,
                    ToIndia(order.CreatedDateTime),
                    order.Status.ToString(),
                    PaymentLabelFor(line),
                    lines,
                    line));
            }

            // Booking deposit: a payment with no food order, taken when the booking was made. It is listed here,
            // otherwise the advance never appears under Payments received.
            var deposits = await _db.Payments.AsNoTracking().IgnoreQueryFilters()
                .Where(p => p.ReservationId == reservationId && p.OrderId == null && p.Status == PaymentStatus.Paid)
                .OrderBy(p => p.PaidDateTime)
                .ToListAsync(ct);

            var depositRows = deposits.Select(p => new BillPaymentModel(
                p.PaidDateTime.HasValue ? ToIndia(p.PaidDateTime.Value) : (DateTime?)null,
                "Booking deposit",
                PaymentMethodText(p.PaymentMethod, p.Amount.Amount),
                p.TransactionId ?? "Not yet received from the payment gateway",
                0m,
                p.Amount.Amount - p.RefundedAmount));

            // Food payments: the deposit used for an order is shown once, on the deposit row above
            var orderRows = orders.SelectMany(o => o.Payments
                .Where(p => p.Status == PaymentStatus.Paid)
                .Select(p => new BillPaymentModel(
                    p.PaidDateTime.HasValue ? ToIndia(p.PaidDateTime.Value) : (DateTime?)null,
                    o.OrderNo,
                    PaymentMethodText(p.PaymentMethod, p.Amount.Amount),
                    p.TransactionId ?? "Not yet received from the payment gateway",
                    p.Amount.Amount,
                    0m)));

            var payments = depositRows.Concat(orderRows)
                .OrderBy(p => p.PaidAt)
                .ToList();

            var model = new BillModel(
                InvoiceNo: "INV-" + reservation.Code,
                IssuedAt: ToIndia(DateTimeOffset.UtcNow),
                Logo: _logos.LogoFor(restaurant.Slug.ToString()),
                RestaurantName: restaurant.Name,
                RestaurantPhone: !string.IsNullOrWhiteSpace(location?.Phone) ? location.Phone : restaurant.Phone,
                RestaurantEmail: restaurant.Email ?? string.Empty,
                LocationName: location?.Name ?? restaurant.Name,
                LocationAddress: AddressText(location?.Address),
                LocationEmail: location?.Email ?? string.Empty,
                LocationPhone: location?.Phone ?? string.Empty,
                TaxLabel: string.IsNullOrWhiteSpace(restaurant.TaxType) ? "Tax" : restaurant.TaxType.Trim(),
                TaxPercent: restaurant.TaxPercent,
                CustomerName: $"{reservation.Customer.FirstName} {reservation.Customer.LastName}".Trim(),
                CustomerPhone: reservation.Customer.Phone ?? string.Empty,
                CustomerEmail: reservation.Customer.Email ?? string.Empty,
                ReservationCode: reservation.Code,
                ReservationStatus: reservation.Status.ToString(),
                VisitStart: reservation.StartsAt,
                Guests: reservation.Guests,
                TableLabel: reservation.Table?.Label ?? "Not yet assigned",
                Orders: orderModels,
                Payments: payments,
                Totals: totals);

            var pdf = new BillDocument(model).GeneratePdf();
            return new BillFile(pdf, "Bill-" + reservation.Code + ".pdf");
        }

        // Cashfree's payment group in plain words (upi becomes UPI). A booking advance has no gateway method.
        private static string PaymentMethodText(string method, decimal amount)
        {
            if (string.IsNullOrWhiteSpace(method))
                return amount == 0m ? "Booking advance" : "Online";

            return method.Trim().ToLowerInvariant() switch
            {
                "upi" => "UPI",
                "credit_card" => "Credit card",
                "debit_card" => "Debit card",
                "netbanking" => "Net banking",
                "wallet" => "Wallet",
                "emi" => "EMI",
                var other => char.ToUpperInvariant(other[0]) + other.Substring(1).Replace('_', ' '),
            };
        }

        // The table's location, else the restaurant's default location
        private static Location LocationOf(Reservation reservation)
        {
            var locations = reservation.Restaurant.Locations;
            var locationId = reservation.Table?.LocationId;

            return locations.FirstOrDefault(l => locationId.HasValue && l.Id == locationId.Value)
                ?? reservation.Restaurant.DefaultLocation
                ?? locations.FirstOrDefault();
        }

        private static string AddressText(Domain.ValueObjects.Address address)
        {
            if (address is null)
                return string.Empty;

            return string.Join(", ", new[] { address.Street, address.City, address.State, address.Country }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
        }

        // The line of an order: "Paid", "Covered by advance", "Partially paid" or "Unpaid"
        private static string PaymentLabelFor(ReservationOrderBill line)
        {
            if (line.IsPaid)
                return "Paid";
            if (line.Due == 0m && line.AdvanceApplied > 0m)
                return "Covered by advance";
            if (line.AdvanceApplied > 0m)
                return "Partially paid";
            return "Unpaid";
        }

        private static DateTime ToIndia(DateTimeOffset value) =>
            TimeZoneInfo.ConvertTime(value, IndiaZone).DateTime;

        private static TimeZoneInfo FindIndiaZone()
        {
            foreach (var id in new[] { "Asia/Kolkata", "India Standard Time" })
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException)
                {
                    // try the next id
                }
                catch (InvalidTimeZoneException)
                {
                    // try the next id
                }
            }

            return TimeZoneInfo.Utc;
        }
    }
}
