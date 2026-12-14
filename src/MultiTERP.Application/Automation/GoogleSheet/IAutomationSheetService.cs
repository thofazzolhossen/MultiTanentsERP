namespace MultiTERP.Application.Automation;

public interface IAutomationSheetService
{
    Task<AutomationSheetSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);

    Task<AutomationSheetSettingsDto> SaveSettingsAsync(
        AutomationSheetSettingsRequest request,
        CancellationToken cancellationToken = default);

    Task<AutomationSheetKeyDto> GenerateKeyAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AutomationSheetEventDto>> GetEventsAsync(
        int take,
        CancellationToken cancellationToken = default);
}
