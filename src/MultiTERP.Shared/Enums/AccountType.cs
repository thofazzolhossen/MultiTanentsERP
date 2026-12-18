namespace MultiTERP.Shared.Enums;

/// <summary>
/// Standard financial classification of a ledger account. The value drives the
/// account's normal balance and keeps parent/child accounts consistent.
/// </summary>
public enum AccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Revenue = 4,
    Expense = 5
}
