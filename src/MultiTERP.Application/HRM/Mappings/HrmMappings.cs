using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class HrmMappings
{
    public static DepartmentDto ToDto(this Department department, int employeeCount) =>
        new(department.Id, department.Name, department.Code, department.Description, employeeCount,
            department.IsActive, department.CreationTime, department.LastModificationTime);

    public static EmployeeDto ToDto(this Employee employee, string? departmentName) =>
        new(employee.Id, employee.EmployeeNo, employee.FirstName, employee.LastName,
            employee.Email, employee.Designation, employee.DepartmentId, departmentName,
            employee.JoinedOn, employee.MonthlySalary, employee.IsActive);

    public static void Apply(this Department department, DepartmentRequest request)
    {
        department.Name = request.Name.Trim();
        department.Code = request.Code.Trim().ToUpperInvariant();
        department.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();
        department.IsActive = request.IsActive;
    }

    public static void Apply(this Employee employee, EmployeeRequest request)
    {
        employee.EmployeeNo = request.EmployeeNo.Trim();
        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = request.Email.Trim();
        employee.Designation = request.Designation?.Trim();
        employee.DepartmentId = request.DepartmentId;
        employee.JoinedOn = request.JoinedOn.Date;
        employee.MonthlySalary = request.MonthlySalary.HasValue
            ? Math.Round(request.MonthlySalary.Value, 2, MidpointRounding.AwayFromZero)
            : null;
        employee.IsActive = request.IsActive;
    }
}
