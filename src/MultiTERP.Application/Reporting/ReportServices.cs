using System.Text;
using MultiTERP.Application.Common.Exceptions;

namespace MultiTERP.Application.Reporting;

public interface IReportProvider
{
    string Key { get; }
    string PageKey { get; }
    string ModuleKey { get; }
    Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default);
}

public interface IReportProviderRegistry
{
    IReadOnlyList<IReportProvider> All { get; }
    IReportProvider? Find(string? key);
}

public interface IReportDocumentRenderer
{
    string Format { get; }
    string ContentType { get; }
    string FileExtension { get; }
    byte[] Render(ReportDocument document);
}

public interface IReportExportService
{
    IReadOnlyCollection<string> SupportedFormats { get; }
    Task<ReportExportResult> ExportAsync(
        string reportKey,
        string format,
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default);
}

public sealed class ReportProviderRegistry : IReportProviderRegistry
{
    private readonly Dictionary<string, IReportProvider> _providers;

    public ReportProviderRegistry(IEnumerable<IReportProvider> providers)
    {
        _providers = new Dictionary<string, IReportProvider>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in providers)
        {
            if (!string.IsNullOrWhiteSpace(provider.Key))
            {
                _providers[provider.Key] = provider;
            }
        }
    }

    public IReadOnlyList<IReportProvider> All => _providers.Values.ToList();

    public IReportProvider? Find(string? key) =>
        !string.IsNullOrWhiteSpace(key) && _providers.TryGetValue(key.Trim(), out var provider)
            ? provider
            : null;
}

public sealed class ReportExportService : IReportExportService
{
    private readonly IReportProviderRegistry _providers;
    private readonly Dictionary<string, IReportDocumentRenderer> _renderers;

    public ReportExportService(
        IReportProviderRegistry providers,
        IEnumerable<IReportDocumentRenderer> renderers)
    {
        _providers = providers;
        _renderers = new Dictionary<string, IReportDocumentRenderer>(StringComparer.OrdinalIgnoreCase);
        foreach (var renderer in renderers)
        {
            if (!string.IsNullOrWhiteSpace(renderer.Format))
            {
                _renderers[renderer.Format] = renderer;
            }
        }
    }

    public IReadOnlyCollection<string> SupportedFormats => _renderers.Keys.ToList();

    public async Task<ReportExportResult> ExportAsync(
        string reportKey,
        string format,
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var provider = _providers.Find(reportKey)
                       ?? throw new NotFoundException("Report", reportKey);

        if (string.IsNullOrWhiteSpace(format) ||
            !_renderers.TryGetValue(format.Trim(), out var renderer))
        {
            throw new ValidationAppException($"Report format '{format}' is not supported.");
        }

        var document = await provider.BuildAsync(query, context, cancellationToken);
        var content = renderer.Render(document);
        var fileName = BuildFileName(document.Title, renderer.FileExtension, context.GeneratedAtUtc);

        return new ReportExportResult(content, renderer.ContentType, fileName);
    }

    private static string BuildFileName(string title, string extension, DateTime generatedAtUtc)
    {
        var builder = new StringBuilder();
        foreach (var character in title)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (character is ' ' or '-' or '_' or '&')
            {
                builder.Append('-');
            }
        }

        var stem = builder.ToString().Trim('-');
        while (stem.Contains("--", StringComparison.Ordinal))
        {
            stem = stem.Replace("--", "-", StringComparison.Ordinal);
        }

        if (string.IsNullOrWhiteSpace(stem))
        {
            stem = "Report";
        }

        return $"{stem}_{generatedAtUtc:yyyyMMdd_HHmm}.{extension}";
    }
}
