using Microsoft.Extensions.Options;
using MultiTERP.Application.Automation;

namespace MultiTERP.Infrastructure.Automation;

/// <summary>
/// Stores Messenger attachments outside wwwroot so files are only reachable
/// through the authenticated attachment endpoint. Paths are kept relative to
/// the configured storage root and validated to prevent traversal.
/// </summary>
public sealed class LocalFacebookAttachmentStorage : IFacebookAttachmentStorage
{
    private readonly string _root;

    public LocalFacebookAttachmentStorage(IOptions<FacebookMessengerOptions> options)
    {
        var configured = string.IsNullOrWhiteSpace(options.Value.StoragePath)
            ? "App_Data/facebook-attachments"
            : options.Value.StoragePath.Trim();

        _root = Path.GetFullPath(Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(AppContext.BaseDirectory, configured));
    }

    public async Task<string> SaveAsync(
        Guid tenantId,
        Guid messageId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var safeName = SanitizeFileName(fileName);
        var folder = Path.Combine(_root, tenantId.ToString("N"), messageId.ToString("N"));
        Directory.CreateDirectory(folder);

        var fullPath = Path.Combine(folder, safeName);
        await using var stream = new FileStream(
            fullPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true);
        await content.CopyToAsync(stream, cancellationToken);

        return Path.GetRelativePath(_root, fullPath).Replace('\\', '/');
    }

    public Task<Stream?> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            return Task.FromResult<Stream?>(null);
        }

        var relative = storagePath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_root, relative));
        var rootPrefix = _root.EndsWith(Path.DirectorySeparatorChar)
            ? _root
            : _root + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            return Task.CompletedTask;
        }

        var relative = storagePath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_root, relative));
        var rootPrefix = _root.EndsWith(Path.DirectorySeparatorChar)
            ? _root
            : _root + Path.DirectorySeparatorChar;

        if (fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
        {
            try
            {
                File.Delete(fullPath);
            }
            catch (IOException)
            {
                // Best-effort cleanup.
            }
            catch (UnauthorizedAccessException)
            {
                // Best-effort cleanup.
            }
        }

        return Task.CompletedTask;
    }

    private static string SanitizeFileName(string? fileName)
    {
        var name = Path.GetFileName((fileName ?? string.Empty).Trim());
        if (string.IsNullOrWhiteSpace(name))
        {
            return "attachment";
        }

        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        name = name.Trim('.', ' ');
        if (string.IsNullOrWhiteSpace(name))
        {
            return "attachment";
        }

        if (name.Length > 200)
        {
            var extension = Path.GetExtension(name);
            if (extension.Length > 20)
            {
                extension = string.Empty;
            }

            name = name[..(200 - extension.Length)] + extension;
        }

        return name;
    }
}
