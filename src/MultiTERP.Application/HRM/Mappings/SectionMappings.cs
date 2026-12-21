using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class SectionMappings
{
    public static SectionDto ToDto(this Section section, string? departmentName) =>
        new(
            section.Id,
            section.DepartmentId,
            departmentName,
            section.Name,
            section.Code,
            section.Description,
            section.IsActive,
            section.CreationTime,
            section.LastModificationTime);

    public static void Apply(this Section section, SectionRequest request)
    {
        section.DepartmentId = request.DepartmentId;
        section.Name = request.Name.Trim();
        section.Code = request.Code.Trim().ToUpperInvariant();
        section.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();
        section.IsActive = request.IsActive;
    }
}
