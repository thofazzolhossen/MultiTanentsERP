using MultiTERP.Domain.Accounts.Entities;

namespace MultiTERP.Application.Accounts;

public static class ChartOfAccountMappings
{
    public static ChartOfAccountDto ToDto(
        this ChartOfAccount account,
        ChartOfAccount? parent = null,
        int childCount = 0) =>
        new(
            account.Id,
            account.Code,
            account.Name,
            account.AccountType,
            account.AccountType.ToDisplayName(),
            account.AccountType.GetNormalBalance(),
            account.ParentAccountId,
            parent?.Code,
            parent?.Name,
            account.Description,
            account.IsActive,
            account.CreationTime,
            childCount);

    public static void Apply(this ChartOfAccount account, ChartOfAccountRequest request, string normalizedCode)
    {
        account.Code = normalizedCode;
        account.Name = request.Name.Trim();
        account.AccountType = request.AccountType;
        account.ParentAccountId = request.ParentAccountId;
        account.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();
        account.IsActive = request.IsActive;
    }
}
