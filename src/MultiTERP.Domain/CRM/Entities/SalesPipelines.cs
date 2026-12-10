using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.CRM.Entities;

/// <summary>Maps to the existing <c>dbo.CRMSalesPipelines</c> table.</summary>
public sealed class SalesPipelines : BaseEntity
{
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public string ExtraProperties { get; set; } = "{}";
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
    public Guid? CreatorId { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public Guid? LastModifierId { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? DeleterId { get; set; }
    public DateTime? DeletionTime { get; set; }
}
