using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public static class CustomerTypesMappings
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
}
