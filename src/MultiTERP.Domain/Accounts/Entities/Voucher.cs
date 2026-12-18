using MultiTERP.Domain.Common;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Domain.Accounts.Entities;

/// <summary>
/// A balanced double-entry voucher. Its lines debit and credit ledger accounts
/// and must always total zero when credits are deducted from debits.
/// </summary>
public sealed class Voucher : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string VoucherNumber { get; set; } = string.Empty;
    public VoucherType VoucherType { get; set; } = VoucherType.Journal;
    public VoucherStatus Status { get; set; } = VoucherStatus.Draft;
    public DateTime VoucherDate { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }

    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }

    public List<VoucherLine> Lines { get; set; } = [];
}

/// <summary>One debit or credit line on a voucher.</summary>
public sealed class VoucherLine : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid VoucherId { get; set; }

    public int Position { get; set; }
    public Guid AccountId { get; set; }
    public ChartOfAccount? Account { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
}
