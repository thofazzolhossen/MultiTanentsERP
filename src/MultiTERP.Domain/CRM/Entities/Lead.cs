using MultiTERP.Domain.Common;
using MultiTERP.Domain.CRM.Enums;

namespace MultiTERP.Domain.CRM.Entities;

public sealed class Lead : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string CompanyName { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public decimal EstimatedValue { get; set; }
    public string? Notes { get; set; }
}
