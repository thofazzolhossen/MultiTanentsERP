namespace MultiTERP.Application.Administration.DTOs;

/// <summary>
/// Tenant-scoped outbound delivery configuration shown on the delivery
/// settings page. Secrets are write-only: only presence flags are returned so
/// saved passwords and tokens never travel back to the browser.
/// </summary>
public sealed record DeliverySettingsDto(
    bool EmailEnabled,
    string EmailHost,
    int EmailPort,
    bool EmailUseSsl,
    string EmailUserName,
    bool HasEmailPassword,
    string EmailFromAddress,
    string EmailFromName,
    bool WhatsAppEnabled,
    string WhatsAppPhoneNumberId,
    bool HasWhatsAppAccessToken,
    string WhatsAppApiVersion,
    DateTime? LastModifiedAt);

public sealed class SaveDeliverySettingsRequest
{
    public bool EmailEnabled { get; set; }
    public string? EmailHost { get; set; }
    public int EmailPort { get; set; } = 587;
    public bool EmailUseSsl { get; set; } = true;
    public string? EmailUserName { get; set; }
    public string? EmailPassword { get; set; }
    public bool ClearEmailPassword { get; set; }
    public string? EmailFromAddress { get; set; }
    public string? EmailFromName { get; set; }

    public bool WhatsAppEnabled { get; set; }
    public string? WhatsAppPhoneNumberId { get; set; }
    public string? WhatsAppAccessToken { get; set; }
    public bool ClearWhatsAppAccessToken { get; set; }
    public string? WhatsAppApiVersion { get; set; }
}
