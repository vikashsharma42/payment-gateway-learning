using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Globalization;

namespace DineBook.Pdf
{
    // The bill layout: one A4 page per bill, with the restaurant header, guest and visit details,
    // each food order with its totals, the bill summary and the payments received.
    public sealed class BillDocument : IDocument
    {
        private static readonly string Brand = Colors.Brown.Darken2;
        private static readonly string Ink = Colors.Grey.Darken4;
        private static readonly string Muted = Colors.Grey.Darken1;
        private static readonly string Line = Colors.Grey.Lighten2;
        private static readonly string Tint = Colors.Grey.Lighten4;
        private static readonly string Alert = Colors.Red.Darken1;
        private static readonly string Good = Colors.Green.Darken2;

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
        };

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.4f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontFamily(BillFonts.Family).FontSize(9).FontColor(Ink));

                page.Header().Element(ComposeHeader);

                page.Content().PaddingTop(14).Column(column =>
                {
                    column.Spacing(14);
                    column.Item().Element(ComposeGuest);
                    column.Item().Element(ComposeOrders);
                    column.Item().Element(ComposeSummary);
                    column.Item().Element(ComposePayments);
                    column.Item().Element(ComposeNotes);
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span($"{_model.RestaurantName} · {_model.InvoiceNo}").FontColor(Muted);
                    });
                    row.AutoItem().Text(text =>
                    {
                        text.Span("Page ").FontColor(Muted);
                        text.CurrentPageNumber().FontColor(Muted);
                        text.Span(" of ").FontColor(Muted);
                        text.TotalPages().FontColor(Muted);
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
                        row.ConstantItem(60).Height(60).Image(_model.Logo).FitArea();

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(_model.RestaurantName).FontSize(18).Bold().FontColor(Brand);
                        c.Item().Text(_model.LocationName).SemiBold();
                        if (!string.IsNullOrWhiteSpace(_model.LocationAddress))
                            c.Item().Text(_model.LocationAddress).FontColor(Muted);
                        if (!string.IsNullOrWhiteSpace(_model.RestaurantPhone))
                            c.Item().Text("Phone " + _model.RestaurantPhone).FontColor(Muted);
                    });

                    row.AutoItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text("BILL").FontSize(16).Bold();
                        c.Item().AlignRight().Text("Invoice " + _model.InvoiceNo);
                        c.Item().AlignRight().Text("Issued " + _model.IssuedAt.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture));
                        c.Item().PaddingTop(4).AlignRight().Text(StatusText()).FontSize(9).Bold()
                            .FontColor(_model.Totals.Remaining > 0m ? Alert : Good);
                    });
                });

                column.Item().PaddingTop(8).LineHorizontal(1).LineColor(Brand);
            });
        }

        private string StatusText() =>
            _model.Totals.Remaining > 0m
                ? "BALANCE DUE " + Inr(_model.Totals.Remaining)
                : "PAID IN FULL";

        private void ComposeGuest(IContainer container)
        {
            container.Border(0.5f).BorderColor(Line).Padding(10).Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    Label(c, "BILLED TO");
                    c.Item().Text(_model.CustomerName).SemiBold();
                    c.Item().Text(_model.CustomerPhone);
                    c.Item().Text(_model.CustomerEmail);
                });

                row.RelativeItem().Column(c =>
                {
                    Label(c, "VISIT");
                    c.Item().Text("Booking " + _model.ReservationCode).SemiBold();
                    c.Item().Text(_model.VisitStart.ToString("ddd, dd MMM yyyy 'at' h:mm tt", CultureInfo.InvariantCulture));
                    c.Item().Text(_model.Guests + (_model.Guests == 1 ? " guest" : " guests") + " · Table " + _model.TableLabel);
                    c.Item().Text("Status " + _model.ReservationStatus).FontColor(Muted);
                });
            });
        }

        private void ComposeOrders(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(12);
                column.Item().Text("Food orders").FontSize(11).Bold();

                if (_model.Orders.Count == 0)
                {
                    column.Item().Text("No food ordered for this visit.").FontColor(Muted);
                    return;
                }

                foreach (var order in _model.Orders)
                {
                    column.Item().Column(block =>
                    {
                        block.Spacing(4);

                        block.Item().Row(row =>
                        {
                            row.RelativeItem().Text(text =>
                            {
                                text.Span(order.OrderNo).SemiBold();
                                text.Span("   placed " + order.PlacedAt.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture)).FontColor(Muted);
                                text.Span("   " + order.OrderStatus).FontColor(Muted);
                            });
                            row.AutoItem().Text(order.PaymentStatus).SemiBold();
                        });

                        block.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.ConstantColumn(40);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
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

                        block.Item().AlignRight().Width(230).Column(c =>
                        {
                            MoneyRow(c, "Subtotal", Inr(order.Totals.Subtotal));
                            MoneyRow(c, _model.TaxLabel + " " + _model.TaxPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%", Inr(order.Totals.Tax));
                            MoneyRow(c, "Other fees", Inr(order.Totals.AccessFee));
                            MoneyRow(c, "Order total", Inr(order.Totals.Total), strong: true);
                            if (order.Totals.AdvanceApplied > 0m)
                                MoneyRow(c, "Booking advance applied", "-" + Inr(order.Totals.AdvanceApplied));
                            if (order.Totals.PaidOnline > 0m)
                                MoneyRow(c, "Paid online", "-" + Inr(order.Totals.PaidOnline));
                            MoneyRow(c, "Amount due", Inr(order.Totals.Due), strong: true, color: order.Totals.Due > 0m ? Alert : Good);
                        });
                    });
                }
            });
        }

        private void ComposeSummary(IContainer container)
        {
            var t = _model.Totals;

            container.AlignRight().Width(260).Column(column =>
            {
                column.Spacing(3);
                column.Item().PaddingBottom(4).Text("Bill summary").FontSize(11).Bold();

                MoneyRow(column, "Food subtotal", Inr(t.FoodSubtotal));
                MoneyRow(column, _model.TaxLabel + " " + _model.TaxPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%", Inr(t.Tax));
                MoneyRow(column, "Other fees", Inr(t.AccessFees));
                MoneyRow(column, "Total bill", Inr(t.Total), strong: true);
                MoneyRow(column, "Booking advance paid", Inr(t.BookingAdvancePaid));
                MoneyRow(column, "Booking advance applied", "-" + Inr(t.AdvanceApplied));
                MoneyRow(column, "Previous payments", "-" + Inr(t.PreviousPayments));
                column.Item().PaddingTop(4).BorderTop(1).BorderColor(Brand).PaddingTop(4).Row(row =>
                {
                    row.RelativeItem().Text("Remaining balance").FontSize(11).Bold().FontColor(Brand);
                    row.AutoItem().Text(Inr(t.Remaining)).FontSize(11).Bold().FontColor(Brand);
                });
            });
        }

        private void ComposePayments(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(6);
                column.Item().Text("Payments received").FontSize(11).Bold();

                if (_model.Payments.Count == 0)
                {
                    column.Item().Text("No payments received yet.").FontColor(Muted);
                    return;
                }

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.2f);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2.6f);
                        columns.RelativeColumn(1.6f);
                        columns.RelativeColumn(1.6f);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCell).Text("Date").SemiBold();
                        header.Cell().Element(HeaderCell).Text("Order").SemiBold();
                        header.Cell().Element(HeaderCell).Text("Method").SemiBold();
                        header.Cell().Element(HeaderCell).Text("Transaction ID").SemiBold();
                        header.Cell().Element(HeaderCell).AlignRight().Text("Paid online").SemiBold();
                        header.Cell().Element(HeaderCell).AlignRight().Text("Advance").SemiBold();
                    });

                    foreach (var p in _model.Payments)
                    {
                        table.Cell().Element(BodyCell).Text(p.PaidAt.HasValue
                            ? p.PaidAt.Value.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture)
                            : "-");
                        table.Cell().Element(BodyCell).Text(p.OrderNo);
                        table.Cell().Element(BodyCell).Text(p.Method);
                        table.Cell().Element(BodyCell).Text(p.TransactionId).FontSize(8);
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
                column.Item().Text("This is a computer-generated bill and needs no signature.").FontSize(8).FontColor(Muted);
            });
        }

        private static void Label(ColumnDescriptor column, string text) =>
            column.Item().Text(text).FontSize(7.5f).Bold().FontColor(Muted);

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
