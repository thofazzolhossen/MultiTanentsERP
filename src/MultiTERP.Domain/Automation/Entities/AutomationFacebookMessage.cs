using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Automation.Entities;

/// <summary>
/// A single inbound or outbound Messenger message. Attachments can be stored
/// locally (served through an authenticated endpoint) or referenced by their
/// remote Meta CDN URL when a download is not possible.
/// </summary>
public sealed class AutomationFacebookMessage : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid ConnectionId { get; set; }

    public string Direction { get; set; } = FacebookMessageDirections.Inbound;
    public string MessageType { get; set; } = FacebookMessageTypes.Text;
    public string? Text { get; set; }

    public string ExternalMessageId { get; set; } = string.Empty;
    public string SenderId { get; set; } = string.Empty;

    public string? AttachmentStoragePath { get; set; }
    public string? AttachmentRemoteUrl { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentContentType { get; set; }
    public long AttachmentSizeBytes { get; set; }

    public string Status { get; set; } = FacebookMessageStatus.Received;
    public string? ErrorMessage { get; set; }
    public DateTime MessageAtUtc { get; set; }
}

public static class FacebookMessageDirections
{
    public const string Inbound = "Inbound";
    public const string Outbound = "Outbound";
}

public static class FacebookMessageTypes
{
    public const string Text = "text";
    public const string Image = "image";
    public const string Video = "video";
    public const string Audio = "audio";
    public const string File = "file";
}

public static class FacebookMessageStatus
{
    public const string Received = "Received";
    public const string Sent = "Sent";
    public const string Delivered = "Delivered";
    public const string Read = "Read";
    public const string Failed = "Failed";
}
