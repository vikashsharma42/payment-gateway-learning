using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Globalization;

namespace DineBook.Pdf
{
    // The bill layout: a tax-style invoice on A4. Every page repeats the restaurant and location header and the
    // location's contact line in the footer. The body holds the visit summary, each food order with its totals,
    // the bill summary, every payment received with its transaction id, and the notes.
    public sealed class BillDocument : IDocument
    {
        private static readonly string Brand = Colors.Brown.Darken2;
        private static readonly string BrandTint = Colors.Amber.Lighten4;
        private static readonly string Accent = Colors.Amber.Darken2;
        private static readonly string Ink = Colors.Grey.Darken4;
        private static readonly string Muted = Colors.Grey.Darken1;
        private static readonly string Line = Colors.Grey.Lighten2;
        private static readonly string Tint = Colors.Grey.Lighten4;
        private static readonly string Alert = Colors.Red.Darken1;
        private static readonly string Good = Colors.Green.Medium;

        private static readonly CultureInfo IndiaCulture = CultureInfo.GetCultureInfo("en-IN");

        private readonly BillModel _model;

        public BillDocument(BillModel model)
        {
            _model = model;
        }

        public DocumentMetadata GetMetadata() => new DocumentMetadata
        {
            Title = "Bill " + _model.InvoiceNo,
            Author = _model.RestaurantName,
            Subject = _model.LocationName + " · booking " + _model.ReservationCode,
        };

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.3f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontFamily(BillFonts.Family).FontSize(9).FontColor(Ink));

                page.Header().Element(ComposeHeader);

                page.Content().PaddingTop(12).Column(column =>
                {
                    column.Spacing(14);
                    column.Item().Element(ComposeParties);
                    column.Item().Element(ComposeHighlights);
                    column.Item().Element(ComposeOrders);
                    column.Item().Element(ComposeSummaryAndPayments);
                    column.Item().Element(ComposeNotes);
                });

