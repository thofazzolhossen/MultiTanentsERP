namespace MultiTERP.Application.Automation;

public sealed class AutomationSheetSettingsRequest
{
    public string SheetName { get; set; } = string.Empty;
    public string? SpreadsheetUrl { get; set; }
    public string LeadTabName { get; set; } = "Leads";
    public string? PublicBaseUrl { get; set; }
    public bool IsEnabled { get; set; } = true;
}
