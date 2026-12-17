using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Administration.Entities;

/// <summary>
/// Per-tenant outbound delivery configuration for sales documents (proposals
/// and quotations). Supports SMTP email and the WhatsApp Cloud API. Secrets
/// are stored on the row and are never returned to the browser in plain text.
/// </summary>
public sealed class DocumentDeliverySettings : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public bool EmailEnabled { get; set; }
    public string EmailHost { get; set; } = string.Empty;
    public int EmailPort { get; set; } = 587;
    public bool EmailUseSsl { get; set; } = true;
    public string EmailUserName { get; set; } = string.Empty;
    public string? EmailPassword { get; set; }
    public string EmailFromAddress { get; set; } = string.Empty;
    public string EmailFromName { get; set; } = string.Empty;

    public bool WhatsAppEnabled { get; set; }
    public string WhatsAppPhoneNumberId { get; set; } = string.Empty;
    public string? WhatsAppAccessToken { get; set; }
    public string WhatsAppApiVersion { get; set; } = "v20.0";
}
