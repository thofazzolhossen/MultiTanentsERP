using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.CRM.Entities;

/// <summary>Maps to the existing <c>dbo.CrmLeads</c> table.</summary>
public sealed class CrmLeads : BaseEntity
{
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public DateTime? NextFollowUpDate { get; set; }
    public string? Remarks { get; set; }

    public Guid CustomerTypeId { get; set; }
    public Guid LeadSourceId { get; set; }
    public Guid LeadStageId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid? AssignedUserId { get; set; }

    public string ExtraProperties { get; set; } = "{}";
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
    public Guid? CreatorId { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public Guid? LastModifierId { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? DeleterId { get; set; }
    public DateTime? DeletionTime { get; set; }

    public string? ExternalId { get; set; }
    public DateTime? ConvertedToDealTime { get; set; }
    public bool IsConvertedToDeal { get; set; }
}
