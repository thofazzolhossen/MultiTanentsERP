using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Automation.Entities;

/// <summary>
/// One secure Google Sheets ingress channel per tenant. The API key is stored
/// only as a SHA-256 hash; the plaintext value is shown once when generated.
/// </summary>
public sealed class AutomationSheetConnection : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public string SheetName { get; set; } = "Google Sheet leads";
    public string? SpreadsheetUrl { get; set; }
    public string LeadTabName { get; set; } = "Leads";

    /// <summary>
    /// Optional public base URL (for example a tunnel or the production domain)
    /// used when building the webhook URL handed to Google Apps Script.
    /// </summary>
    public string? PublicBaseUrl { get; set; }

    public string? ApiKeyHash { get; set; }
    public string? ApiKeyPrefix { get; set; }
    public DateTime? ApiKeyCreatedAtUtc { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime? LastEventAtUtc { get; set; }
    public DateTime? LastLeadAtUtc { get; set; }
    public int TotalEvents { get; set; }
    public int TotalLeads { get; set; }
}
