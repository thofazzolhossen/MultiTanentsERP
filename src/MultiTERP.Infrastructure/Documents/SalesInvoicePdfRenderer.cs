using System.Globalization;
using MultiTERP.Application.Sales;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MultiTERP.Infrastructure.Documents;

/// <summary>
/// Builds the branded PDF attached to invoice emails and WhatsApp messages or
/// downloaded from the sales invoice page. Rendering is deterministic so the
/// same invoice can be downloaded or sent more than once.
/// </summary>
public sealed class SalesInvoicePdfRenderer : ISalesInvoicePdfRenderer
{
    private const string Ink = "#16302E";
    private const string Muted = "#5F7A76";
    private const string Line = "#DCE7E4";
    private const string Brand = "#0D9488";
    private const string BrandDark = "#103B3A";

    static SalesInvoicePdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(SalesInvoiceDto invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(34);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(Ink));

                page.Header().Element(header => ComposeHeader(header, invoice));
                page.Content().Element(content => ComposeContent(content, invoice));
                page.Footer().Element(footer => ComposeFooter(footer, invoice));
            });
        }).GeneratePdf();
    }

    private static void ComposeHeader(IContainer container, SalesInvoiceDto invoice)
    {
        container
            .Background(BrandDark)
            .PaddingVertical(18)
            .PaddingHorizontal(20)
            .Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("MultiTERP")
                        .FontSize(18).Bold().FontColor(Colors.White);
                    column.Item().PaddingTop(2)
                        .Text("Sales & Customer Solutions")
                        .FontSize(8).FontColor("#99F6E4");
                });

                row.ConstantItem(210).AlignRight().Column(column =>
                {
                    column.Item()
                        .Text("INVOICE")
                        .FontSize(16).Bold().FontColor(Colors.White);
                    column.Item().PaddingTop(2)
                        .Text(invoice.InvoiceNumber)
                        .FontSize(10).SemiBold().FontColor("#5EEAD4");
                    column.Item().PaddingTop(4)
                        .Text(invoice.TypeLabel.ToUpperInvariant())
                        .FontSize(7.5f).Bold().FontColor("#CCFBF1");
                });
            });
    }

    private static void ComposeContent(IContainer container, SalesInvoiceDto invoice)
    {
        var title = string.IsNullOrWhiteSpace(invoice.SalesOrderTitle)
            ? $"Sales order {invoice.SalesOrderNumber}"
            : invoice.SalesOrderTitle;

        container.PaddingTop(20).Column(column =>
        {
            column.Spacing(16);

            column.Item().Text(title).FontSize(15).Bold().FontColor(BrandDark);

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    left.Item().Text("BILLED TO")
                        .FontSize(7.5f).Bold().FontColor(Muted);
                    left.Item().PaddingTop(3).Text(invoice.CustomerName).FontSize(11).SemiBold();
                    if (!string.IsNullOrWhiteSpace(invoice.CompanyName))
                    {
                        left.Item().PaddingTop(1).Text(invoice.CompanyName!).FontSize(9.5f);
                    }
                    if (!string.IsNullOrWhiteSpace(invoice.CustomerEmail))
                    {
                        left.Item().PaddingTop(1).Text(invoice.CustomerEmail!).FontSize(9).FontColor(Muted);
                    }
                    if (!string.IsNullOrWhiteSpace(invoice.CustomerPhone))
                    {
                        left.Item().Text(invoice.CustomerPhone!).FontSize(9).FontColor(Muted);
                    }
                    if (!string.IsNullOrWhiteSpace(invoice.CustomerAddress))
                    {
                        left.Item().PaddingTop(2).Text(invoice.CustomerAddress!).FontSize(9).FontColor(Muted);
                    }
                });

                row.ConstantItem(195).Column(right =>
                {
                    MetaRow(right, "Issue date", invoice.IssueDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
                    if (invoice.DueDate.HasValue)
                    {
                        MetaRow(right, "Due date", invoice.DueDate.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
                    }
                    MetaRow(right, "Sales order", invoice.SalesOrderNumber);
                    MetaRow(right, "Currency", invoice.Currency);
                    MetaRow(right, "Prepared by", invoice.PreparedBy);
                });
            });

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(26);
                    columns.RelativeColumn();
                    columns.ConstantColumn(50);
                    columns.ConstantColumn(82);
                    columns.ConstantColumn(88);
                });

                table.Cell().Element(HeaderCell).Text("#").AlignCenter();
                table.Cell().Element(HeaderCell).Text("Description");
                table.Cell().Element(HeaderCell).Text("Qty").AlignRight();
                table.Cell().Element(HeaderCell).Text("Unit price").AlignRight();
                table.Cell().Element(HeaderCell).Text("Amount").AlignRight();

                foreach (var item in invoice.Items.OrderBy(x => x.Position))
                {
                    table.Cell().Element(BodyCell).Text(item.Position.ToString(CultureInfo.InvariantCulture)).AlignCenter();
                    table.Cell().Element(BodyCell).Text(item.Description);
                    table.Cell().Element(BodyCell).Text(FormatQuantity(item.Quantity)).AlignRight();
                    table.Cell().Element(BodyCell).Text(FormatMoney(item.UnitPrice, invoice.Currency)).AlignRight();
                    table.Cell().Element(BodyCell).Text(FormatMoney(item.LineTotal, invoice.Currency)).AlignRight();
                }
            });

            column.Item().AlignRight().Width(250).Column(totals =>
            {
                TotalRow(totals, "Subtotal", FormatMoney(invoice.Subtotal, invoice.Currency));
                if (invoice.DiscountAmount > 0m)
                {
                    TotalRow(totals, "Discount", "-" + FormatMoney(invoice.DiscountAmount, invoice.Currency));
                }
                if (invoice.TaxPercent > 0m)
                {
                    TotalRow(
                        totals,
                        $"Tax ({invoice.TaxPercent.ToString("0.##", CultureInfo.InvariantCulture)}%)",
                        FormatMoney(invoice.TaxAmount, invoice.Currency));
                }

                totals.Item().PaddingTop(6).BorderTop(1).BorderColor(Brand).PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text("Invoice total").FontSize(11).Bold().FontColor(BrandDark);
                    row.ConstantItem(120).AlignRight()
                        .Text(FormatMoney(invoice.Total, invoice.Currency))
                        .FontSize(12).Bold().FontColor(Brand);
                });
            });

            if (!invoice.IsFullInvoice && (invoice.DueServices.Count > 0 || invoice.DueAmount > 0m))
            {
                column.Item().Column(due =>
                {
                    due.Item().PaddingBottom(5).Text("DUE SERVICES")
                        .FontSize(8).Bold().FontColor(BrandDark);

                    if (invoice.DueServices.Count > 0)
                    {
                        due.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.ConstantColumn(50);
                                columns.ConstantColumn(82);
                                columns.ConstantColumn(88);
                            });

                            table.Cell().Element(DueHeaderCell).Text("Service");
                            table.Cell().Element(DueHeaderCell).Text("Qty due").AlignRight();
                            table.Cell().Element(DueHeaderCell).Text("Unit price").AlignRight();
                            table.Cell().Element(DueHeaderCell).Text("Amount due").AlignRight();

                            foreach (var item in invoice.DueServices)
                            {
                                table.Cell().Element(DueBodyCell).Text(item.Description);
                                table.Cell().Element(DueBodyCell).Text(FormatQuantity(item.RemainingQuantity)).AlignRight();
                                table.Cell().Element(DueBodyCell).Text(FormatMoney(item.UnitPrice, invoice.Currency)).AlignRight();
                                table.Cell().Element(DueBodyCell).Text(FormatMoney(item.Amount, invoice.Currency)).AlignRight();
                            }
                        });
                    }

                    due.Item().PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Text("Due invoice amount")
                            .FontSize(10).Bold().FontColor(BrandDark);
                        row.ConstantItem(120).AlignRight()
                            .Text(FormatMoney(invoice.DueAmount, invoice.Currency))
                            .FontSize(11).Bold().FontColor(Brand);
                    });
                });
            }

            if (!string.IsNullOrWhiteSpace(invoice.Notes))
            {
                column.Item().Column(block =>
                {
                    block.Item().Text("NOTES").FontSize(7.5f).Bold().FontColor(Muted);
                    block.Item().PaddingTop(3).Text(invoice.Notes!).FontSize(9).LineHeight(1.4f);
                });
            }
        });
    }

    private static void ComposeFooter(IContainer container, SalesInvoiceDto invoice)
    {
        container
            .PaddingTop(8)
            .BorderTop(1).BorderColor(Line)
            .PaddingTop(8)
            .Row(row =>
            {
                row.RelativeItem().Text($"{invoice.TypeLabel} {invoice.InvoiceNumber} · {invoice.CustomerName}")
                    .FontSize(8).FontColor(Muted);

                row.ConstantItem(110).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
    }

    private static void MetaRow(ColumnDescriptor column, string label, string value)
    {
        column.Item().PaddingBottom(3).Row(row =>
        {
            row.RelativeItem().Text(label).FontSize(8).FontColor(Muted);
            row.ConstantItem(95).AlignRight().Text(value).FontSize(8.5f).SemiBold();
        });
    }

    private static void TotalRow(ColumnDescriptor column, string label, string value)
    {
        column.Item().PaddingVertical(2).Row(row =>
        {
            row.RelativeItem().Text(label).FontSize(9).FontColor(Muted);
            row.ConstantItem(120).AlignRight().Text(value).FontSize(9.5f).SemiBold();
        });
    }

    private static IContainer HeaderCell(IContainer container) =>
        container
            .Background(BrandDark)
            .PaddingVertical(7)
            .PaddingHorizontal(6)
            .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor(Colors.White));

    private static IContainer DueHeaderCell(IContainer container) =>
        container
            .Background("#E6F4F1")
            .PaddingVertical(5)
            .PaddingHorizontal(6)
            .DefaultTextStyle(x => x.FontSize(7.5f).Bold().FontColor(BrandDark));

    private static IContainer DueBodyCell(IContainer container) =>
        container
            .BorderBottom(1)
            .BorderColor(Line)
            .PaddingVertical(5)
            .PaddingHorizontal(6)
            .DefaultTextStyle(x => x.FontSize(8.5f).FontColor(Ink));

    private static IContainer BodyCell(IContainer container) =>
        container
            .BorderBottom(1)
            .BorderColor(Line)
            .PaddingVertical(7)
            .PaddingHorizontal(6)
            .DefaultTextStyle(x => x.FontSize(9).FontColor(Ink));

    private static string FormatMoney(decimal value, string currency) =>
        $"{currency} {value.ToString("N2", CultureInfo.InvariantCulture)}";

    private static string FormatQuantity(decimal value) =>
        value == decimal.Truncate(value)
            ? value.ToString("0", CultureInfo.InvariantCulture)
            : value.ToString("0.##", CultureInfo.InvariantCulture);
}
