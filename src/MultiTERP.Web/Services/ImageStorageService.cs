namespace MultiTERP.Web.Services;

public interface IImageStorageService
{
    string? Validate(IFormFile? file);
    Task<string?> SaveAsync(IFormFile? file, string folder, CancellationToken cancellationToken = default);
    void Delete(string? webPath, string folder);
}

/// <summary>
/// Stores uploaded entity images under wwwroot/image/{folder} and returns the
/// relative web path (for example /image/user/abc.png) that is persisted on the entity.
/// </summary>
public sealed class ImageStorageService : IImageStorageService
{
    public const long MaxImageBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp"
    };

    private readonly IWebHostEnvironment _environment;

    public ImageStorageService(IWebHostEnvironment environment)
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
            return "The selected image is empty.";
        }

        if (file.Length > MaxImageBytes)
        {
            return "The image must be 5 MB or smaller.";
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return "Upload a PNG, JPG, GIF or WEBP image.";
        }

        return null;
    }

    public async Task<string?> SaveAsync(
        IFormFile? file,
        string folder,
        CancellationToken cancellationToken = default)
    {
        if (file is null)
        {
            return null;
        }

        if (!IsAllowedFolder(folder))
        {
            throw new InvalidOperationException($"Unsupported image folder '{folder}'.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(GetWebRootPath(), "image", folder);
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

        return $"/image/{folder}/{fileName}";
    }

    public void Delete(string? webPath, string folder)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !IsAllowedFolder(folder))
        {
            return;
        }

        var normalized = webPath.Replace('\\', '/');
        var prefix = $"/image/{folder}/";
        if (!normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(normalized);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        var fullPath = Path.Combine(GetWebRootPath(), "image", folder, fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private string GetWebRootPath() =>
        !string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? _environment.WebRootPath
            : Path.Combine(_environment.ContentRootPath, "wwwroot");

    private static bool IsAllowedFolder(string folder) =>
        string.Equals(folder, "user", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(folder, "tenant", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(folder, "employee", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(folder, "nominee", StringComparison.OrdinalIgnoreCase);
}
