namespace MultiTERP.Application.Automation;

public interface IAutomationSheetIngestService
{
    Task<AutomationSheetIngestResultDto> IngestLeadAsync(
        string? apiKey,
        AutomationLeadRequest request,
        CancellationToken cancellationToken = default);
}
