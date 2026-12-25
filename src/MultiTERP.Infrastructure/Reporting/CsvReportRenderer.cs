using System.Globalization;
using System.Text;
using MultiTERP.Application.Reporting;

namespace MultiTERP.Infrastructure.Reporting;

/// <summary>
/// Minimal dependency-free CSV renderer shared by every report.
/// </summary>
public sealed class CsvReportRenderer : IReportDocumentRenderer
{
    public string Format => "csv";
    public string ContentType => "text/csv; charset=utf-8";
    public string FileExtension => "csv";

    public byte[] Render(ReportDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(",", document.Columns.Select(column => Escape(column.Header))));

        foreach (var row in document.Rows)
        {
            builder.AppendLine(string.Join(",", document.Columns.Select((_, index) =>
                Escape(index < row.Count ? row[index].Text : string.Empty))));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var content = Encoding.UTF8.GetBytes(builder.ToString());
        var result = new byte[preamble.Length + content.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(content, 0, result, preamble.Length, content.Length);
        return result;
    }

    private static string Escape(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Contains(',', StringComparison.Ordinal) ||
            text.Contains('"', StringComparison.Ordinal) ||
            text.Contains('\r', StringComparison.Ordinal) ||
            text.Contains('\n', StringComparison.Ordinal))
        {
            return $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return text;
    }
}
