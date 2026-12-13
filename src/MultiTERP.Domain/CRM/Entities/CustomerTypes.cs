using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.CRM.Entities;

/// <summary>Maps to the existing <c>dbo.CrmCustomerTypes</c> table.</summary>
public sealed class CustomerTypes : AuditableEntity
{
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public string ExtraProperties { get; set; } = "{}";
}
