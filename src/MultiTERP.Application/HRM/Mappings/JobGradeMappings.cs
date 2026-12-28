using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class JobGradeMappings
{
    public static JobGradeDto ToDto(this JobGrade grade) =>
        new(
            grade.Id,
            grade.Name,
            grade.Code,
            grade.Description,
            grade.IsActive,
            grade.CreationTime,
            grade.LastModificationTime);

    public static void Apply(this JobGrade grade, JobGradeRequest request)
    {
        grade.ApplyOrganizationScope(request);
        grade.Name = request.Name.Trim();
        grade.Code = request.Code.Trim().ToUpperInvariant();
        grade.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();
        grade.IsActive = request.IsActive;
    }
}
