using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

/// <summary>Human-readable labels and normal balances for <see cref="AccountType"/>.</summary>
public static class AccountTypeMetadata
{
    public static string ToDisplayName(this AccountType accountType) =>
        accountType switch
        {
            AccountType.Asset => "Asset",
            AccountType.Liability => "Liability",
            AccountType.Equity => "Equity",
            AccountType.Revenue => "Revenue",
            AccountType.Expense => "Expense",
            _ => accountType.ToString()
        };

    public static string GetNormalBalance(this AccountType accountType) =>
        accountType is AccountType.Liability or AccountType.Equity or AccountType.Revenue
            ? "Credit"
            : "Debit";
}
