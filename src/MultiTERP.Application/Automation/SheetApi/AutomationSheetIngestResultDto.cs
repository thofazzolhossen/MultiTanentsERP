namespace MultiTERP.Application.Automation;

public enum AutomationSheetIngestOutcome
{
    Imported,
    Skipped,
    Invalid,
    Unauthorized,
    Disabled,
    Failed
}

public sealed record AutomationSheetIngestResultDto(
    AutomationSheetIngestOutcome Outcome,
    string Message,
    Guid? LeadId = null);
