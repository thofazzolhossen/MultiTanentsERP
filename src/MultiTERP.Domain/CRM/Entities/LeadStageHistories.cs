using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.CRM.Entities;

/// <summary>
/// Append-only stage history for a lead. Maps to the existing <c>dbo.CrmLeadStageHistories</c> table.
/// The table has no soft-delete or concurrency columns, so entries are hard deleted.
/// </summary>
public sealed class LeadStageHistories : BaseEntity
{
    public Guid? TenantId { get; set; }

    public Guid LeadId { get; set; }
    public Guid? OldStageId { get; set; }
    public Guid NewStageId { get; set; }
    public string? Remarks { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
    public Guid? CreatorId { get; set; }
}