                page.Footer().Column(column =>
                {
                    column.Spacing(2);
                    column.Item().LineHorizontal(0.5f).LineColor(Line);
                    column.Item().PaddingTop(4).Row(row =>
                    {
                        row.RelativeItem().Text(text =>
                        {
                            text.Span(LocationContactLine()).FontColor(Muted).FontSize(7.5f);
                        });
                        row.AutoItem().Text(text =>
                        {
                            text.Span("Invoice " + _model.InvoiceNo + "   ").FontColor(Muted).FontSize(7.5f);
                            text.Span("Page ").FontColor(Muted).FontSize(7.5f);
                            text.CurrentPageNumber().FontColor(Muted).FontSize(7.5f);
                            text.Span(" of ").FontColor(Muted).FontSize(7.5f);
                            text.TotalPages().FontColor(Muted).FontSize(7.5f);
                        });
                    });
                });
            });
        }

        private void ComposeHeader(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.Spacing(12);

                    if (_model.Logo is not null)
                        row.ConstantItem(56).Height(56).Image(_model.Logo).FitArea();

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(_model.RestaurantName).FontSize(20).Bold().FontColor(Brand);
                        c.Item().Text(_model.LocationName).SemiBold().FontSize(10);
                        if (!string.IsNullOrWhiteSpace(_model.LocationAddress))
                            c.Item().Text(_model.LocationAddress).FontColor(Muted);

                        c.Item().PaddingTop(2).Text(text =>
                        {
                            if (!string.IsNullOrWhiteSpace(_model.LocationPhone))
                            {
                                text.Span("Phone  ").FontColor(Muted);
                                text.Span(_model.LocationPhone + "     ");
                            }
                            if (!string.IsNullOrWhiteSpace(_model.LocationEmail))
                            {
                                text.Span("Email  ").FontColor(Muted);
                                text.Span(_model.LocationEmail);
                            }
                        });
                    });

                    row.AutoItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text("BILL").FontSize(20).Bold().FontColor(Brand);
                        c.Item().PaddingTop(4).AlignRight().Text(text =>
                        {
                            text.Span("Invoice  ").FontColor(Muted);
                            text.Span(_model.InvoiceNo).SemiBold();
                        });
                        c.Item().AlignRight().Text(text =>
                        {
                            text.Span("Issued  ").FontColor(Muted);
                            text.Span(_model.IssuedAt.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture));
                        });
                        c.Item().AlignRight().Text(text =>
                        {
                            text.Span("Booking  ").FontColor(Muted);
                            text.Span(_model.ReservationCode).SemiBold();
                        });
                        if (IsPaidInFull())
                        {
                            c.Item().PaddingTop(5).AlignRight().Background(Good).PaddingVertical(3).PaddingHorizontal(8)
                                .Text("PAID").FontSize(8).Bold().FontColor(Colors.White);
                        }
                    });
                });

                column.Item().PaddingTop(10).Height(4).Background(Accent);
            });
        }

        private void ComposeParties(IContainer container)
        {
            container.Border(0.5f).BorderColor(Line).Row(row =>
            {
                row.RelativeItem().Padding(10).Column(c =>
                {
                    Label(c, "BILLED TO");
                    c.Item().Text(_model.CustomerName).SemiBold().FontSize(10);
                    if (!string.IsNullOrWhiteSpace(_model.CustomerPhone))
                        c.Item().Text(_model.CustomerPhone);
                    if (!string.IsNullOrWhiteSpace(_model.CustomerEmail))
                        c.Item().Text(_model.CustomerEmail);
                });

                row.RelativeItem().BorderLeft(0.5f).BorderColor(Line).Padding(10).Column(c =>
                {
                    Label(c, "VISIT");
                    c.Item().Text(_model.VisitStart.ToString("dddd, dd MMMM yyyy", CultureInfo.InvariantCulture)).SemiBold();
                    c.Item().Text("Arrival " + _model.VisitStart.ToString("h:mm tt", CultureInfo.InvariantCulture));
                    c.Item().Text(_model.Guests + (_model.Guests == 1 ? " guest" : " guests") + "  ·  Table " + _model.TableLabel);
                    c.Item().Text("Booking status " + _model.ReservationStatus).FontColor(Muted);
                });

                row.RelativeItem().BorderLeft(0.5f).BorderColor(Line).Padding(10).Column(c =>
                {
                    Label(c, "BOOKING");
                    c.Item().Text(text =>
                    {
                        text.Span("Advance paid  ").FontColor(Muted);
                        text.Span(Inr(_model.Totals.BookingAdvancePaid)).SemiBold();
                    });
                    c.Item().Text(text =>
                    {
                        text.Span("Food orders  ").FontColor(Muted);
                        text.Span(_model.Orders.Count.ToString(CultureInfo.InvariantCulture)).SemiBold();
                    });
                    c.Item().Text(text =>
                    {
                        text.Span("Items served  ").FontColor(Muted);
                        text.Span(TotalItems().ToString(CultureInfo.InvariantCulture)).SemiBold();
                    });
                    c.Item().Text(text =>
                    {
                        text.Span("Payments  ").FontColor(Muted);
                        text.Span(_model.Payments.Count.ToString(CultureInfo.InvariantCulture)).SemiBold();
                    });
                });
            });
        }

        // Four figures at a glance: the bill total, the booking advance used, the payments received, and the total paid
        private void ComposeHighlights(IContainer container)
        {
            var t = _model.Totals;

            container.Row(row =>
            {
                row.Spacing(8);
                Tile(row, "Total bill", Inr(t.Total), Ink);
                Tile(row, "Booking advance", Inr(t.AdvanceApplied), Ink);
                Tile(row, "Payments received so far", Inr(t.PreviousPayments), Ink);
                Tile(row, "Total paid", Inr(t.AdvanceApplied + t.PreviousPayments), Good);
            });
        }

        private void ComposeOrders(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(12);
                column.Item().Text("Food orders").FontSize(11).Bold().FontColor(Brand);

                if (_model.Orders.Count == 0)
                {
                    column.Item().Text("No food has been ordered for this visit.").FontColor(Muted);
                    return;
                }

                foreach (var order in _model.Orders)
                {
                    column.Item().Border(0.5f).BorderColor(Line).Column(block =>
                    {
                        block.Item().Background(BrandTint).PaddingVertical(6).PaddingHorizontal(8).Row(row =>
                        {
                            row.RelativeItem().Text(text =>
                            {
                                text.Span(order.OrderNo).SemiBold();
                                text.Span("   placed " + order.PlacedAt.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture)).FontColor(Muted);
                                text.Span("   " + order.OrderStatus).FontColor(Muted);
                            });
                            row.AutoItem().Text(order.PaymentStatus).SemiBold()
                                .FontColor(order.PaymentStatus == "Paid" || order.PaymentStatus == "Covered by advance" ? Good : Alert);
                        });

                        block.Item().Padding(8).Column(body =>
                        {
                            body.Spacing(8);

                            body.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3.2f);
                                    columns.RelativeColumn(1.8f);
                                    columns.ConstantColumn(36);
                                    columns.RelativeColumn(1.6f);
                                    columns.RelativeColumn(1.6f);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(HeaderCell).Text("Item").SemiBold();
                                    header.Cell().Element(HeaderCell).Text("Category").SemiBold();
                                    header.Cell().Element(HeaderCell).AlignRight().Text("Qty").SemiBold();
                                    header.Cell().Element(HeaderCell).AlignRight().Text("Unit price").SemiBold();
                                    header.Cell().Element(HeaderCell).AlignRight().Text("Amount").SemiBold();
                                });

                                foreach (var line in order.Lines)
                                {
                                    table.Cell().Element(BodyCell).Text(line.Item);
                                    table.Cell().Element(BodyCell).Text(line.Category).FontColor(Muted);
                                    table.Cell().Element(BodyCell).AlignRight().Text(line.Quantity.ToString(CultureInfo.InvariantCulture));
                                    table.Cell().Element(BodyCell).AlignRight().Text(Inr(line.UnitPrice));
                                    table.Cell().Element(BodyCell).AlignRight().Text(Inr(line.LineTotal));
                                }
                            });

                            body.Item().Row(row =>
                            {
                                row.RelativeItem();
                                row.ConstantItem(240).Column(c =>
                                {
                                    MoneyRow(c, "Subtotal", Inr(order.Totals.Subtotal));
                                    MoneyRow(c, _model.TaxLabel + " " + _model.TaxPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%", Inr(order.Totals.Tax));
                                    MoneyRow(c, "Other fees", Inr(order.Totals.AccessFee));
                                    MoneyRow(c, "Order total", Inr(order.Totals.Total), strong: true);
                                    if (order.Totals.AdvanceApplied > 0m)
                                        MoneyRow(c, "Paid from booking advance", Inr(order.Totals.AdvanceApplied));
                                    if (order.Totals.PaidOnline > 0m)
                                        MoneyRow(c, "Paid online", Inr(order.Totals.PaidOnline));
                                });
                            });
                        });
                    });
                }
            });
        }

        private void ComposeSummaryAndPayments(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(14);
                column.Item().Element(ComposeSummary);
                column.Item().Element(ComposePayments);
            });
        }

        private void ComposeSummary(IContainer container)
        {
            var t = _model.Totals;

            container.Row(row =>
            {
                row.RelativeItem();
                row.ConstantItem(260).Background(Colors.Brown.Lighten5).Border(0.5f).BorderColor(Line).Padding(10).Column(column =>
                {
                    column.Spacing(3);
                    column.Item().PaddingBottom(4).Text("Bill summary").FontSize(11).Bold().FontColor(Brand);

                    MoneyRow(column, "Food subtotal", Inr(t.FoodSubtotal));
                    MoneyRow(column, _model.TaxLabel + " " + _model.TaxPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%", Inr(t.Tax));
                    MoneyRow(column, "Other fees", Inr(t.AccessFees));
                    MoneyRow(column, "Total bill", Inr(t.Total), strong: true);

                    column.Item().PaddingTop(6).Text("Paid").FontSize(8).Bold().FontColor(Muted);
                    MoneyRow(column, "Booking advance", Inr(t.AdvanceApplied));
                    MoneyRow(column, "Payments received so far", Inr(t.PreviousPayments));

                    column.Item().PaddingTop(6).Background(Brand).PaddingVertical(6).PaddingHorizontal(8).Row(row =>
                    {
                        row.RelativeItem().Text("Total paid").FontSize(11).Bold().FontColor(Colors.White);
                        row.AutoItem().Text(Inr(t.AdvanceApplied + t.PreviousPayments)).FontSize(11).Bold().FontColor(Colors.White);
                    });
                });
            });
        }

        private void ComposePayments(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(6);
                column.Item().Text("Payments received so far").FontSize(11).Bold().FontColor(Brand);

                if (_model.Payments.Count == 0)
                {
                    column.Item().Text("No payments have been received yet.").FontColor(Muted);
                    return;
                }

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.0f);
                        columns.RelativeColumn(1.7f);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(2.9f);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(1.5f);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCell).Text("Date").SemiBold();
                        header.Cell().Element(HeaderCell).Text("Order").SemiBold();
                        header.Cell().Element(HeaderCell).Text("Method").SemiBold();
                        header.Cell().Element(HeaderCell).Text("Transaction reference").SemiBold();
                        header.Cell().Element(HeaderCell).AlignRight().Text("Paid online").SemiBold();
                        header.Cell().Element(HeaderCell).AlignRight().Text("Advance").SemiBold();
                    });

                    foreach (var p in _model.Payments)
                    {
                        table.Cell().Element(BodyCell).Text(p.PaidAt.HasValue
                            ? p.PaidAt.Value.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture)
                            : "-");
                        table.Cell().Element(BodyCell).Text(p.OrderNo).FontSize(8);
                        table.Cell().Element(BodyCell).Text(p.Method);
                        table.Cell().Element(BodyCell).Text(p.TransactionId).FontSize(7.5f)
                            .FontColor(p.TransactionId.StartsWith("Not", StringComparison.Ordinal) ? Muted : Ink);
                        table.Cell().Element(BodyCell).AlignRight().Text(p.PaidOnline > 0m ? Inr(p.PaidOnline) : "-");
                        table.Cell().Element(BodyCell).AlignRight().Text(p.AdvanceApplied > 0m ? Inr(p.AdvanceApplied) : "-");
                    }
                });
            });
        }

        private void ComposeNotes(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(2);
                column.Item().Text("Notes").FontSize(9).Bold().FontColor(Muted);
                column.Item().Text("The booking advance is deducted from the food bill. Amounts shown include tax and fees as listed.").FontSize(8).FontColor(Muted);
                column.Item().Text("For a payment query, quote the invoice number and transaction ID to " + LocationContactLine() + ".").FontSize(8).FontColor(Muted);
                column.Item().PaddingTop(8).AlignCenter().Text("Thank you for dining with us. We look forward to welcoming you again.").FontSize(10).SemiBold().FontColor(Brand);
                column.Item().AlignCenter().Text("This is a computer-generated bill and needs no signature.").FontSize(7.5f).FontColor(Muted);
            });
        }

        private bool IsPaidInFull() => _model.Totals.Remaining <= 0m;

        private int TotalItems()
        {
            var count = 0;
            foreach (var order in _model.Orders)
                foreach (var line in order.Lines)
                    count += line.Quantity;
            return count;
        }

        // Location name, email and phone for the footer and the payment query note
        private string LocationContactLine()
        {
            var parts = new[] { _model.LocationName, _model.LocationEmail, _model.LocationPhone };
            return string.Join("  ·  ", Array.FindAll(parts, p => !string.IsNullOrWhiteSpace(p)));
        }

        private static void Label(ColumnDescriptor column, string text) =>
            column.Item().Text(text).FontSize(7.5f).Bold().FontColor(Muted);

        private static void Tile(RowDescriptor row, string label, string value, string color)
        {
            row.RelativeItem().Background(BrandTint).Padding(8).Column(c =>
            {
                c.Item().Text(label.ToUpperInvariant()).FontSize(7).Bold().FontColor(Muted);
                c.Item().PaddingTop(2).Text(value).FontSize(12).Bold().FontColor(color);
            });
        }

        private static void MoneyRow(ColumnDescriptor column, string label, string value, bool strong = false, string color = null)
        {
            column.Item().Row(row =>
            {
                var labelText = row.RelativeItem().Text(label);
                var valueText = row.AutoItem().AlignRight().Text(value);

                if (strong)
                {
                    labelText.Bold();
                    valueText.Bold();
                }

                if (color is not null)
                    valueText.FontColor(color);
            });
        }

        private static IContainer HeaderCell(IContainer container) =>
            container.Background(Tint).PaddingVertical(4).PaddingHorizontal(4);

        private static IContainer BodyCell(IContainer container) =>
            container.BorderBottom(0.5f).BorderColor(Line).PaddingVertical(4).PaddingHorizontal(4);

        // Indian grouping (1,23,456.00) with the rupee sign. A negative amount is shown with a leading minus.
        public static string Inr(decimal amount) =>
            (amount < 0m ? "-₹" : "₹") + Math.Abs(amount).ToString("N2", IndiaCulture);
    }
}
