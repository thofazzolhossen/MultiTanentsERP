using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public static class LeadStageHistoriesMappings
{
    public static LeadStageHistoriesDto ToDto(
        this LeadStageHistories history,
        string leadName,
        string? oldStageName,
        string newStageName,
        string? creatorName) =>
        new(history.Id, history.LeadId, leadName,
            history.OldStageId, oldStageName,
            history.NewStageId, newStageName,
            history.Remarks, history.CreationTime, creatorName);

    public static void Apply(this LeadStageHistories history, LeadStageHistoriesRequest request)
    {
        history.LeadId = request.LeadId;
        history.OldStageId = request.OldStageId;
        history.NewStageId = request.NewStageId;
        history.Remarks = request.Remarks?.Trim();
    }
}
