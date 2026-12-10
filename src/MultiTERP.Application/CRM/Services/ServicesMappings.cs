using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public static class ServicesMappings
{
    public static ServicesDto ToDto(this CrmServices services) =>
        new(services.Id, services.Name, services.Description,
            services.IsActive, services.CreationTime);

    public static void Apply(this CrmServices services, ServicesRequest request)
    {
        services.Name = request.Name.Trim();
        services.Description = request.Description?.Trim();
        services.IsActive = request.IsActive;
    }
}
