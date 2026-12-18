namespace MultiTERP.Application.Accounts;

public interface IFinancialStatementsService
{
    Task<FinancialStatementsPageDto> GetPageAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default);

    Task<FinancialStatementsSummaryDto> GetSummaryAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default);

    Task<IncomeStatementDto> GetIncomeStatementAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default);

    Task<BalanceSheetDto> GetBalanceSheetAsync(
        FinancialStatementFilter filter,
        CancellationToken cancellationToken = default);
}
