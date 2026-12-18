using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public sealed class VoucherLineRequest
{
    public Guid AccountId { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
}

public sealed class VoucherRequest
{
    public VoucherType VoucherType { get; set; } = VoucherType.Journal;
    public VoucherStatus Status { get; set; } = VoucherStatus.Draft;
    public DateTime VoucherDate { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public List<VoucherLineRequest> Lines { get; set; } = [];
}
