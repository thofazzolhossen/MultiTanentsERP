using MultiTERP.Domain.Common;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Domain.Accounts.Entities;

/// <summary>
/// A node in a tenant's chart of accounts. Accounts are classified by
/// <see cref="AccountType"/> and may be nested under a parent of the same type.
/// </summary>
public sealed class ChartOfAccount : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; } = AccountType.Asset;

    public Guid? ParentAccountId { get; set; }
    public ChartOfAccount? ParentAccount { get; set; }
    public ICollection<ChartOfAccount> Children { get; set; } = new List<ChartOfAccount>();

    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
