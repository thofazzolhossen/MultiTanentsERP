using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Automation.Entities;
using MultiTERP.Domain.Common;

namespace MultiTERP.Application.Automation;

public sealed class FacebookMessengerService : IFacebookMessengerService
{
    private const int MaxTextLength = 2000;
    private const int MaxConversations = 200;
    private const int MaxMessages = 200;

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IFacebookGraphClient _graph;
    private readonly IFacebookAttachmentStorage _storage;
    private readonly FacebookMessengerOptions _options;

    public FacebookMessengerService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IFacebookGraphClient graph,
        IFacebookAttachmentStorage storage,
        IOptions<FacebookMessengerOptions> options)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _graph = graph;
        _storage = storage;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<AutomationFacebookConnectionDto>> GetConnectionsAsync(
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();

        var connections = await _db.AutomationFacebookConnections
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.PageName)
            .ThenBy(x => x.PageId)
            .ToListAsync(cancellationToken);

        return connections.Select(ToConnectionDto).ToList();
    }

    public async Task<AutomationFacebookConnectionDto> SaveConnectionAsync(
        AutomationFacebookConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var pageId = (request.PageId ?? string.Empty).Trim();
        var pageName = (request.PageName ?? string.Empty).Trim();
        var verifyToken = (request.WebhookVerifyToken ?? string.Empty).Trim();

        AutomationFacebookConnection connection;

        if (request.Id is Guid existingId)
        {
            connection = await _db.AutomationFacebookConnections
                .FirstOrDefaultAsync(x => x.Id == existingId && x.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException("Facebook Page connection", existingId);
        }
        else
        {
            connection = new AutomationFacebookConnection
            {
                TenantId = tenantId,
                CreationTime = _clock.UtcNow,
                CreatorId = _currentUser.UserId
            };
        }

        // The webhook routes by PageId alone, so a page can only belong to one
        // active connection across the whole platform.
        var duplicate = await _db.AutomationFacebookConnections
            .IgnoreQueryFilters()
            .AnyAsync(
                x => !x.IsDeleted && x.PageId == pageId && x.Id != connection.Id,
                cancellationToken);

        if (duplicate)
        {
            throw new ValidationAppException("This Facebook Page is already connected.");
        }

        connection.PageId = pageId;
        connection.PageName = pageName;
        connection.WebhookVerifyToken = verifyToken;
        connection.IsEnabled = request.IsEnabled;

        if (!string.IsNullOrWhiteSpace(request.PageAccessToken))
        {
            connection.PageAccessToken = request.PageAccessToken.Trim();
            connection.ConnectedAtUtc ??= _clock.UtcNow;
        }

        if (!string.IsNullOrWhiteSpace(request.AppSecret))
        {
            connection.AppSecret = request.AppSecret.Trim();
        }

        if (string.IsNullOrWhiteSpace(connection.PageAccessToken))
        {
            throw new ValidationAppException("Page access token is required for this connection.");
        }

        connection.LastModificationTime = _clock.UtcNow;
        connection.LastModifierId = _currentUser.UserId;

        if (request.Id is null)
        {
            _db.AutomationFacebookConnections.Add(connection);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return ToConnectionDto(connection);
    }

    public async Task<AutomationFacebookConnectionDto> SetConnectionEnabledAsync(
        Guid connectionId,
        bool isEnabled,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var connection = await _db.AutomationFacebookConnections
            .FirstOrDefaultAsync(x => x.Id == connectionId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Facebook Page connection", connectionId);

        connection.IsEnabled = isEnabled;
        connection.LastModificationTime = _clock.UtcNow;
        connection.LastModifierId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        return ToConnectionDto(connection);
    }

    public async Task DeleteConnectionAsync(
        Guid connectionId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var connection = await _db.AutomationFacebookConnections
            .FirstOrDefaultAsync(x => x.Id == connectionId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Facebook Page connection", connectionId);

        var now = _clock.UtcNow;
        var actor = _currentUser.UserId;

        void MarkDeleted(AuditableEntity entity)
        {
            entity.IsDeleted = true;
            entity.DeletionTime = now;
            entity.DeleterId = actor;
            entity.LastModificationTime = now;
            entity.LastModifierId = actor;
        }

        MarkDeleted(connection);

        var conversations = await _db.AutomationFacebookConversations
            .Where(x => x.ConnectionId == connectionId && x.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        foreach (var conversation in conversations)
        {
            MarkDeleted(conversation);
        }

        var messages = await _db.AutomationFacebookMessages
            .Where(x => x.ConnectionId == connectionId && x.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            MarkDeleted(message);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AutomationFacebookConversationDto>> GetConversationsAsync(
        Guid? connectionId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();

        var pageNames = await _db.AutomationFacebookConnections
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .ToDictionaryAsync(x => x.Id, x => x.PageName, cancellationToken);

        var query = _db.AutomationFacebookConversations
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId);

        if (connectionId is Guid filterConnectionId)
        {
            query = query.Where(x => x.ConnectionId == filterConnectionId);
        }

        var rows = await query
            .OrderByDescending(x => x.LastMessageAtUtc ?? x.CreationTime)
            .Take(MaxConversations)
            .ToListAsync(cancellationToken);

        return rows
            .Select(x => new AutomationFacebookConversationDto(
                x.Id,
                x.ConnectionId,
                pageNames.GetValueOrDefault(x.ConnectionId, "Facebook Page"),
                x.ParticipantId,
                string.IsNullOrWhiteSpace(x.ParticipantName) ? "Messenger user" : x.ParticipantName,
                x.ParticipantPictureUrl,
                x.LastMessagePreview,
                ToUtc(x.LastMessageAtUtc ?? x.CreationTime),
                x.LastMessageDirection,
                x.UnreadCount))
            .ToList();
    }

    public async Task<IReadOnlyList<AutomationFacebookMessageDto>> GetMessagesAsync(
        Guid conversationId,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var conversationExists = await _db.AutomationFacebookConversations
            .AsNoTracking()
            .AnyAsync(x => x.Id == conversationId && x.TenantId == tenantId, cancellationToken);

        if (!conversationExists)
        {
            throw new NotFoundException("Conversation", conversationId);
        }

        var limit = Math.Clamp(take, 1, MaxMessages);
        var rows = await _db.AutomationFacebookMessages
            .AsNoTracking()
            .Where(x => x.ConversationId == conversationId && x.TenantId == tenantId)
            .OrderByDescending(x => x.MessageAtUtc)
            .ThenByDescending(x => x.CreationTime)
            .Take(limit)
            .ToListAsync(cancellationToken);

        rows.Reverse();
        return rows.Select(ToMessageDto).ToList();
    }

    public async Task MarkReadAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var conversation = await _db.AutomationFacebookConversations
            .FirstOrDefaultAsync(x => x.Id == conversationId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Conversation", conversationId);

        if (conversation.UnreadCount == 0)
        {
            return;
        }

        conversation.UnreadCount = 0;
        conversation.LastModificationTime = _clock.UtcNow;
        conversation.LastModifierId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<FacebookSendResultDto> SendTextAsync(
        Guid conversationId,
        string? text,
        CancellationToken cancellationToken = default)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return Failure("Message text is required.");
        }

        if (trimmed.Length > MaxTextLength)
        {
            return Failure($"Message text cannot exceed {MaxTextLength} characters.");
        }

        var tenantId = RequireTenant();
        var conversation = await _db.AutomationFacebookConversations
            .FirstOrDefaultAsync(x => x.Id == conversationId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Conversation", conversationId);

        var connection = await _db.AutomationFacebookConnections
            .FirstOrDefaultAsync(x => x.Id == conversation.ConnectionId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Facebook Page connection", conversation.ConnectionId);

        var unavailable = ValidateConnectionForSending(connection);
        if (unavailable is not null)
        {
            return Failure(unavailable);
        }

        var now = _clock.UtcNow;
        FacebookGraphSendResult graphResult;
        try
        {
            graphResult = await _graph.SendTextAsync(
                connection.PageAccessToken!,
                connection.PageId,
                conversation.ParticipantId,
                trimmed,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            graphResult = new FacebookGraphSendResult(false, null, ex.Message);
        }

        var message = new AutomationFacebookMessage
        {
            TenantId = tenantId,
            ConversationId = conversation.Id,
            ConnectionId = connection.Id,
            Direction = FacebookMessageDirections.Outbound,
            MessageType = FacebookMessageTypes.Text,
            Text = trimmed,
            ExternalMessageId = graphResult.Success
                ? (string.IsNullOrWhiteSpace(graphResult.ExternalMessageId)
                    ? Guid.NewGuid().ToString("N")
                    : graphResult.ExternalMessageId!)
                : $"failed-{Guid.NewGuid():N}",
            SenderId = connection.PageId,
            Status = graphResult.Success ? FacebookMessageStatus.Sent : FacebookMessageStatus.Failed,
            ErrorMessage = graphResult.Success
                ? null
                : FacebookAttachmentHelpers.Truncate(
                    graphResult.Error ?? "Facebook rejected the message.", 1000),
            MessageAtUtc = now,
            CreationTime = now,
            CreatorId = _currentUser.UserId
        };

        ApplySendResult(conversation, connection, message, graphResult.Success, now, _currentUser.UserId);
        _db.AutomationFacebookMessages.Add(message);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = ToMessageDto(message);
        return graphResult.Success
            ? new FacebookSendResultDto(true, null, dto)
            : new FacebookSendResultDto(false, message.ErrorMessage, dto);
    }

    public async Task<FacebookSendResultDto> SendAttachmentAsync(
        Guid conversationId,
        Stream content,
        string? fileName,
        string? contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        if (length <= 0)
        {
            return Failure("Choose a non-empty file to send.");
        }

        if (length > _options.MaxAttachmentBytes)
        {
            return Failure($"Attachments cannot be larger than {_options.MaxAttachmentBytes / (1024 * 1024)} MB.");
        }

        var safeFileName = FacebookAttachmentHelpers.SanitizeFileName(fileName);
        var resolvedContentType = FacebookAttachmentHelpers.ResolveContentType(safeFileName, contentType);
        var attachmentType = FacebookAttachmentHelpers.ResolveAttachmentType(resolvedContentType, safeFileName);

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0)
        {
            return Failure("Choose a non-empty file to send.");
        }

        if (buffer.Length > _options.MaxAttachmentBytes)
        {
            return Failure($"Attachments cannot be larger than {_options.MaxAttachmentBytes / (1024 * 1024)} MB.");
        }

        var tenantId = RequireTenant();
        var conversation = await _db.AutomationFacebookConversations
            .FirstOrDefaultAsync(x => x.Id == conversationId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Conversation", conversationId);

        var connection = await _db.AutomationFacebookConnections
            .FirstOrDefaultAsync(x => x.Id == conversation.ConnectionId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Facebook Page connection", conversation.ConnectionId);

        var unavailable = ValidateConnectionForSending(connection);
        if (unavailable is not null)
        {
            return Failure(unavailable);
        }

        var now = _clock.UtcNow;
        var message = new AutomationFacebookMessage
        {
            TenantId = tenantId,
            ConversationId = conversation.Id,
            ConnectionId = connection.Id,
            Direction = FacebookMessageDirections.Outbound,
            MessageType = attachmentType,
            ExternalMessageId = $"failed-{Guid.NewGuid():N}",
            SenderId = connection.PageId,
            AttachmentFileName = safeFileName,
            AttachmentContentType = resolvedContentType,
            AttachmentSizeBytes = buffer.Length,
            Status = FacebookMessageStatus.Failed,
            MessageAtUtc = now,
            CreationTime = now,
            CreatorId = _currentUser.UserId
        };

        FacebookGraphSendResult graphResult;
        try
        {
            buffer.Position = 0;
            graphResult = await _graph.SendAttachmentAsync(
                connection.PageAccessToken!,
                connection.PageId,
                conversation.ParticipantId,
                buffer,
                safeFileName,
                resolvedContentType,
                attachmentType,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            graphResult = new FacebookGraphSendResult(false, null, ex.Message);
        }

        if (graphResult.Success)
        {
            message.ExternalMessageId = string.IsNullOrWhiteSpace(graphResult.ExternalMessageId)
                ? Guid.NewGuid().ToString("N")
                : graphResult.ExternalMessageId!;
            message.Status = FacebookMessageStatus.Sent;

            try
            {
                buffer.Position = 0;
                message.AttachmentStoragePath = await _storage.SaveAsync(
                    tenantId,
                    message.Id,
                    safeFileName,
                    buffer,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The message was delivered to Messenger; keep it visible even
                // if the local copy could not be stored.
                message.AttachmentStoragePath = null;
            }
        }
        else
        {
            message.ErrorMessage = FacebookAttachmentHelpers.Truncate(
                graphResult.Error ?? "Facebook rejected the attachment.", 1000);
        }

        ApplySendResult(conversation, connection, message, graphResult.Success, now, _currentUser.UserId);
        _db.AutomationFacebookMessages.Add(message);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = ToMessageDto(message);
        return graphResult.Success
            ? new FacebookSendResultDto(true, null, dto)
            : new FacebookSendResultDto(false, message.ErrorMessage, dto);
    }

    public async Task<FacebookAttachmentContentDto> OpenAttachmentAsync(
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenant();
        var message = await _db.AutomationFacebookMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == messageId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException("Message", messageId);

        var fileName = FacebookAttachmentHelpers.SanitizeFileName(message.AttachmentFileName);
        var contentType = FacebookAttachmentHelpers.ResolveContentType(fileName, message.AttachmentContentType);

        if (!string.IsNullOrWhiteSpace(message.AttachmentStoragePath))
        {
            var stream = await _storage.OpenReadAsync(message.AttachmentStoragePath, cancellationToken);
            if (stream is not null)
            {
                return new FacebookAttachmentContentDto(stream, null, contentType, fileName);
            }
        }

        if (!string.IsNullOrWhiteSpace(message.AttachmentRemoteUrl) &&
            Uri.TryCreate(message.AttachmentRemoteUrl, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return new FacebookAttachmentContentDto(null, message.AttachmentRemoteUrl, contentType, fileName);
        }

        throw new NotFoundException("Attachment", messageId);
    }

    private static string? ValidateConnectionForSending(AutomationFacebookConnection connection)
    {
        if (!connection.IsEnabled)
        {
            return "This Facebook Page connection is disabled. Enable it to send messages.";
        }

        if (string.IsNullOrWhiteSpace(connection.PageAccessToken))
        {
            return "This Facebook Page has no page access token configured.";
        }

        return null;
    }

    private static void ApplySendResult(
        AutomationFacebookConversation conversation,
        AutomationFacebookConnection connection,
        AutomationFacebookMessage message,
        bool success,
        DateTime now,
        Guid? actorId)
    {
        connection.LastModificationTime = now;
        connection.LastModifierId = actorId;

        if (success)
        {
            conversation.LastMessagePreview = FacebookAttachmentHelpers.BuildPreview(
                message.Text,
                message.MessageType,
                message.AttachmentFileName);
            conversation.LastMessageAtUtc = now;
            conversation.LastMessageDirection = FacebookMessageDirections.Outbound;
            conversation.LastModificationTime = now;
            conversation.LastModifierId = actorId;

            connection.TotalMessagesSent++;
            connection.LastMessageSentAtUtc = now;
            connection.LastError = null;
        }
        else
        {
            connection.LastError = message.ErrorMessage;
        }
    }

    private static FacebookSendResultDto Failure(string error) => new(false, error, null);

    private Guid RequireTenant() =>
        _currentUser.TenantId
        ?? throw new ForbiddenException("Facebook Messenger is available to tenant users only.");

    private static AutomationFacebookConnectionDto ToConnectionDto(AutomationFacebookConnection x) =>
        new(
            x.Id,
            x.PageId,
            x.PageName,
            !string.IsNullOrWhiteSpace(x.PageAccessToken),
            !string.IsNullOrWhiteSpace(x.AppSecret),
            x.WebhookVerifyToken,
            x.IsEnabled,
            ToUtc(x.ConnectedAtUtc),
            ToUtc(x.LastWebhookAtUtc),
            ToUtc(x.LastMessageSentAtUtc),
            x.TotalMessagesReceived,
            x.TotalMessagesSent,
            x.LastError);

    private static AutomationFacebookMessageDto ToMessageDto(AutomationFacebookMessage x) =>
        new(
            x.Id,
            x.ConversationId,
            x.Direction,
            x.MessageType,
            x.Text,
            x.ExternalMessageId,
            x.SenderId,
            x.AttachmentFileName,
            x.AttachmentContentType,
            x.AttachmentSizeBytes,
            !string.IsNullOrWhiteSpace(x.AttachmentStoragePath) ||
            !string.IsNullOrWhiteSpace(x.AttachmentRemoteUrl),
            x.Status,
            x.ErrorMessage,
            ToUtc(x.MessageAtUtc),
            null);

    private static DateTime ToUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? ToUtc(DateTime? value) =>
        value.HasValue ? ToUtc(value.Value) : null;
}
