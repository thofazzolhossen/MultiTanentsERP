using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Automation.Entities;

/// <summary>
/// One Messenger conversation between a connected Facebook Page and a
/// participant (PSID). The preview and unread counters power the chat list.
/// </summary>
public sealed class AutomationFacebookConversation : AuditableEntity
{
    public Guid? TenantId { get; set; }
    public Guid ConnectionId { get; set; }

    /// <summary>Page-scoped sender id (PSID) of the Facebook user.</summary>
    public string ParticipantId { get; set; } = string.Empty;
    public string ParticipantName { get; set; } = "Messenger user";
    public string? ParticipantPictureUrl { get; set; }

    public string? LastMessagePreview { get; set; }
    public DateTime? LastMessageAtUtc { get; set; }
    public string? LastMessageDirection { get; set; }
    public int UnreadCount { get; set; }
}
