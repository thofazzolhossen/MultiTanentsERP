using MultiTERP.Domain.Common;
using MultiTERP.Domain.CRM.Enums;

namespace MultiTERP.Domain.CRM.Entities;

public sealed class Opportunity : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public OpportunityStage Stage { get; set; } = OpportunityStage.Prospecting;
    public DateTime? ExpectedCloseDate { get; set; }
    public string? Notes { get; set; }
}
