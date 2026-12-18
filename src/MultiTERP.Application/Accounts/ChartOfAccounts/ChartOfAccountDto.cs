using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public sealed record ChartOfAccountDto(
    Guid Id,
    string Code,
    string Name,
    AccountType AccountType,
    string AccountTypeLabel,
    string NormalBalance,
    Guid? ParentAccountId,
    string? ParentAccountCode,
    string? ParentAccountName,
    string? Description,
    bool IsActive,
    DateTime CreationTime,
    int ChildCount);
