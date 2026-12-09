using MultiTERP.Application.CRM.DTOs;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM.Mappings;

public static class CrmMappings
{
    public static CustomerTypeDto ToDto(this CustomerType customerType) =>
        new(customerType.Id, customerType.Name, customerType.Description,
            customerType.IsActive, customerType.CreationTime);

    public static void Apply(this CustomerType customerType, CustomerTypeRequest request)
    {
        customerType.Name = request.Name.Trim();
        customerType.Description = request.Description?.Trim();
        customerType.IsActive = request.IsActive;
    }
}
