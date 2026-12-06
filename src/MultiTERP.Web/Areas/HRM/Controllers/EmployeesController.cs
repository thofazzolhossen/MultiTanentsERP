using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class EmployeesController : BaseController
{
    private readonly IEmployeeService _employees;
    private readonly IDepartmentService _departments;
    private readonly IPermissionService _permissions;
    private readonly IValidator<EmployeeRequest> _validator;

    public EmployeesController(
        IEmployeeService employees,
        IDepartmentService departments,
        IPermissionService permissions,
        IValidator<EmployeeRequest> validator)
    {
        _employees = employees;
        _departments = departments;
        _permissions = permissions;
        _validator = validator;
    }

    [RequirePermission(PageKeys.HrmEmployees, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmEmployees, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmEmployees, CrudAction.Update);

        var employees = await _employees.GetAllAsync(cancellationToken);
        return View(employees);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployees, CrudAction.Create)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadDepartmentsAsync(cancellationToken);
        return View(new EmployeeRequest());
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployees, CrudAction.Create)]
    public async Task<IActionResult> Create(EmployeeRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            await LoadDepartmentsAsync(cancellationToken);
            return View(model);
        }

        await _employees.CreateAsync(model, cancellationToken);
        TempData["Success"] = "Employee created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployees, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var employee = await _employees.GetAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        await LoadDepartmentsAsync(cancellationToken);
        return View(new EmployeeRequest
        {
            EmployeeNo = employee.EmployeeNo,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            Designation = employee.Designation,
            DepartmentId = employee.DepartmentId,
            JoinedOn = employee.JoinedOn,
            MonthlySalary = employee.MonthlySalary,
            IsActive = employee.IsActive
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployees, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, EmployeeRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            await LoadDepartmentsAsync(cancellationToken);
            return View(model);
        }

        await _employees.UpdateAsync(id, model, cancellationToken);
        TempData["Success"] = "Employee updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDepartmentsAsync(CancellationToken cancellationToken)
    {
        ViewBag.Departments = await _departments.GetAllAsync(cancellationToken);
    }
}
