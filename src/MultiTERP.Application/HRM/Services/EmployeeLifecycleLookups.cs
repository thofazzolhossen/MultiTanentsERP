using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Services;

internal static class EmployeeLifecycleLookups
{
    public static async Task<EmployeeMovementLookupsDto> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var employees = await db.Employees
            .AsNoTracking()
            .OrderBy(e => e.EmployeeNo)
            .Select(e => new
            {
                e.Id,
                e.EmployeeNo,
                e.FirstName,
                e.MiddleName,
                e.LastName,
                e.BranchId,
                BranchName = e.Branch != null ? e.Branch.Name : null,
                e.DepartmentId,
                DepartmentName = e.Department != null ? e.Department.Name : null,
                e.SectionId,
                SectionName = e.Section != null ? e.Section.Name : null,
                e.DesignationId,
                DesignationName = e.DesignationRecord != null ? e.DesignationRecord.Name : e.Designation,
                e.JobGradeId,
                JobGradeName = e.JobGradeRecord != null ? e.JobGradeRecord.Name : null,
                e.MonthlySalary,
                e.EmploymentStatus,
                e.IsActive
            })
            .ToListAsync(cancellationToken);

        var branches = await db.Branches.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var departments = await db.Departments.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var sections = await db.Sections.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var designations = await db.Designations.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var jobGrades = await db.JobGrades.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var employeeOptions = employees
            .Select(e => new EmployeeMovementEmployeeDto(
                e.Id,
                e.EmployeeNo,
                string.Join(" ", new[] { e.FirstName, e.MiddleName, e.LastName }
                    .Where(part => !string.IsNullOrWhiteSpace(part))),
                e.BranchId,
                e.BranchName,
                e.DepartmentId,
                e.DepartmentName,
                e.SectionId,
                e.SectionName,
                e.DesignationId,
                e.DesignationName,
                e.JobGradeId,
                e.JobGradeName,
                e.MonthlySalary,
                e.EmploymentStatus,
                e.IsActive))
            .ToList();

        return new EmployeeMovementLookupsDto(
            employeeOptions,
            branches,
            departments,
            sections,
            designations,
            jobGrades);
    }
}
