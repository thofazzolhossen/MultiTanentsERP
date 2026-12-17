namespace MultiTERP.Application.Automation;

public sealed record AutomationFacebookConnectionDto(
    Guid Id,
    string PageId,
    string PageName,
    bool HasPageAccessToken,
    bool HasAppSecret,
    string WebhookVerifyToken,
    bool IsEnabled,
    DateTime? ConnectedAtUtc,
    DateTime? LastWebhookAtUtc,
    DateTime? LastMessageSentAtUtc,
    int TotalMessagesReceived,
    int TotalMessagesSent,
    string? LastError);

public sealed record AutomationFacebookConversationDto(
    Guid Id,
    Guid ConnectionId,
    string PageName,
    string ParticipantId,
    string ParticipantName,
    string? ParticipantPictureUrl,
    string? LastMessagePreview,
    DateTime? LastMessageAtUtc,
    string? LastMessageDirection,
    int UnreadCount);

public sealed record AutomationFacebookMessageDto(
    Guid Id,
    Guid ConversationId,
    string Direction,
    string MessageType,
    string? Text,
    string ExternalMessageId,
    string SenderId,
    string? AttachmentFileName,
    string? AttachmentContentType,
    long AttachmentSizeBytes,
    bool HasAttachment,
    string Status,
    string? ErrorMessage,
    DateTime MessageAtUtc,
    string? AttachmentUrl = null);

public sealed record FacebookSendResultDto(
    bool Success,
    string? Error,
    AutomationFacebookMessageDto? Message);

public sealed record FacebookAttachmentContentDto(
    Stream? Content,
    string? RemoteUrl,
    string ContentType,
    string FileName);

public sealed record FacebookWebhookIngestResult(
    int PagesMatched,
    int MessagesStored,
    int MessagesSkipped,
    bool SignatureRejected);
