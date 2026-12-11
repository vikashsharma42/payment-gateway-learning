using DineBook.Application.Services.Interface;
using System;
using System.Collections.Generic;

namespace DineBook.Pdf
{
    // One dish line of a food order
    public sealed record BillLineModel(string Category, string Item, int Quantity, decimal UnitPrice, decimal LineTotal);

    // One food order of the visit, with its payment state
    public sealed record BillOrderModel(
        string OrderNo,
        DateTime PlacedAt,
        string OrderStatus,
        string PaymentStatus,
        IReadOnlyList<BillLineModel> Lines,
        ReservationOrderBill Totals);

    // One payment received for an order. A booking-advance settlement has no online amount.
    public sealed record BillPaymentModel(
        DateTime? PaidAt,
        string OrderNo,
        string Method,
        string TransactionId,
        decimal PaidOnline,
        decimal AdvanceApplied);

    // Everything the bill prints. Built from the database by BillPdfService, nothing is computed in the layout.
    public sealed record BillModel(
        string InvoiceNo,
        DateTime IssuedAt,
        byte[] Logo,
        string RestaurantName,
        string RestaurantPhone,
        string RestaurantEmail,
        string LocationName,
        string LocationAddress,
        string LocationEmail,
        string LocationPhone,
        string TaxLabel,
        decimal TaxPercent,
        string CustomerName,
        string CustomerPhone,
        string CustomerEmail,
        string ReservationCode,
        string ReservationStatus,
        DateTime VisitStart,
        int Guests,
        string TableLabel,
        IReadOnlyList<BillOrderModel> Orders,
        IReadOnlyList<BillPaymentModel> Payments,
        ReservationBill Totals);
}
