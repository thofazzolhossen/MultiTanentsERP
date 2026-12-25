using System.Globalization;
using MultiTERP.Application.Reporting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MultiTERP.Infrastructure.Reporting;

/// <summary>
/// Renders any <see cref="ReportDocument"/> to a printable, branded PDF using
/// the free QuestPDF Community licence. Every module uses the same renderer.
/// </summary>
public sealed class PdfReportRenderer : IReportDocumentRenderer
{
    private const string Ink = "#16302E";
    private const string Muted = "#5F7A76";
    private const string Line = "#DCE7E4";
    private const string Brand = "#0D9488";
    private const string BrandDark = "#103B3A";

    static PdfReportRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public string Format => "pdf";
    public string ContentType => "application/pdf";
    public string FileExtension => "pdf";

    public byte[] Render(ReportDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var landscape = document.Columns.Count > 6;
        var fontSize = document.Columns.Count switch
        {
            >= 20 => 5.6f,
            >= 15 => 6.3f,
            >= 11 => 7.1f,
            _ => 8.2f
        };

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(landscape ? 22 : 32);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontSize(8.5f).FontColor(Ink));

                page.Header().Element(header => ComposeHeader(header, document));
                page.Content().PaddingTop(8).Element(content => ComposeContent(content, document, fontSize));
                page.Footer().Element(footer => ComposeFooter(footer, document));
            });
        }).GeneratePdf();
    }

    private static void ComposeHeader(IContainer container, ReportDocument document)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("MultiTERP").FontSize(12).Bold().FontColor(Brand);
                if (!string.IsNullOrWhiteSpace(document.TenantName))
                {
                    row.ConstantItem(260).AlignRight().Text(document.TenantName)
                        .FontSize(8).FontColor(Muted);
                }
            });

            column.Item().PaddingTop(3).Text(document.Title)
                .FontSize(document.Columns.Count >= 15 ? 14 : 16).Bold().FontColor(BrandDark);

            if (!string.IsNullOrWhiteSpace(document.Subtitle))
            {
                column.Item().PaddingTop(1).Text(document.Subtitle)
                    .FontSize(8).FontColor(Muted);
            }

            column.Item().PaddingTop(5).Text(ReportDocumentGeometry.MetaLine(document))
                .FontSize(7.2f).FontColor(Muted);

            if (document.Filters.Count > 0)
            {
                column.Item().PaddingTop(5)
                    .Background("#F0FDFA")
                    .PaddingVertical(4)
                    .PaddingHorizontal(6)
                    .Text(ReportDocumentGeometry.FilterLine(document))
                    .FontSize(7.2f).FontColor(Ink);
            }

            column.Item().PaddingTop(6).LineHorizontal(1).LineColor(Brand);
        });
    }

    private static void ComposeContent(IContainer container, ReportDocument document, float fontSize)
    {
        if (document.Rows.Count == 0 || document.Columns.Count == 0)
        {
            container.PaddingTop(14).Text("No records found for the selected filters.")
                .FontSize(9).FontColor(Muted);
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var weight in ReportDocumentGeometry.ColumnWeights(document))
                {
                    columns.RelativeColumn(weight);
                }
            });

            table.Header(header =>
            {
                for (var index = 0; index < document.Columns.Count; index++)
                {
                    var column = document.Columns[index];
                    var cell = header.Cell()
                        .Background(BrandDark)
                        .PaddingVertical(3.5f)
                        .PaddingHorizontal(2.5f);

                    if (ReportDocumentGeometry.IsNumeric(column))
                    {
                        cell.AlignRight().Text(column.Header)
                            .FontSize(fontSize).Bold().FontColor(Colors.White);
                    }
                    else
                    {
                        cell.Text(column.Header)
                            .FontSize(fontSize).Bold().FontColor(Colors.White);
                    }
                }
            });

            for (var rowIndex = 0; rowIndex < document.Rows.Count; rowIndex++)
            {
                var row = document.Rows[rowIndex];
                var backgroundColor = rowIndex % 2 == 1 ? "#F8FBFA" : "#FFFFFF";

                for (var columnIndex = 0; columnIndex < document.Columns.Count; columnIndex++)
                {
                    var column = document.Columns[columnIndex];
                    var cellValue = columnIndex < row.Count ? row[columnIndex] : new ReportCell(string.Empty);
                    var text = ReportTextSanitizer.Clean(cellValue.Text);
                    var cell = table.Cell()
                        .Background(backgroundColor)
                        .BorderBottom(1)
                        .BorderColor("#E5EFEC")
                        .PaddingVertical(2.6f)
                        .PaddingHorizontal(2.5f);

                    var descriptor = ReportDocumentGeometry.IsNumeric(column)
                        ? cell.AlignRight().Text(text).FontSize(fontSize).FontColor(Ink)
                        : cell.Text(text).FontSize(fontSize).FontColor(Ink);

                    if (column.Key is "netPay" or "netTotal" || column.Key == "status" && !ReportDocumentGeometry.IsNumeric(column))
                    {
                        descriptor.SemiBold();
                    }
                }
            }
        });
    }

    private static void ComposeFooter(IContainer container, ReportDocument document)
    {
        container
            .PaddingTop(5)
            .BorderTop(1).BorderColor(Line)
            .PaddingTop(5)
            .Row(row =>
            {
                var left = $"Generated {document.GeneratedAt.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture)} UTC";
                if (!string.IsNullOrWhiteSpace(document.GeneratedBy))
                {
                    left += $" by {document.GeneratedBy}";
                }

                if (!string.IsNullOrWhiteSpace(document.TenantName))
                {
                    left += $"   |   {document.TenantName}";
                }

                row.RelativeItem().Text(left).FontSize(7).FontColor(Muted);
                row.ConstantItem(110).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(7).FontColor(Muted));
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
    }
}
