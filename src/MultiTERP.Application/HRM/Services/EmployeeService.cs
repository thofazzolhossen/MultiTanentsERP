using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeService : IEmployeeService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService? _currentUser;
    private readonly IDateTimeProvider? _clock;

    public EmployeeService(
        IApplicationDbContext db,
        ICurrentUserService? currentUser = null,
        IDateTimeProvider? clock = null)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await (
            from employee in _db.Employees.AsNoTracking()
            join department in _db.Departments.AsNoTracking()
                on employee.DepartmentId equals department.Id into departments
            from department in departments.DefaultIfEmpty()
            orderby employee.FirstName, employee.LastName
            select new { Employee = employee, DepartmentName = department == null ? null : department.Name }
        ).ToListAsync(cancellationToken);

        return rows.Select(r => r.Employee.ToDto(r.DepartmentName)).ToList();
    }

    public async Task<EmployeeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await (
            from employee in _db.Employees.AsNoTracking()
            join department in _db.Departments.AsNoTracking()
                on employee.DepartmentId equals department.Id into departments
            from department in departments.DefaultIfEmpty()
            where employee.Id == id
            select new { Employee = employee, DepartmentName = department == null ? null : department.Name }
        ).FirstOrDefaultAsync(cancellationToken);

        return row?.Employee.ToDto(row.DepartmentName);
    }

    public async Task<EmployeeDto> CreateAsync(EmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var employeeNo = request.EmployeeNo.Trim();
        var duplicate = await _db.Employees.AnyAsync(e => e.EmployeeNo == employeeNo, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Employee number '{employeeNo}' already exists.");
        }

        await EnsureDepartmentExistsAsync(request.DepartmentId, cancellationToken);

        var now = _clock?.UtcNow ?? DateTime.UtcNow;
        var employee = new Employee();
        employee.Apply(request);

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(cancellationToken);

        if (employee.MonthlySalary.HasValue)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                employee.MonthlySalary,
                _currentUser,
                now,
                cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var departmentName = await GetDepartmentNameAsync(employee.DepartmentId, cancellationToken);
        return employee.ToDto(departmentName);
    }

    public async Task UpdateAsync(Guid id, EmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), id);

        var employeeNo = request.EmployeeNo.Trim();
        var duplicate = await _db.Employees
            .AnyAsync(e => e.EmployeeNo == employeeNo && e.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Employee number '{employeeNo}' already exists.");
        }

        await EnsureDepartmentExistsAsync(request.DepartmentId, cancellationToken);

        var previousSalary = employee.MonthlySalary;
        employee.Apply(request);
        if (employee.MonthlySalary != previousSalary && employee.MonthlySalary.HasValue)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                employee.MonthlySalary,
                _currentUser,
                _clock?.UtcNow ?? DateTime.UtcNow,
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), id);

        employee.IsActive = false;
        _db.Employees.Remove(employee);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureDepartmentExistsAsync(Guid? departmentId, CancellationToken cancellationToken)
    {
        if (departmentId is null)
        {
            return;
        }

        var exists = await _db.Departments.AnyAsync(d => d.Id == departmentId, cancellationToken);
        if (!exists)
        {
            throw new ValidationAppException("Select a department that belongs to your tenant.");
        }
    }

    private async Task<string?> GetDepartmentNameAsync(Guid? departmentId, CancellationToken cancellationToken)
    {
        if (departmentId is null)
        {
            return null;
        }

        return await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == departmentId)
            .Select(d => d.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
