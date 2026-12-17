namespace MultiTERP.Application.Automation;

public interface IFacebookGraphClient
{
    Task<FacebookGraphSendResult> SendTextAsync(
        string pageAccessToken,
        string pageId,
        string recipientId,
        string text,
        CancellationToken cancellationToken = default);

    Task<FacebookGraphSendResult> SendAttachmentAsync(
        string pageAccessToken,
        string pageId,
        string recipientId,
        Stream content,
        string fileName,
        string contentType,
        string attachmentType,
        CancellationToken cancellationToken = default);

    Task<FacebookGraphAttachmentDownload?> DownloadAttachmentAsync(
        string url,
        string? pageAccessToken,
        CancellationToken cancellationToken = default);

    Task<FacebookUserProfile?> GetUserProfileAsync(
        string userId,
        string pageAccessToken,
        CancellationToken cancellationToken = default);
}

public sealed record FacebookGraphSendResult(
    bool Success,
    string? ExternalMessageId,
    string? Error);

public sealed record FacebookGraphAttachmentDownload(
    Stream Content,
    string? ContentType,
    long Length);

public sealed record FacebookUserProfile(
    string? Name,
    string? ProfilePictureUrl);

public interface IFacebookAttachmentStorage
{
    Task<string> SaveAsync(
        Guid tenantId,
        Guid messageId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default);
}

public interface IFacebookMessengerService
{
    Task<IReadOnlyList<AutomationFacebookConnectionDto>> GetConnectionsAsync(
        CancellationToken cancellationToken = default);

    Task<AutomationFacebookConnectionDto> SaveConnectionAsync(
        AutomationFacebookConnectionRequest request,
        CancellationToken cancellationToken = default);

    Task<AutomationFacebookConnectionDto> SetConnectionEnabledAsync(
        Guid connectionId,
        bool isEnabled,
        CancellationToken cancellationToken = default);

    Task DeleteConnectionAsync(
        Guid connectionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AutomationFacebookConversationDto>> GetConversationsAsync(
        Guid? connectionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AutomationFacebookMessageDto>> GetMessagesAsync(
        Guid conversationId,
        int take = 100,
        CancellationToken cancellationToken = default);

    Task MarkReadAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<FacebookSendResultDto> SendTextAsync(
        Guid conversationId,
        string? text,
        CancellationToken cancellationToken = default);

    Task<FacebookSendResultDto> SendAttachmentAsync(
        Guid conversationId,
        Stream content,
        string? fileName,
        string? contentType,
        long length,
        CancellationToken cancellationToken = default);

    Task<FacebookAttachmentContentDto> OpenAttachmentAsync(
        Guid messageId,
        CancellationToken cancellationToken = default);
}

public interface IFacebookMessengerIngestService
{
    Task<bool> VerifyWebhookAsync(
        string? mode,
        string? verifyToken,
        CancellationToken cancellationToken = default);

    Task<FacebookWebhookIngestResult> IngestAsync(
        string rawBody,
        string? signatureHeader,
        CancellationToken cancellationToken = default);
}
