using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class DesignationMappings
{
    public static DesignationDto ToDto(this Designation designation) =>
        new(
            designation.Id,
            designation.Name,
            designation.Code,
            designation.Description,
            designation.IsActive,
            designation.CreationTime,
            designation.LastModificationTime);

    public static void Apply(this Designation designation, DesignationRequest request)
    {
        designation.ApplyOrganizationScope(request);
        designation.Name = request.Name.Trim();
        designation.Code = request.Code.Trim().ToUpperInvariant();
        designation.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();
        designation.IsActive = request.IsActive;
    }
}
