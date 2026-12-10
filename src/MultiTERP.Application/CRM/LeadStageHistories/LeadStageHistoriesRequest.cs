namespace MultiTERP.Application.CRM;

public sealed class LeadStageHistoriesRequest
{
    public Guid LeadId { get; set; }
    public Guid? OldStageId { get; set; }
    public Guid NewStageId { get; set; }
    public string? Remarks { get; set; }
}
