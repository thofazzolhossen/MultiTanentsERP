using System.Text.RegularExpressions;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Application.Automation;

public static partial class FacebookAttachmentHelpers
{
    private static readonly Dictionary<string, string> ExtensionContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".gif"] = "image/gif",
            [".webp"] = "image/webp",
            [".bmp"] = "image/bmp",
            [".svg"] = "image/svg+xml",
            [".mp4"] = "video/mp4",
            [".mov"] = "video/quicktime",
            [".webm"] = "video/webm",
            [".mp3"] = "audio/mpeg",
            [".wav"] = "audio/wav",
            [".ogg"] = "audio/ogg",
            [".m4a"] = "audio/mp4",
            [".aac"] = "audio/aac",
            [".pdf"] = "application/pdf",
            [".txt"] = "text/plain",
            [".csv"] = "text/csv",
            [".zip"] = "application/zip",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".ppt"] = "application/vnd.ms-powerpoint",
            [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation"
        };

    private static readonly HashSet<string> InlineBlockedContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "image/svg+xml",
            "text/html",
            "application/xhtml+xml",
            "text/javascript",
            "application/javascript"
        };

    public static string SanitizeFileName(string? fileName, string fallback = "attachment")
    {
        var name = Path.GetFileName((fileName ?? string.Empty).Trim());
        if (string.IsNullOrWhiteSpace(name))
        {
            return fallback;
        }

        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        name = name.Trim('.', ' ');
        if (string.IsNullOrWhiteSpace(name))
        {
            return fallback;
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

    public static string ResolveContentType(string? fileName, string? provided)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (!string.IsNullOrEmpty(extension) &&
            ExtensionContentTypes.TryGetValue(extension, out var mapped))
        {
            return mapped;
        }

        var candidate = (provided ?? string.Empty).Trim().ToLowerInvariant();
        if (candidate.Length <= 128 &&
            ContentTypePattern().IsMatch(candidate) &&
            !InlineBlockedContentTypes.Contains(candidate))
        {
            return candidate;
        }

        return "application/octet-stream";
    }

    public static string ResolveAttachmentType(string? contentType, string? fileName)
    {
        var type = ResolveContentType(fileName, contentType);
        if (type.StartsWith("image/", StringComparison.OrdinalIgnoreCase) && IsInlineSafe(type))
        {
            return FacebookMessageTypes.Image;
        }

        if (type.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
        {
            return FacebookMessageTypes.Video;
        }

        if (type.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
        {
            return FacebookMessageTypes.Audio;
        }

        return FacebookMessageTypes.File;
    }

    public static bool IsInlineSafe(string? contentType)
    {
        var candidate = (contentType ?? string.Empty).Trim().ToLowerInvariant();
        if (candidate.Length == 0 || InlineBlockedContentTypes.Contains(candidate))
        {
            return false;
        }

        return candidate.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ||
               candidate.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ||
               candidate.StartsWith("audio/", StringComparison.OrdinalIgnoreCase);
    }

    public static string BuildPreview(string? text, string messageType, string? fileName)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length > 0)
        {
            var singleLine = trimmed.Replace("\r", " ").Replace("\n", " ").Trim();
            return singleLine.Length > 240 ? singleLine[..240] : singleLine;
        }

        return messageType switch
        {
            FacebookMessageTypes.Image => "Photo",
            FacebookMessageTypes.Video => "Video",
            FacebookMessageTypes.Audio => "Audio",
            FacebookMessageTypes.File => string.IsNullOrWhiteSpace(fileName)
                ? "Attachment"
                : $"Attachment: {fileName}",
            _ => "Message"
        };
    }

    public static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    public static string GuessFileNameFromUrl(string? url, string messageType)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            var name = Path.GetFileName(Uri.UnescapeDataString(uri.AbsolutePath));
            if (!string.IsNullOrWhiteSpace(name))
            {
                return SanitizeFileName(name);
            }
        }

        return messageType switch
        {
            FacebookMessageTypes.Image => "image.jpg",
            FacebookMessageTypes.Video => "video.mp4",
            FacebookMessageTypes.Audio => "audio.mp3",
            _ => "attachment"
        };
    }

    [GeneratedRegex("^[a-z0-9.+-]+/[a-z0-9.+-]+$", RegexOptions.Compiled)]
    private static partial Regex ContentTypePattern();
}
