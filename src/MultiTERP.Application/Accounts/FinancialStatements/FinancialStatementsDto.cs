using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

/// <summary>
/// Optional date range for the financial statements. FromDate scopes the income
/// statement period; ToDate is the balance sheet as-of date and the end of the
/// income statement period.
/// </summary>
public sealed record FinancialStatementFilter(DateTime? FromDate, DateTime? ToDate);

public sealed record FinancialStatementLineDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountType AccountType,
    string AccountTypeLabel,
    decimal Amount);

public sealed record IncomeStatementDto(
    DateTime? FromDate,
    DateTime? ToDate,
    IReadOnlyList<FinancialStatementLineDto> RevenueLines,
    IReadOnlyList<FinancialStatementLineDto> ExpenseLines,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal NetIncome,
    string NetIncomeLabel,
    bool IsProfit,
    string Insight);

public sealed record BalanceSheetDto(
    DateTime? AsOfDate,
    IReadOnlyList<FinancialStatementLineDto> AssetLines,
    IReadOnlyList<FinancialStatementLineDto> LiabilityLines,
    IReadOnlyList<FinancialStatementLineDto> EquityLines,
    decimal CurrentEarnings,
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalEquity,
    decimal TotalLiabilitiesAndEquity,
    decimal Difference,
    bool IsBalanced,
    string Insight);

public sealed record FinancialStatementsSummaryDto(
    DateTime? FromDate,
    DateTime? ToDate,
    int RevenueAccountCount,
    int ExpenseAccountCount,
    int AssetAccountCount,
    int LiabilityAccountCount,
    int EquityAccountCount,
    int PeriodVoucherCount,
    int PostedVoucherCount,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal NetIncome,
    string NetIncomeLabel,
    bool IsProfit,
    decimal CurrentEarnings,
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalEquity,
    decimal TotalLiabilitiesAndEquity,
    decimal Difference,
    bool IsBalanced,
    string Insight);

public sealed record FinancialStatementsPageDto(
    FinancialStatementsSummaryDto Summary,
    IncomeStatementDto IncomeStatement,
    BalanceSheetDto BalanceSheet,
    DateTime? FromDate,
    DateTime? ToDate);
