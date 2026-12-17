using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Automation.Entities;

/// <summary>
/// A Facebook Page connected to one tenant's Messenger inbox. A tenant can
/// connect multiple pages; the page access token and optional app secret are
/// stored server-side and never returned to the browser after saving.
/// </summary>
public sealed class AutomationFacebookConnection : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public string PageId { get; set; } = string.Empty;
    public string PageName { get; set; } = string.Empty;

    /// <summary>Page-scoped access token used for Graph API calls.</summary>
    public string? PageAccessToken { get; set; }

    /// <summary>Optional Meta app secret used to validate X-Hub-Signature-256.</summary>
    public string? AppSecret { get; set; }

    /// <summary>Token Meta echoes back during the webhook verification handshake.</summary>
    public string WebhookVerifyToken { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public DateTime? ConnectedAtUtc { get; set; }
    public DateTime? LastWebhookAtUtc { get; set; }
    public DateTime? LastMessageSentAtUtc { get; set; }
    public int TotalMessagesReceived { get; set; }
    public int TotalMessagesSent { get; set; }
    public string? LastError { get; set; }
}
