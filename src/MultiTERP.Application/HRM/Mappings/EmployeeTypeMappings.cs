using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class EmployeeTypeMappings
{
    public static EmployeeTypeDto ToDto(this EmployeeType type) =>
        new(
            type.Id,
            type.Name,
            type.Code,
            type.Description,
            type.IsActive,
            type.CreationTime,
            type.LastModificationTime);

    public static void Apply(this EmployeeType type, EmployeeTypeRequest request)
    {
        type.ApplyOrganizationScope(request);
        type.Name = request.Name.Trim();
        type.Code = request.Code.Trim().ToUpperInvariant();
        type.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();
        type.IsActive = request.IsActive;
    }
}
