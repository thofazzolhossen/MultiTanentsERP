using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class ShiftMappings
{
    public static ShiftDto ToDto(this Shift shift) =>
        new(
            shift.Id,
            shift.Name,
            shift.Code,
            shift.StartTime,
            shift.EndTime,
            shift.Description,
            shift.IsActive,
            shift.CreationTime,
            shift.LastModificationTime);

    public static void Apply(this Shift shift, ShiftRequest request, TimeSpan startTime, TimeSpan endTime)
    {
        shift.ApplyOrganizationScope(request);
        shift.Name = request.Name.Trim();
        shift.Code = request.Code.Trim().ToUpperInvariant();
        shift.StartTime = startTime;
        shift.EndTime = endTime;
        shift.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();
        shift.IsActive = request.IsActive;
    }
}
