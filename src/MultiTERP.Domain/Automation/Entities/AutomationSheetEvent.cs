using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.Automation.Entities;

/// <summary>
/// Append-only log of rows pushed from Google Sheets. This powers the live
/// activity feed on the Automation Google Sheet page. Never updated or deleted
/// by the application.
/// </summary>
public sealed class AutomationSheetEvent : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public DateTime ReceivedAtUtc { get; set; }
    public string EventType { get; set; } = "Lead";
    public int RowNumber { get; set; }

    public string? LeadName { get; set; }
    public string? LeadEmail { get; set; }
    public string Status { get; set; } = AutomationSheetEventStatus.Imported;
    public string? Message { get; set; }
    public Guid? LeadId { get; set; }

    /// <summary>Trimmed copy of the posted JSON, kept for troubleshooting.</summary>
    public string? Payload { get; set; }
}

public static class AutomationSheetEventStatus
{
    public const string Imported = "Imported";
    public const string Skipped = "Skipped";
    public const string Failed = "Failed";
}
