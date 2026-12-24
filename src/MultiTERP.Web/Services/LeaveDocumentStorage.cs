namespace MultiTERP.Web.Services;

public interface ILeaveDocumentStorage
{
    string? Validate(IFormFile? file);
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);
    void Delete(string? webPath);
    string? GetPhysicalPath(string? webPath);
}

/// <summary>
/// Stores leave supporting documents under wwwroot/uploads/leave and returns the
/// relative web path persisted on the leave application.
/// </summary>
public sealed class LeaveDocumentStorage : ILeaveDocumentStorage
{
    public const long MaxFileBytes = 10 * 1024 * 1024;
    private const string RelativeFolder = "uploads/leave";
    private const string WebPrefix = "/uploads/leave/";

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".txt", ".csv", ".png", ".jpg", ".jpeg"
    };

    private readonly IWebHostEnvironment _environment;

    public LeaveDocumentStorage(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public string? Validate(IFormFile? file)
    {
        if (file is null)
        {
            return null;
        }

        if (file.Length == 0)
        {
            return "The selected supporting document is empty.";
        }

        if (file.Length > MaxFileBytes)
        {
            return "The supporting document must be 10 MB or smaller.";
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return "Upload a PDF, Office document, text/CSV or image file as the supporting document.";
        }

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(GetWebRootPath(), "uploads", "leave");
        Directory.CreateDirectory(directory);

        var fullPath = Path.Combine(directory, fileName);
        await using var stream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await file.CopyToAsync(stream, cancellationToken);

        return WebPrefix + fileName;
    }

    public void Delete(string? webPath)
    {
        var fullPath = GetPhysicalPath(webPath);
        if (fullPath is not null && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    public string? GetPhysicalPath(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath))
        {
            return null;
        }

        var normalized = webPath.Replace('\\', '/');
        if (!normalized.StartsWith(WebPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var fileName = Path.GetFileName(normalized);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var fullPath = Path.Combine(GetWebRootPath(), "uploads", "leave", fileName);
        return File.Exists(fullPath) ? fullPath : null;
    }

    private string GetWebRootPath() =>
        !string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? _environment.WebRootPath
            : Path.Combine(_environment.ContentRootPath, "wwwroot");
}
