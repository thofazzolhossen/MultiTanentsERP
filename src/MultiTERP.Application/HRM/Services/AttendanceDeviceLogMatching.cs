using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Shared employee matching rules for device logs. Explicit employee IDs win,
/// then the tenant's biometric ID mapping, then the employee number.
/// </summary>
internal static class AttendanceDeviceLogMatching
{
    public static Dictionary<string, Employee> BuildByBiometricId(
        IEnumerable<EmployeeBiometricMapping> mappings,
        IReadOnlyDictionary<Guid, Employee> employeesById)
    {
        var lookup = new Dictionary<string, Employee>(StringComparer.OrdinalIgnoreCase);

        foreach (var mapping in mappings)
        {
            if (string.IsNullOrWhiteSpace(mapping.BiometricId) ||
                !employeesById.TryGetValue(mapping.EmployeeId, out var employee))
            {
                continue;
            }

            lookup[Normalize(mapping.BiometricId)!] = employee;
        }

        return lookup;
    }

    public static Dictionary<string, Employee> BuildByEmployeeNo(IEnumerable<Employee> employees)
    {
        var lookup = new Dictionary<string, Employee>(StringComparer.OrdinalIgnoreCase);

        foreach (var employee in employees)
        {
            if (string.IsNullOrWhiteSpace(employee.EmployeeNo))
            {
                continue;
            }

            lookup[Normalize(employee.EmployeeNo)!] = employee;
        }

        return lookup;
    }

    public static Employee? Resolve(
        AttendanceDeviceLog log,
        IReadOnlyDictionary<Guid, Employee> employeesById,
        IReadOnlyDictionary<string, Employee> employeesByNo,
        IReadOnlyDictionary<string, Employee> employeesByBiometricId)
    {
        if (log.EmployeeId.HasValue &&
            employeesById.TryGetValue(log.EmployeeId.Value, out var byId))
        {
            return byId;
        }

        var biometricKey = Normalize(log.BiometricId);
        if (biometricKey is not null &&
            employeesByBiometricId.TryGetValue(biometricKey, out var byBiometric))
        {
            return byBiometric;
        }

        var employeeNoKey = Normalize(log.EmployeeNo);
        if (employeeNoKey is not null &&
            employeesByNo.TryGetValue(employeeNoKey, out var byNo))
        {
            return byNo;
        }

        return null;
    }

    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
