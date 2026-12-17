using System.Globalization;
using MultiTERP.Application.CRM;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MultiTERP.Infrastructure.Documents;

/// <summary>
/// Builds the branded PDF attached to emails and downloaded from the sales
/// document pages. Rendering is deterministic so the same document can be
/// downloaded or sent more than once.
/// </summary>
public sealed class SalesDocumentPdfRenderer : ISalesDocumentPdfRenderer
{
    private const string Ink = "#16302E";
    private const string Muted = "#5F7A76";
    private const string Line = "#DCE7E4";
    private const string Brand = "#0D9488";
    private const string BrandDark = "#103B3A";

    static SalesDocumentPdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(SalesDocumentDto document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(34);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(Ink));

                page.Header().Element(header => ComposeHeader(header, document));
                page.Content().Element(content => ComposeContent(content, document));
                page.Footer().Element(footer => ComposeFooter(footer, document));
            });
        }).GeneratePdf();
    }

    private static void ComposeHeader(IContainer container, SalesDocumentDto document)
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
                        .Text(document.TypeLabel.ToUpperInvariant())
                        .FontSize(16).Bold().FontColor(Colors.White);
                    column.Item().PaddingTop(2)
                        .Text(document.DocumentNumber)
                        .FontSize(10).SemiBold().FontColor("#5EEAD4");
                    column.Item().PaddingTop(4)
                        .Text(document.StatusLabel.ToUpperInvariant())
                        .FontSize(7.5f).Bold().FontColor("#CCFBF1");
                });
            });
    }

    private static void ComposeContent(IContainer container, SalesDocumentDto document)
    {
        container.PaddingTop(20).Column(column =>
        {
            column.Spacing(16);

            column.Item().Text(document.Title).FontSize(15).Bold().FontColor(BrandDark);

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    left.Item().Text("PREPARED FOR")
                        .FontSize(7.5f).Bold().FontColor(Muted);
                    left.Item().PaddingTop(3).Text(document.CustomerName).FontSize(11).SemiBold();
                    if (!string.IsNullOrWhiteSpace(document.CompanyName))
                    {
                        left.Item().PaddingTop(1).Text(document.CompanyName!).FontSize(9.5f);
                    }
                    if (!string.IsNullOrWhiteSpace(document.CustomerEmail))
                    {
                        left.Item().PaddingTop(1).Text(document.CustomerEmail!).FontSize(9).FontColor(Muted);
                    }
                    if (!string.IsNullOrWhiteSpace(document.CustomerPhone))
                    {
                        left.Item().Text(document.CustomerPhone!).FontSize(9).FontColor(Muted);
                    }
                    if (!string.IsNullOrWhiteSpace(document.CustomerAddress))
                    {
                        left.Item().PaddingTop(2).Text(document.CustomerAddress!).FontSize(9).FontColor(Muted);
                    }
                });

                row.ConstantItem(195).Column(right =>
                {
                    MetaRow(right, "Issue date", document.IssueDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
                    if (document.ValidUntil.HasValue)
                    {
                        MetaRow(right, "Valid until", document.ValidUntil.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
                    }
                    MetaRow(right, "Currency", document.Currency);
                    MetaRow(right, "Prepared by", document.PreparedBy);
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

                foreach (var item in document.Items.OrderBy(x => x.Position))
                {
                    table.Cell().Element(BodyCell).Text(item.Position.ToString(CultureInfo.InvariantCulture)).AlignCenter();
                    table.Cell().Element(BodyCell).Text(item.Description);
                    table.Cell().Element(BodyCell).Text(FormatQuantity(item.Quantity)).AlignRight();
                    table.Cell().Element(BodyCell).Text(FormatMoney(item.UnitPrice, document.Currency)).AlignRight();
                    table.Cell().Element(BodyCell).Text(FormatMoney(item.LineTotal, document.Currency)).AlignRight();
                }
            });

            column.Item().AlignRight().Width(250).Column(totals =>
            {
                TotalRow(totals, "Subtotal", FormatMoney(document.Subtotal, document.Currency));
                if (document.DiscountAmount > 0m)
                {
                    TotalRow(totals, "Discount", "-" + FormatMoney(document.DiscountAmount, document.Currency));
                }
                if (document.TaxPercent > 0m)
                {
                    TotalRow(
                        totals,
                        $"Tax ({document.TaxPercent.ToString("0.##", CultureInfo.InvariantCulture)}%)",
                        FormatMoney(document.TaxAmount, document.Currency));
                }

                totals.Item().PaddingTop(6).BorderTop(1).BorderColor(Brand).PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text("Total").FontSize(11).Bold().FontColor(BrandDark);
                    row.ConstantItem(120).AlignRight()
                        .Text(FormatMoney(document.Total, document.Currency))
                        .FontSize(12).Bold().FontColor(Brand);
                });
            });

            if (!string.IsNullOrWhiteSpace(document.Notes))
            {
                column.Item().Column(block =>
                {
                    block.Item().Text("NOTES").FontSize(7.5f).Bold().FontColor(Muted);
                    block.Item().PaddingTop(3).Text(document.Notes!).FontSize(9).LineHeight(1.4f);
                });
            }

            if (!string.IsNullOrWhiteSpace(document.Terms))
            {
                column.Item().Column(block =>
                {
                    block.Item().Text("TERMS & CONDITIONS").FontSize(7.5f).Bold().FontColor(Muted);
                    block.Item().PaddingTop(3).Text(document.Terms!).FontSize(9).LineHeight(1.4f);
                });
            }
        });
    }

    private static void ComposeFooter(IContainer container, SalesDocumentDto document)
    {
        container
            .PaddingTop(8)
            .BorderTop(1).BorderColor(Line)
            .PaddingTop(8)
            .Row(row =>
            {
                row.RelativeItem().Text($"{document.TypeLabel} {document.DocumentNumber} · {document.CustomerName}")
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
