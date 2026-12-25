using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class PayrollProcessingController : PayrollControllerBase
{
    private readonly IPayrollProcessingService _processing;
    private readonly IValidator<PayrollRunRequest> _validator;

    public PayrollProcessingController(
        IPayrollProcessingService processing,
        IPermissionService permissions,
        IValidator<PayrollRunRequest> validator)
        : base(permissions)
    {
        _processing = processing;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(PageKeys.HrmPayrollProcessing, cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Read)]
    public async Task<IActionResult> List(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken) =>
        Json(await _processing.GetRunsAsync(status, payYear, payMonth, branchId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Read)]
    public async Task<IActionResult> Run(Guid id, CancellationToken cancellationToken)
    {
        var run = await _processing.GetRunAsync(id, cancellationToken);
        return run is null ? NotFound() : Json(run);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Read)]
    public async Task<IActionResult> Lines(Guid? runId, CancellationToken cancellationToken) =>
        Json(await _processing.GetLinesAsync(runId, cancellationToken));

    [HttpGet]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken) =>
        Json(await _processing.GetLookupsAsync(cancellationToken));

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Create)]
    public async Task<IActionResult> Create(PayrollRunRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            var created = await _processing.CreateRunAsync(request, cancellationToken);
            return Json(new { success = true, message = "Payroll run created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Update)]
    public async Task<IActionResult> Process(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var processed = await _processing.ProcessRunAsync(id, cancellationToken);
            return Json(new
            {
                success = true,
                message = $"Payroll processed for {processed.EmployeeCount} employee(s).",
                data = processed
            });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmPayrollProcessing, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _processing.DeleteRunAsync(id, cancellationToken);
            return Json(new { success = true, message = "Payroll run deleted." });
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }
    }
}
