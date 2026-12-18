using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public sealed class ChartOfAccountRequest
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public Guid? ParentAccountId { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
