namespace MultiTERP.Application.Automation;

public sealed record AutomationSheetSettingsDto(
    string SheetName,
    string? SpreadsheetUrl,
    string LeadTabName,
    string? PublicBaseUrl,
    bool IsEnabled,
    bool HasApiKey,
    string? ApiKeyPrefix,
    DateTime? ApiKeyCreatedAtUtc,
    DateTime? LastEventAtUtc,
    DateTime? LastLeadAtUtc,
    int TotalEvents,
    int TotalLeads);

public sealed record AutomationSheetKeyDto(
    string ApiKey,
    string ApiKeyPrefix,
    DateTime CreatedAtUtc);

public sealed record AutomationSheetEventDto(
    Guid Id,
    DateTime ReceivedAtUtc,
    int RowNumber,
    string? LeadName,
    string? LeadEmail,
    string Status,
    string? Message,
    Guid? LeadId);
