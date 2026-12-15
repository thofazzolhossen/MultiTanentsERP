using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.CRM.Entities;

/// <summary>Revenue goal for one calendar month, tracked against won deals.</summary>
public sealed class MonthlyTargets : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }
    public Guid AssignedUserId { get; set; }
    public decimal TargetAmount { get; set; }
    public string? Notes { get; set; }
}
