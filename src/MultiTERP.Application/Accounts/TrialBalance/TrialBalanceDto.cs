using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

/// <summary>Optional as-of date filter for the trial balance report.</summary>
public sealed record TrialBalanceFilter(DateTime? AsOfDate);

public sealed record TrialBalanceRowDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountType AccountType,
    string AccountTypeLabel,
    string NormalBalance,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal DebitBalance,
    decimal CreditBalance);

public sealed record TrialBalanceSummaryDto(
    int AccountCount,
    int VoucherCount,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal TotalDebitBalance,
    decimal TotalCreditBalance,
    decimal Difference,
    bool IsBalanced,
    DateTime? AsOfDate,
    string Insight);

public sealed record TrialBalancePageDto(
    TrialBalanceSummaryDto Summary,
    IReadOnlyList<TrialBalanceRowDto> Rows,
    DateTime? AsOfDate);
