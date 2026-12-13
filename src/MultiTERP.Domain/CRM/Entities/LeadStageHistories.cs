using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.CRM.Entities;

/// <summary>
/// Stage history for a lead. Maps to the existing <c>dbo.CrmLeadStageHistories</c> table.
/// </summary>
public sealed class LeadStageHistories : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public Guid LeadId { get; set; }
    public Guid? OldStageId { get; set; }
    public Guid NewStageId { get; set; }
    public string? Remarks { get; set; }
}
