using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Automation.Entities;

namespace MultiTERP.Application.Automation;

public sealed class FacebookMessengerIngestService : IFacebookMessengerIngestService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IFacebookGraphClient _graph;
    private readonly IFacebookAttachmentStorage _storage;
    private readonly FacebookMessengerOptions _options;

    public FacebookMessengerIngestService(
        IApplicationDbContext db,
        IDateTimeProvider clock,
        IFacebookGraphClient graph,
        IFacebookAttachmentStorage storage,
        IOptions<FacebookMessengerOptions> options)
    {
        _db = db;
        _clock = clock;
        _graph = graph;
        _storage = storage;
        _options = options.Value;
    }

    public async Task<bool> VerifyWebhookAsync(
        string? mode,
        string? verifyToken,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(mode, "subscribe", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(verifyToken))
        {
            return false;
        }

        var configured = _options.WebhookVerifyToken?.Trim();
        if (!string.IsNullOrWhiteSpace(configured) &&
            string.Equals(configured, verifyToken, StringComparison.Ordinal))
        {
            return true;
        }

        return await _db.AutomationFacebookConnections
            .IgnoreQueryFilters()
            .AnyAsync(
                x => !x.IsDeleted && x.IsEnabled && x.WebhookVerifyToken == verifyToken,
                cancellationToken);
    }

    public async Task<FacebookWebhookIngestResult> IngestAsync(
        string rawBody,
        string? signatureHeader,
        CancellationToken cancellationToken = default)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(rawBody);
        }
        catch (JsonException)
        {
            return new FacebookWebhookIngestResult(0, 0, 0, false);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("object", out var objectElement) ||
                !string.Equals(objectElement.GetString(), "page", StringComparison.OrdinalIgnoreCase) ||
                !root.TryGetProperty("entry", out var entries) ||
                entries.ValueKind != JsonValueKind.Array)
            {
                return new FacebookWebhookIngestResult(0, 0, 0, false);
            }

            var now = _clock.UtcNow;
            var pagesMatched = 0;
            var messagesStored = 0;
            var messagesSkipped = 0;
            var signatureRejected = false;
            var changed = false;
            var connectionCache = new Dictionary<string, AutomationFacebookConnection?>(StringComparer.Ordinal);
            var signatureCache = new Dictionary<Guid, bool>();
            var conversationCache = new Dictionary<(Guid ConnectionId, string ParticipantId), AutomationFacebookConversation>();
            var processedMids = new HashSet<string>(StringComparer.Ordinal);

            foreach (var entry in entries.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var pageId = GetString(entry, "id")?.Trim();
                if (string.IsNullOrWhiteSpace(pageId))
                {
                    continue;
                }

                if (!connectionCache.TryGetValue(pageId, out var connection))
                {
                    connection = await _db.AutomationFacebookConnections
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(
                            x => !x.IsDeleted && x.PageId == pageId,
                            cancellationToken);
                    connectionCache[pageId] = connection;
                }

                if (connection is null)
                {
                    continue;
                }

                pagesMatched++;

                if (!connection.IsEnabled || connection.TenantId is not Guid tenantId)
                {
                    continue;
                }

                var secret = !string.IsNullOrWhiteSpace(connection.AppSecret)
                    ? connection.AppSecret!.Trim()
                    : _options.AppSecret?.Trim();

                if (!string.IsNullOrWhiteSpace(secret))
                {
                    if (!signatureCache.TryGetValue(connection.Id, out var signatureValid))
                    {
                        signatureValid = FacebookWebhookSignature.IsValid(secret, rawBody, signatureHeader);
                        signatureCache[connection.Id] = signatureValid;
                    }

                    if (!signatureValid)
                    {
                        signatureRejected = true;
                        continue;
                    }
                }

                connection.LastWebhookAtUtc = now;
                changed = true;

                if (!entry.TryGetProperty("messaging", out var messaging) ||
                    messaging.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var item in messaging.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    if (item.TryGetProperty("message", out var messageElement) &&
                        messageElement.ValueKind == JsonValueKind.Object)
                    {
                        var stored = await IngestMessageEventAsync(
                            connection,
                            tenantId,
                            item,
                            messageElement,
                            now,
                            conversationCache,
                            processedMids,
                            cancellationToken);

                        if (stored.Stored)
                        {
                            messagesStored++;
                            changed = true;
                        }
                        else if (stored.Skipped)
                        {
                            messagesSkipped++;
                        }

                        continue;
                    }

                    if (item.TryGetProperty("postback", out var postback) &&
                        postback.ValueKind == JsonValueKind.Object)
                    {
                        var stored = await IngestPostbackEventAsync(
                            connection,
                            tenantId,
                            item,
                            postback,
                            now,
                            conversationCache,
                            processedMids,
                            cancellationToken);

                        if (stored.Stored)
                        {
                            messagesStored++;
                            changed = true;
                        }
                        else if (stored.Skipped)
                        {
                            messagesSkipped++;
                        }

                        continue;
                    }

                    if (item.TryGetProperty("read", out var read) &&
                        read.ValueKind == JsonValueKind.Object)
                    {
                        messagesSkipped++;
                        if (await ApplyReceiptAsync(connection, item, read, isRead: true, now, conversationCache, cancellationToken))
                        {
                            changed = true;
                        }

                        continue;
                    }

                    if (item.TryGetProperty("delivery", out var delivery) &&
                        delivery.ValueKind == JsonValueKind.Object)
                    {
                        messagesSkipped++;
                        if (await ApplyReceiptAsync(connection, item, delivery, isRead: false, now, conversationCache, cancellationToken))
                        {
                            changed = true;
                        }
                    }
                }
            }

            if (changed)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }

            return new FacebookWebhookIngestResult(
                pagesMatched,
                messagesStored,
                messagesSkipped,
                signatureRejected);
        }
    }

    private async Task<(bool Stored, bool Skipped)> IngestMessageEventAsync(
        AutomationFacebookConnection connection,
        Guid tenantId,
        JsonElement item,
        JsonElement messageElement,
        DateTime now,
        Dictionary<(Guid ConnectionId, string ParticipantId), AutomationFacebookConversation> conversationCache,
        HashSet<string> processedMids,
        CancellationToken cancellationToken)
    {
        var isEcho = messageElement.TryGetProperty("is_echo", out var echoElement) &&
                     echoElement.ValueKind == JsonValueKind.True;
        var senderId = GetNestedString(item, "sender", "id")?.Trim() ?? string.Empty;
        var recipientId = GetNestedString(item, "recipient", "id")?.Trim() ?? string.Empty;

        var direction = isEcho || string.Equals(senderId, connection.PageId, StringComparison.Ordinal)
            ? FacebookMessageDirections.Outbound
            : FacebookMessageDirections.Inbound;

        var participantId = direction == FacebookMessageDirections.Inbound ? senderId : recipientId;
        if (string.IsNullOrWhiteSpace(participantId) ||
            string.Equals(participantId, connection.PageId, StringComparison.Ordinal))
        {
            return (false, true);
        }

        var mid = GetString(messageElement, "mid")?.Trim();
        if (string.IsNullOrWhiteSpace(mid))
        {
            mid = $"local-{Guid.NewGuid():N}";
        }

        if (HasProcessed(processedMids, mid) || await MessageExistsAsync(connection.Id, mid, cancellationToken))
        {
            return (false, true);
        }

        if (messageElement.TryGetProperty("is_deleted", out var deletedElement) &&
            deletedElement.ValueKind == JsonValueKind.True)
        {
            return (false, true);
        }

        var text = GetString(messageElement, "text")?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            text = null;
        }

        var attachments = ParseAttachments(messageElement);

        if (attachments.Count == 0 && text is null)
        {
            // Quick-reply/read receipts inside a message envelope without content
            // are not displayable conversation messages.
            return (false, true);
        }

        var messageAt = ResolveMessageTime(item, messageElement, now);
        var conversation = await GetOrCreateConversationAsync(
            connection,
            tenantId,
            participantId,
            now,
            conversationCache,
            cancellationToken);

        var storedAny = false;
        var attachmentIndex = 0;

        foreach (var attachment in attachments)
        {
            var fileName = ResolveAttachmentName(attachment);
            var contentType = FacebookAttachmentHelpers.ResolveContentType(fileName, attachment.DetectedContentType);
            var attachmentType = ResolveAttachmentType(attachment.Type, fileName, contentType);
            var externalId = attachments.Count == 1
                ? mid
                : $"{mid}#a{attachmentIndex}";

            if (HasProcessed(processedMids, externalId) ||
                await MessageExistsAsync(connection.Id, externalId, cancellationToken))
            {
                attachmentIndex++;
                continue;
            }

            var entity = new AutomationFacebookMessage
            {
                TenantId = tenantId,
                ConversationId = conversation.Id,
                ConnectionId = connection.Id,
                Direction = direction,
                MessageType = attachmentType,
                Text = attachmentIndex == 0 ? text : null,
                ExternalMessageId = externalId,
                SenderId = senderId,
                AttachmentRemoteUrl = TrimTo(attachment.Url, 2048),
                AttachmentFileName = fileName,
                AttachmentContentType = contentType,
                Status = direction == FacebookMessageDirections.Outbound
                    ? FacebookMessageStatus.Sent
                    : FacebookMessageStatus.Received,
                MessageAtUtc = messageAt,
                CreationTime = now,
                CreatorId = connection.CreatorId
            };

            await TryStoreRemoteAttachmentAsync(
                entity,
                tenantId,
                fileName,
                attachment.Url,
                connection.PageAccessToken,
                cancellationToken);

            _db.AutomationFacebookMessages.Add(entity);
            processedMids.Add(externalId);
            storedAny = true;
            attachmentIndex++;

            ApplyConversationUpdate(
                conversation,
                direction,
                firstText: entity.Text,
                messageType: entity.MessageType,
                fileName: entity.AttachmentFileName,
                messageAt: messageAt,
                now: now);

            if (direction == FacebookMessageDirections.Inbound)
            {
                connection.TotalMessagesReceived++;
            }
            else
            {
                connection.TotalMessagesSent++;
            }
        }

        if (attachments.Count == 0 && text is not null)
        {
            if (HasProcessed(processedMids, mid) ||
                await MessageExistsAsync(connection.Id, mid, cancellationToken))
            {
                return (false, true);
            }

            var entity = new AutomationFacebookMessage
            {
                TenantId = tenantId,
                ConversationId = conversation.Id,
                ConnectionId = connection.Id,
                Direction = direction,
                MessageType = FacebookMessageTypes.Text,
                Text = text,
                ExternalMessageId = mid,
                SenderId = senderId,
                Status = direction == FacebookMessageDirections.Outbound
                    ? FacebookMessageStatus.Sent
                    : FacebookMessageStatus.Received,
                MessageAtUtc = messageAt,
                CreationTime = now,
                CreatorId = connection.CreatorId
            };

            _db.AutomationFacebookMessages.Add(entity);
            processedMids.Add(mid);
            storedAny = true;

            ApplyConversationUpdate(
                conversation,
                direction,
                entity.Text,
                entity.MessageType,
                null,
                messageAt,
                now);

            if (direction == FacebookMessageDirections.Inbound)
            {
                connection.TotalMessagesReceived++;
            }
            else
            {
                connection.TotalMessagesSent++;
            }
        }

        if (storedAny && direction == FacebookMessageDirections.Inbound)
        {
            conversation.UnreadCount++;
        }

        return (storedAny, !storedAny);
    }

    private async Task<(bool Stored, bool Skipped)> IngestPostbackEventAsync(
        AutomationFacebookConnection connection,
        Guid tenantId,
        JsonElement item,
        JsonElement postback,
        DateTime now,
        Dictionary<(Guid ConnectionId, string ParticipantId), AutomationFacebookConversation> conversationCache,
        HashSet<string> processedMids,
        CancellationToken cancellationToken)
    {
        var senderId = GetNestedString(item, "sender", "id")?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(senderId) ||
            string.Equals(senderId, connection.PageId, StringComparison.Ordinal))
        {
            return (false, true);
        }

        var title = GetString(postback, "title")?.Trim();
        var payload = GetString(postback, "payload")?.Trim();
        var text = !string.IsNullOrWhiteSpace(title)
            ? title!
            : !string.IsNullOrWhiteSpace(payload) ? payload! : "Postback";

        var timestamp = ParseTimestamp(item);
        var mid = GetString(postback, "mid")?.Trim();
        if (string.IsNullOrWhiteSpace(mid))
        {
            var seed = $"{senderId}|{timestamp}|{payload}";
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
            mid = "pb-" + Convert.ToHexString(hash).ToLowerInvariant();
        }

        if (HasProcessed(processedMids, mid) || await MessageExistsAsync(connection.Id, mid, cancellationToken))
        {
            return (false, true);
        }

        var messageAt = timestamp.HasValue
            ? DateTimeOffset.FromUnixTimeMilliseconds(timestamp.Value).UtcDateTime
            : now;

        var conversation = await GetOrCreateConversationAsync(
            connection,
            tenantId,
            senderId,
            now,
            conversationCache,
            cancellationToken);

        var entity = new AutomationFacebookMessage
        {
            TenantId = tenantId,
            ConversationId = conversation.Id,
            ConnectionId = connection.Id,
            Direction = FacebookMessageDirections.Inbound,
            MessageType = FacebookMessageTypes.Text,
            Text = text,
            ExternalMessageId = mid,
            SenderId = senderId,
            Status = FacebookMessageStatus.Received,
            MessageAtUtc = messageAt,
            CreationTime = now,
            CreatorId = connection.CreatorId
        };

        _db.AutomationFacebookMessages.Add(entity);
        processedMids.Add(mid);

        ApplyConversationUpdate(
            conversation,
            FacebookMessageDirections.Inbound,
            text,
            FacebookMessageTypes.Text,
            null,
            messageAt,
            now);
        conversation.UnreadCount++;
        connection.TotalMessagesReceived++;

        return (true, false);
    }

    private async Task<bool> ApplyReceiptAsync(
        AutomationFacebookConnection connection,
        JsonElement item,
        JsonElement receipt,
        bool isRead,
        DateTime now,
        Dictionary<(Guid ConnectionId, string ParticipantId), AutomationFacebookConversation> conversationCache,
        CancellationToken cancellationToken)
    {
        var senderId = GetNestedString(item, "sender", "id")?.Trim() ?? string.Empty;
        var recipientId = GetNestedString(item, "recipient", "id")?.Trim() ?? string.Empty;

        // Read and delivery receipts put the Messenger user in sender and the
        // Page in recipient; fall back to recipient if Meta swaps them.
        var participantId = senderId;
        if (string.IsNullOrWhiteSpace(participantId) ||
            string.Equals(participantId, connection.PageId, StringComparison.Ordinal))
        {
            participantId = string.Equals(recipientId, connection.PageId, StringComparison.Ordinal)
                ? string.Empty
                : recipientId;
        }

        if (string.IsNullOrWhiteSpace(participantId))
        {
            return false;
        }

        var key = (connection.Id, participantId);
        if (!conversationCache.TryGetValue(key, out var conversation))
        {
            conversation = await _db.AutomationFacebookConversations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x => !x.IsDeleted && x.ConnectionId == connection.Id && x.ParticipantId == participantId,
                    cancellationToken);

            if (conversation is null)
            {
                return false;
            }

            conversationCache[key] = conversation;
        }

        var watermark = receipt.TryGetProperty("watermark", out var watermarkElement) &&
                        watermarkElement.ValueKind == JsonValueKind.Number &&
                        watermarkElement.TryGetInt64(out var watermarkValue)
            ? watermarkValue
            : (long?)null;

        DateTime? watermarkTime = watermark.HasValue
            ? DateTimeOffset.FromUnixTimeMilliseconds(watermark.Value).UtcDateTime
            : null;

        var targetStatus = isRead ? FacebookMessageStatus.Read : FacebookMessageStatus.Delivered;
        var messagesQuery = _db.AutomationFacebookMessages
            .IgnoreQueryFilters()
            .Where(x => !x.IsDeleted &&
                        x.ConnectionId == connection.Id &&
                        x.ConversationId == conversation.Id &&
                        x.Direction == FacebookMessageDirections.Outbound &&
                        x.Status != FacebookMessageStatus.Failed &&
                        x.Status != targetStatus);

        if (watermarkTime is DateTime limit)
        {
            messagesQuery = messagesQuery.Where(x => x.MessageAtUtc <= limit);
        }

        var messages = await messagesQuery.ToListAsync(cancellationToken);
        if (messages.Count == 0)
        {
            return false;
        }

        foreach (var message in messages)
        {
            message.Status = targetStatus;
            message.LastModificationTime = now;
        }

        return true;
    }

    private async Task<AutomationFacebookConversation> GetOrCreateConversationAsync(
        AutomationFacebookConnection connection,
        Guid tenantId,
        string participantId,
        DateTime now,
        Dictionary<(Guid ConnectionId, string ParticipantId), AutomationFacebookConversation> conversationCache,
        CancellationToken cancellationToken)
    {
        var key = (connection.Id, participantId);
        if (conversationCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var conversation = await _db.AutomationFacebookConversations
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => !x.IsDeleted && x.ConnectionId == connection.Id && x.ParticipantId == participantId,
                cancellationToken);

        if (conversation is null)
        {
            conversation = new AutomationFacebookConversation
            {
                TenantId = tenantId,
                ConnectionId = connection.Id,
                ParticipantId = participantId,
                ParticipantName = "Messenger user",
                CreationTime = now,
                CreatorId = connection.CreatorId
            };

            _db.AutomationFacebookConversations.Add(conversation);

            if (!string.IsNullOrWhiteSpace(connection.PageAccessToken))
            {
                try
                {
                    var profile = await _graph.GetUserProfileAsync(
                        participantId,
                        connection.PageAccessToken,
                        cancellationToken);

                    if (!string.IsNullOrWhiteSpace(profile?.Name))
                    {
                        conversation.ParticipantName = FacebookAttachmentHelpers.Truncate(
                            profile!.Name!.Trim(),
                            256)!;
                    }

                    if (!string.IsNullOrWhiteSpace(profile?.ProfilePictureUrl))
                    {
                        conversation.ParticipantPictureUrl = FacebookAttachmentHelpers.Truncate(
                            profile!.ProfilePictureUrl!.Trim(),
                            1024);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Profile enrichment is best-effort; keep the generic name.
                }
            }
        }

        conversationCache[key] = conversation;
        return conversation;
    }

    private async Task TryStoreRemoteAttachmentAsync(
        AutomationFacebookMessage entity,
        Guid tenantId,
        string fileName,
        string? url,
        string? pageAccessToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return;
        }

        FacebookGraphAttachmentDownload? download = null;
        try
        {
            download = await _graph.DownloadAttachmentAsync(url, pageAccessToken, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            download = null;
        }

        if (download is null)
        {
            return;
        }

        await using (download.Content)
        {
            try
            {
                if (download.Length <= 0 || download.Length > _options.MaxAttachmentBytes)
                {
                    return;
                }

                entity.AttachmentSizeBytes = download.Length;
                if (!string.IsNullOrWhiteSpace(download.ContentType))
                {
                    entity.AttachmentContentType = FacebookAttachmentHelpers.ResolveContentType(
                        fileName,
                        download.ContentType);
                }

                entity.AttachmentStoragePath = await _storage.SaveAsync(
                    tenantId,
                    entity.Id,
                    fileName,
                    download.Content,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                entity.AttachmentStoragePath = null;
            }
        }
    }

    private static void ApplyConversationUpdate(
        AutomationFacebookConversation conversation,
        string direction,
        string? firstText,
        string messageType,
        string? fileName,
        DateTime messageAt,
        DateTime now)
    {
        if (conversation.LastMessageAtUtc is null || messageAt >= conversation.LastMessageAtUtc.Value)
        {
            conversation.LastMessageAtUtc = messageAt;
            conversation.LastMessagePreview = FacebookAttachmentHelpers.BuildPreview(
                firstText,
                messageType,
                fileName);
            conversation.LastMessageDirection = direction;
        }

        conversation.LastModificationTime = now;
    }

    private async Task<bool> MessageExistsAsync(
        Guid connectionId,
        string externalMessageId,
        CancellationToken cancellationToken)
    {
        return await _db.AutomationFacebookMessages
            .IgnoreQueryFilters()
            .AnyAsync(
                x => x.ConnectionId == connectionId &&
                     (x.ExternalMessageId == externalMessageId ||
                      x.ExternalMessageId.StartsWith(externalMessageId + "#a")),
                cancellationToken);
    }

    private static bool HasProcessed(HashSet<string> processedMids, string externalMessageId)
    {
        if (processedMids.Contains(externalMessageId))
        {
            return true;
        }

        return processedMids.Any(x => x.StartsWith(externalMessageId + "#a", StringComparison.Ordinal));
    }

    private static List<ParsedAttachment> ParseAttachments(JsonElement messageElement)
    {
        var result = new List<ParsedAttachment>();
        if (!messageElement.TryGetProperty("attachments", out var attachments) ||
            attachments.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var attachment in attachments.EnumerateArray())
        {
            if (attachment.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var type = GetString(attachment, "type")?.Trim().ToLowerInvariant() ?? string.Empty;
            string? url = null;
            string? title = null;
            string? detectedContentType = null;

            if (attachment.TryGetProperty("payload", out var payload) &&
                payload.ValueKind == JsonValueKind.Object)
            {
                url = GetString(payload, "url");
                title = GetString(payload, "title") ?? GetString(payload, "name");
                detectedContentType = GetString(payload, "content_type");
            }

            title ??= GetString(attachment, "title");
            result.Add(new ParsedAttachment(type, url, title, detectedContentType));
        }

        return result;
    }

    private static string ResolveAttachmentName(ParsedAttachment attachment)
    {
        if (!string.IsNullOrWhiteSpace(attachment.Title))
        {
            return FacebookAttachmentHelpers.SanitizeFileName(attachment.Title);
        }

        var type = attachment.Type switch
        {
            "image" or "photo" => FacebookMessageTypes.Image,
            "video" => FacebookMessageTypes.Video,
            "audio" => FacebookMessageTypes.Audio,
            _ => FacebookMessageTypes.File
        };

        return FacebookAttachmentHelpers.GuessFileNameFromUrl(attachment.Url, type);
    }

    private static string ResolveAttachmentType(string rawType, string fileName, string contentType)
    {
        if (rawType is "image" or "photo" or "sticker")
        {
            return FacebookMessageTypes.Image;
        }

        if (rawType == "video")
        {
            return FacebookMessageTypes.Video;
        }

        if (rawType == "audio")
        {
            return FacebookMessageTypes.Audio;
        }

        if (rawType == "file")
        {
            return FacebookMessageTypes.File;
        }

        return FacebookAttachmentHelpers.ResolveAttachmentType(contentType, fileName);
    }

    private static DateTime ResolveMessageTime(JsonElement item, JsonElement messageElement, DateTime fallback)
    {
        var timestamp = ParseTimestamp(item) ?? ParseTimestamp(messageElement);
        return timestamp.HasValue
            ? DateTimeOffset.FromUnixTimeMilliseconds(timestamp.Value).UtcDateTime
            : fallback;
    }

    private static long? ParseTimestamp(JsonElement element)
    {
        if (element.TryGetProperty("timestamp", out var timestamp) &&
            timestamp.ValueKind == JsonValueKind.Number &&
            timestamp.TryGetInt64(out var value))
        {
            return value;
        }

        return null;
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(propertyName, out var value) &&
            value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        return null;
    }

    private static string? GetNestedString(JsonElement element, string parentName, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(parentName, out var parent) &&
            parent.ValueKind == JsonValueKind.Object)
        {
            return GetString(parent, propertyName);
        }

        return null;
    }

    private static string? TrimTo(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private sealed record ParsedAttachment(
        string Type,
        string? Url,
        string? Title,
        string? DetectedContentType);
}
