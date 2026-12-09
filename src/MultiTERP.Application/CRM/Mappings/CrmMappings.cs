using MultiTERP.Application.CRM.DTOs;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM.Mappings;

public static class CrmMappings
{
    public static CustomerTypesDto ToDto(this CustomerTypes customerTypes) =>
        new(customerTypes.Id, customerTypes.Name, customerTypes.Description,
            customerTypes.IsActive, customerTypes.CreationTime);

    public static void Apply(this CustomerTypes customerTypes, CustomerTypesRequest request)
    {
        customerTypes.Name = request.Name.Trim();
        customerTypes.Description = request.Description?.Trim();
        customerTypes.IsActive = request.IsActive;
    }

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
