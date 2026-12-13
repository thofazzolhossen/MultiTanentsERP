namespace MultiTERP.Application.CRM;

public sealed record CrmLeadsImportRowError(int RowNumber, string Message);

public sealed record CrmLeadsImportResultDto(
    bool Success,
    string Message,
    int TotalRows,
    int Imported,
    int Skipped,
    IReadOnlyList<CrmLeadsImportRowError> Errors);
