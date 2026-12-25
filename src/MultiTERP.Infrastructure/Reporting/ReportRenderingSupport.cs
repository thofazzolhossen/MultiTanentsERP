using System.Globalization;
using System.Text;
using MultiTERP.Application.Reporting;

namespace MultiTERP.Infrastructure.Reporting;

internal static class ReportTextSanitizer
{
    public static string Clean(string? value, int maxLength = 32767)
    {
        if (string.IsNullOrEmpty(value) || maxLength <= 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(Math.Min(value.Length, maxLength));
        for (var index = 0; index < value.Length && builder.Length < maxLength; index++)
        {
            var character = value[index];
            if (char.IsHighSurrogate(character))
            {
                if (index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
                {
                    if (builder.Length + 2 > maxLength)
                    {
                        break;
                    }

                    builder.Append(character);
                    builder.Append(value[++index]);
                }

                continue;
            }

            if (char.IsLowSurrogate(character))
            {
                continue;
            }

            if (character is '\t' or '\n' or '\r' || character >= ' ')
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}

internal static class ReportDocumentGeometry
{
    public static float[] ColumnWeights(ReportDocument document)
    {
        var columns = document.Columns;
        if (columns.Count == 0)
        {
            return [];
        }

        var weights = new float[columns.Count];
        for (var index = 0; index < columns.Count; index++)
        {
            weights[index] = columns[index].Weight > 0 ? columns[index].Weight : 1f;
        }

        return weights;
    }

    public static int EstimateWidth(ReportDocument document, int columnIndex)
    {
        var header = document.Columns[columnIndex].Header?.Length ?? 0;
        var longest = header;
        foreach (var row in document.Rows)
        {
            if (columnIndex < row.Count)
            {
                longest = Math.Max(longest, row[columnIndex].Text?.Length ?? 0);
            }
        }

        return longest;
    }

    public static string FilterLine(ReportDocument document) =>
        string.Join("   |   ", document.Filters.Select(filter => $"{filter.Label}: {filter.Value}"));

    public static string MetaLine(ReportDocument document)
    {
        var parts = new List<string>
        {
            $"Generated {document.GeneratedAt.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture)} UTC"
        };

        if (!string.IsNullOrWhiteSpace(document.GeneratedBy))
        {
            parts.Add($"By {document.GeneratedBy}");
        }

        if (!string.IsNullOrWhiteSpace(document.TenantName))
        {
            parts.Add(document.TenantName!);
        }

        parts.Add($"{document.Rows.Count} record{(document.Rows.Count == 1 ? string.Empty : "s")}");
        return string.Join("   |   ", parts);
    }

    public static bool IsNumeric(ReportColumn column) => column.Type != ReportColumnType.Text;
}
