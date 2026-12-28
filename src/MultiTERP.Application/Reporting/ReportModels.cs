using System.Globalization;

namespace MultiTERP.Application.Reporting;

public enum ReportColumnType
{
    Text,
    Number,
    Quantity,
    Integer
}

public sealed record ReportColumn(
    string Key,
    string Header,
    ReportColumnType Type = ReportColumnType.Text,
    float Weight = 1f);

public sealed record ReportCell(
    string Text,
    decimal? NumericValue = null);

public sealed record ReportFilter(
    string Label,
    string Value);

public sealed class ReportDocument
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public string? Subtitle { get; init; }
    public string? TenantName { get; init; }
    public string? GeneratedBy { get; init; }
    public DateTime GeneratedAt { get; init; }
    public IReadOnlyList<ReportFilter> Filters { get; init; } = [];
    public IReadOnlyList<ReportColumn> Columns { get; init; } = [];
    public IReadOnlyList<IReadOnlyList<ReportCell>> Rows { get; init; } = [];
}

public sealed record ReportBuildContext(
    Guid? TenantId,
    string? TenantName,
    string? UserName,
    DateTime GeneratedAtUtc);

public sealed record ReportExportResult(
    byte[] Content,
    string ContentType,
    string FileName);

public sealed class ReportQuery
{
    private readonly Dictionary<string, List<string?>> _values;

    public ReportQuery(IEnumerable<KeyValuePair<string, string?>> values)
    {
        _values = new Dictionary<string, List<string?>>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in values)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                continue;
            }

            var key = pair.Key.Trim();
            if (!_values.TryGetValue(key, out var list))
            {
                list = [];
                _values[key] = list;
            }

            list.Add(pair.Value);
        }
    }

    public static ReportQuery From(IEnumerable<KeyValuePair<string, string?>> values) => new(values);

    public string? GetString(string key)
    {
        if (!_values.TryGetValue(key, out var rawValues))
        {
            return null;
        }

        foreach (var raw in rawValues)
        {
            if (!string.IsNullOrWhiteSpace(raw))
            {
                return raw.Trim();
            }
        }

        return null;
    }

    public IReadOnlyList<string> GetStrings(string key)
    {
        if (!_values.TryGetValue(key, out var rawValues))
        {
            return [];
        }

        return rawValues
            .Where(raw => !string.IsNullOrWhiteSpace(raw))
            .SelectMany(raw => raw!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(raw => raw.Length > 0)
            .ToList();
    }

    public int? GetInt(string key) =>
        int.TryParse(GetString(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    public Guid? GetGuid(string key) =>
        Guid.TryParse(GetString(key), out var value) && value != Guid.Empty
            ? value
            : null;

    public Guid[] GetGuids(string key) =>
        GetStrings(key)
            .Select(raw => Guid.TryParse(raw, out var value) && value != Guid.Empty ? value : Guid.Empty)
            .Where(value => value != Guid.Empty)
            .Distinct()
            .ToArray();
}

public static class ReportFormatting
{
    private static readonly string[] MonthNames =
    [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    ];

    public static string MonthName(int month) =>
        month is >= 1 and <= 12 ? MonthNames[month - 1] : month.ToString(CultureInfo.InvariantCulture);

    public static string PayPeriod(int month, int year) =>
        $"{MonthName(month)} {year.ToString(CultureInfo.InvariantCulture)}";

    public static string Date(DateTime? value) =>
        value.HasValue ? value.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) : "-";

    public static string Timestamp(DateTime? value) =>
        value.HasValue ? value.Value.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture) : "-";

    public static string FormatAmount(decimal value) =>
        value.ToString("N2", CultureInfo.InvariantCulture);

    public static string FormatQuantity(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    public static ReportCell Text(string? value) => new(value ?? string.Empty);

    public static ReportCell Amount(decimal value) => new(FormatAmount(value), value);

    public static ReportCell Quantity(decimal value) => new(FormatQuantity(value), value);

    public static ReportCell Integer(int value) =>
        new(value.ToString(CultureInfo.InvariantCulture), value);
}
