using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public static class LeadSourcesMappings
{
    public static LeadSourcesDto ToDto(this LeadSources leadSources) =>
        new(leadSources.Id, leadSources.Name, leadSources.Description,
            leadSources.IsActive, leadSources.CreationTime);

    public static void Apply(this LeadSources leadSources, LeadSourcesRequest request)
    {
        leadSources.Name = request.Name.Trim();
        leadSources.Description = request.Description?.Trim();
        leadSources.IsActive = request.IsActive;
    }
}
