using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class AttendanceMachineMappings
{
    public static EmployeeBiometricMappingDto ToDto(this EmployeeBiometricMapping entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            DailyAttendanceMappings.EmployeeFullName(entity.Employee),
            entity.BiometricId,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);
}
