namespace MultiTERP.Application.Accounts;

public interface ITrialBalanceService
{
    Task<TrialBalancePageDto> GetPageAsync(
        TrialBalanceFilter filter,
        CancellationToken cancellationToken = default);

    Task<TrialBalanceSummaryDto> GetSummaryAsync(
        TrialBalanceFilter filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrialBalanceRowDto>> GetRowsAsync(
        TrialBalanceFilter filter,
        CancellationToken cancellationToken = default);
}
