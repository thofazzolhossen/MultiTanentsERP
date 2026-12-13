namespace MultiTERP.Application.CRM;

public interface ICrmLeadsImportService
{
    Task<CrmLeadsImportResultDto> ImportAsync(
        Stream stream,
        CancellationToken cancellationToken = default);
}
