using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public sealed record VoucherLineDto(
    Guid Id,
    int Position,
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountType AccountType,
    string? Description,
    decimal DebitAmount,
    decimal CreditAmount);

public sealed record VoucherDto(
    Guid Id,
    string VoucherNumber,
    VoucherType VoucherType,
    string VoucherTypeLabel,
    VoucherStatus Status,
    string StatusLabel,
    DateTime VoucherDate,
    string? Reference,
    string? Notes,
    decimal TotalDebit,
    decimal TotalCredit,
    IReadOnlyList<VoucherLineDto> Lines,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    string? CreatedBy);

public sealed record VoucherListDto(
    Guid Id,
    string VoucherNumber,
    VoucherType VoucherType,
    string VoucherTypeLabel,
    VoucherStatus Status,
    string StatusLabel,
    DateTime VoucherDate,
    string? Reference,
    string? Notes,
    decimal TotalDebit,
    decimal TotalCredit,
    int LineCount,
    DateTime CreationTime,
    string? CreatedBy);

public sealed record VoucherSummaryDto(
    int VoucherCount,
    int DraftCount,
    int PostedCount,
    decimal TotalValue,
    string Insight);

public sealed record VoucherAccountOptionDto(
    Guid Id,
    string Code,
    string Name,
    AccountType AccountType,
    string AccountTypeLabel,
    bool IsActive);

public sealed record VoucherEntriesPageDto(
    VoucherSummaryDto Summary,
    IReadOnlyList<VoucherAccountOptionDto> Accounts,
    DateTime DefaultVoucherDate);
