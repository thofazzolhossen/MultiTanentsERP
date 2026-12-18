using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

/// <summary>Optional period and account filters for the general ledger report.</summary>
public sealed record GeneralLedgerFilter(
    Guid? AccountId,
    DateTime? FromDate,
    DateTime? ToDate);

public sealed record GeneralLedgerEntryDto(
    Guid Id,
    Guid VoucherId,
    string VoucherNumber,
    VoucherType VoucherType,
    string VoucherTypeLabel,
    VoucherStatus Status,
    string StatusLabel,
    DateTime VoucherDate,
    string? Reference,
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountType AccountType,
    string AccountTypeLabel,
    string? Description,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal? RunningBalance);

public sealed record GeneralLedgerSummaryDto(
    int EntryCount,
    int VoucherCount,
    int AccountCount,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal? OpeningBalance,
    decimal? ClosingBalance,
    Guid? SelectedAccountId,
    string? SelectedAccountCode,
    string? SelectedAccountName,
    string? AccountTypeLabel,
    string? NormalBalance,
    bool IsBalanced,
    string Insight);

public sealed record GeneralLedgerPageDto(
    GeneralLedgerSummaryDto Summary,
    IReadOnlyList<VoucherAccountOptionDto> Accounts,
    Guid? AccountId,
    DateTime? FromDate,
    DateTime? ToDate);
