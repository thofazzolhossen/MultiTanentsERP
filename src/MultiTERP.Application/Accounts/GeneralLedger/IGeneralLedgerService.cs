namespace MultiTERP.Application.Accounts;

public interface IGeneralLedgerService
{
    Task<GeneralLedgerPageDto> GetPageAsync(
        GeneralLedgerFilter filter,
        CancellationToken cancellationToken = default);

    Task<GeneralLedgerSummaryDto> GetSummaryAsync(
        GeneralLedgerFilter filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GeneralLedgerEntryDto>> GetEntriesAsync(
        GeneralLedgerFilter filter,
        CancellationToken cancellationToken = default);
}
