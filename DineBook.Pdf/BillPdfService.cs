using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.ValueObjects;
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

            // Only the owner's booking is loaded. Soft-deleted tables are included, because a booking keeps its table.
            var reservation = await _db.Reservations.AsNoTracking().IgnoreQueryFilters()
                .Include(r => r.Restaurant).ThenInclude(x => x.Locations)
                .Include(r => r.Table)
                .Include(r => r.Customer)
                .Include(r => r.FoodOrders).ThenInclude(o => o.Items)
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
                    .OrderBy(i => i.DisplayCategory)
                    .ThenBy(i => i.ItemName)
                    .Select(i => new BillLineModel(i.DisplayCategory, i.ItemName, i.Quantity,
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

            var payments = orders
                .SelectMany(o => o.Payments
                    .Where(p => p.Status == PaymentStatus.Paid)
                    .Select(p => new BillPaymentModel(
                        p.PaidDateTime.HasValue ? ToIndia(p.PaidDateTime.Value) : (DateTime?)null,
                        o.OrderNo,
                        p.PaymentMethod ?? (p.Amount.Amount == 0m ? "Booking advance" : "Online"),
                        p.TransactionId ?? "-",
                        p.Amount.Amount,
                        p.AdvanceApplied)))
                .OrderBy(p => p.PaidAt)
                .ToList();

            var model = new BillModel(
                InvoiceNo: "INV-" + reservation.Code,
                IssuedAt: ToIndia(DateTimeOffset.UtcNow),
                Logo: _logos.LogoFor(restaurant.Slug.ToString()),
                RestaurantName: restaurant.Name,
                RestaurantPhone: !string.IsNullOrWhiteSpace(location?.Phone) ? location.Phone : restaurant.Phone,
                LocationName: location?.Name ?? restaurant.Name,
                LocationAddress: AddressText(location?.Address),
                TaxLabel: string.IsNullOrWhiteSpace(restaurant.TaxType) ? "Tax" : restaurant.TaxType.Trim(),
                TaxPercent: restaurant.TaxPercent,
                CustomerName: reservation.CustomerName ?? string.Empty,
                CustomerPhone: reservation.CustomerPhone ?? string.Empty,
                CustomerEmail: reservation.CustomerEmail ?? string.Empty,
                ReservationCode: reservation.Code,
                ReservationStatus: reservation.Status.ToString(),
                VisitStart: reservation.StartsAt,
                Guests: reservation.Guests,
                TableLabel: reservation.Table?.Label ?? "to be assigned",
                Orders: orderModels,
                Payments: payments,
                Totals: totals);

            var pdf = new BillDocument(model).GeneratePdf();
            return new BillFile(pdf, "Bill-" + reservation.Code + ".pdf");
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

        private static string AddressText(Address address)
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
