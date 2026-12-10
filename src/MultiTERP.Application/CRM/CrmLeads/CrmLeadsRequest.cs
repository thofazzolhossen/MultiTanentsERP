namespace MultiTERP.Application.CRM;

public sealed class CrmLeadsRequest
{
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
    public string? ExternalId { get; set; }
    public DateTime? ConvertedToDealTime { get; set; }
    public bool IsConvertedToDeal { get; set; }
}
