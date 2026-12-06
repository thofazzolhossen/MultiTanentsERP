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
public sealed class DepartmentsController : BaseController
{
    private readonly IDepartmentService _departments;
    private readonly IPermissionService _permissions;
    private readonly IValidator<DepartmentRequest> _validator;

    public DepartmentsController(
        IDepartmentService departments,
        IPermissionService permissions,
        IValidator<DepartmentRequest> validator)
    {
        _departments = departments;
        _permissions = permissions;
        _validator = validator;
    }

    [RequirePermission(PageKeys.HrmDepartments, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmDepartments, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmDepartments, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmDepartments, CrudAction.Delete);

        var departments = await _departments.GetAllAsync(cancellationToken);
        return View(departments);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDepartments, CrudAction.Create)]
    public IActionResult Create() => View(new DepartmentRequest());

    [HttpPost]
    [RequirePermission(PageKeys.HrmDepartments, CrudAction.Create)]
    public async Task<IActionResult> Create(DepartmentRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _departments.CreateAsync(model, cancellationToken);
        TempData["Success"] = "Department created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmDepartments, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var department = await _departments.GetAsync(id, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        return View(new DepartmentRequest
        {
            Name = department.Name,
            Code = department.Code,
            Description = department.Description
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmDepartments, CrudAction.Update)]
    public async Task<IActionResult> Edit(Guid id, DepartmentRequest model, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, model, cancellationToken))
        {
            return View(model);
        }

        await _departments.UpdateAsync(id, model, cancellationToken);
        TempData["Success"] = "Department updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmDepartments, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _departments.DeleteAsync(id, cancellationToken);
        TempData["Success"] = "Department deleted.";
        return RedirectToAction(nameof(Index));
    }
}
