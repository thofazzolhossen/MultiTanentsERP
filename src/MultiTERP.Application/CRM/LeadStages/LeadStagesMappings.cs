using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public static class LeadStagesMappings
{
    public static LeadStagesDto ToDto(this LeadStages leadStages) =>
        new(leadStages.Id, leadStages.Name, leadStages.Description,
            leadStages.IsActive, leadStages.CreationTime);

    public static void Apply(this LeadStages leadStages, LeadStagesRequest request)
    {
        leadStages.Name = request.Name.Trim();
        leadStages.Description = request.Description?.Trim();
        leadStages.IsActive = request.IsActive;
    }
}
