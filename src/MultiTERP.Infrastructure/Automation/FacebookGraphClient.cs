using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MultiTERP.Application.Automation;

namespace MultiTERP.Infrastructure.Automation;

/// <summary>
/// Minimal Graph API client for Messenger send, attachment upload/download and
/// profile lookups. Network failures are returned as failed results instead of
/// leaking transport exceptions into the UI or webhook pipeline.
/// </summary>
public sealed class FacebookGraphClient : IFacebookGraphClient
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(3),
        AutomaticDecompression = DecompressionMethods.All
    })
    {
        Timeout = TimeSpan.FromSeconds(45)
    };

    private readonly FacebookMessengerOptions _options;

    public FacebookGraphClient(IOptions<FacebookMessengerOptions> options)
    {
        _options = options.Value;
    }

    private string GraphBaseUrl
    {
        get
        {
            var version = string.IsNullOrWhiteSpace(_options.ApiVersion)
                ? "v21.0"
                : _options.ApiVersion.Trim();
            return $"https://graph.facebook.com/{Uri.EscapeDataString(version)}";
        }
    }

    public async Task<FacebookGraphSendResult> SendTextAsync(
        string pageAccessToken,
        string pageId,
        string recipientId,
        string text,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            recipient = new { id = recipientId },
            messaging_type = "RESPONSE",
            message = new { text }
        };

        var url = $"{GraphBaseUrl}/{Uri.EscapeDataString(pageId)}/messages" +
                  $"?access_token={Uri.EscapeDataString(pageAccessToken)}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        return await SendMessageRequestAsync(request, cancellationToken);
    }

    public async Task<FacebookGraphSendResult> SendAttachmentAsync(
        string pageAccessToken,
        string pageId,
        string recipientId,
        Stream content,
        string fileName,
        string contentType,
        string attachmentType,
        CancellationToken cancellationToken = default)
    {
        var uploadUrl = $"{GraphBaseUrl}/{Uri.EscapeDataString(pageId)}/message_attachments" +
                        $"?access_token={Uri.EscapeDataString(pageAccessToken)}";

        string? attachmentId;
        try
        {
            if (content.CanSeek)
            {
                content.Position = 0;
            }

            using var form = new MultipartFormDataContent();
            var fileContent = new StreamContent(content);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(SafeMediaType(contentType));
            form.Add(fileContent, "filedata", fileName);

            using var uploadRequest = new HttpRequestMessage(HttpMethod.Post, uploadUrl)
            {
                Content = form
            };

            using var uploadResponse = await Http.SendAsync(uploadRequest, cancellationToken);
            var uploadBody = await uploadResponse.Content.ReadAsStringAsync(cancellationToken);

            if (!uploadResponse.IsSuccessStatusCode)
            {
                return new FacebookGraphSendResult(false, null, ParseErrorMessage(uploadBody) ?? "Attachment upload failed.");
            }

            using var uploadJson = ParseJson(uploadBody);
            attachmentId = uploadJson is null ? null : ReadString(uploadJson.RootElement, "attachment_id");
            if (string.IsNullOrWhiteSpace(attachmentId))
            {
                return new FacebookGraphSendResult(false, null, ParseErrorMessage(uploadBody) ?? "Facebook did not return an attachment id.");
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return new FacebookGraphSendResult(false, null, ex.Message);
        }

        var payload = new
        {
            recipient = new { id = recipientId },
            messaging_type = "RESPONSE",
            message = new
            {
                attachment = new
                {
                    type = string.IsNullOrWhiteSpace(attachmentType) ? "file" : attachmentType,
                    payload = new { attachment_id = attachmentId }
                }
            }
        };

        var url = $"{GraphBaseUrl}/{Uri.EscapeDataString(pageId)}/messages" +
                  $"?access_token={Uri.EscapeDataString(pageAccessToken)}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        return await SendMessageRequestAsync(request, cancellationToken);
    }

    public async Task<FacebookGraphAttachmentDownload?> DownloadAttachmentAsync(
        string url,
        string? pageAccessToken,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        try
        {
            using var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var buffer = new MemoryStream();
            var chunk = new byte[81920];
            long total = 0;
            int read;

            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                total += read;
                if (total > _options.MaxAttachmentBytes)
                {
                    await buffer.DisposeAsync();
                    return null;
                }

                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }

            if (total == 0)
            {
                await buffer.DisposeAsync();
                return null;
            }

            buffer.Position = 0;
            return new FacebookGraphAttachmentDownload(
                buffer,
                response.Content.Headers.ContentType?.MediaType,
                total);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public async Task<FacebookUserProfile?> GetUserProfileAsync(
        string userId,
        string pageAccessToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pageAccessToken))
        {
            return null;
        }

        var url = $"{GraphBaseUrl}/{Uri.EscapeDataString(userId)}" +
                  $"?fields=first_name,last_name,name,profile_pic" +
                  $"&access_token={Uri.EscapeDataString(pageAccessToken)}";

        try
        {
            using var response = await Http.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var json = ParseJson(body);
            if (json is null || json.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var name = ReadString(json.RootElement, "name");
            if (string.IsNullOrWhiteSpace(name))
            {
                var first = ReadString(json.RootElement, "first_name");
                var last = ReadString(json.RootElement, "last_name");
                name = string.Join(" ", new[] { first, last }.Where(x => !string.IsNullOrWhiteSpace(x)));
            }

            var picture = ReadString(json.RootElement, "profile_pic");
            if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(picture))
            {
                return null;
            }

            return new FacebookUserProfile(
                string.IsNullOrWhiteSpace(name) ? null : name.Trim(),
                string.IsNullOrWhiteSpace(picture) ? null : picture.Trim());
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static async Task<FacebookGraphSendResult> SendMessageRequestAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await Http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new FacebookGraphSendResult(
                    false,
                    null,
                    ParseErrorMessage(body) ?? $"Facebook returned {(int)response.StatusCode}.");
            }

            using var json = ParseJson(body);
            var messageId = json is null ? null : ReadString(json.RootElement, "message_id");
            return new FacebookGraphSendResult(true, messageId, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return new FacebookGraphSendResult(false, null, ex.Message);
        }
    }

    private static JsonDocument? ParseJson(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ParseErrorMessage(string body)
    {
        using var json = ParseJson(body);
        if (json is null || json.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (json.RootElement.TryGetProperty("error", out var error) &&
            error.ValueKind == JsonValueKind.Object)
        {
            return ReadString(error, "message");
        }

        return null;
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(propertyName, out var value) &&
            value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        return null;
    }

    private static string SafeMediaType(string? contentType)
    {
        if (!string.IsNullOrWhiteSpace(contentType) &&
            MediaTypeHeaderValue.TryParse(contentType.Trim(), out var parsed) &&
            !string.IsNullOrWhiteSpace(parsed.MediaType))
        {
            return parsed.MediaType;
        }

        return "application/octet-stream";
    }
}
