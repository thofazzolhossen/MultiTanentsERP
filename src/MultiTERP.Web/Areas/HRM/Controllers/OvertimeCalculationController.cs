using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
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
public sealed class OvertimeCalculationController : BaseController
{
    private readonly IOvertimeCalculationService _calculations;
    private readonly IPermissionService _permissions;
    private readonly IValidator<OvertimeCalculationRequest> _validator;

    public OvertimeCalculationController(
        IOvertimeCalculationService calculations,
        IPermissionService permissions,
        IValidator<OvertimeCalculationRequest> validator)
    {
        _calculations = calculations;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeCalculation, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeCalculation, CrudAction.Read)]
    public async Task<IActionResult> List(
        DateTime? fromDate,
        DateTime? toDate,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        var rows = await _calculations.GetAllAsync(fromDate, toDate, employeeId, cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmOvertimeCalculation, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _calculations.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmOvertimeCalculation, CrudAction.Update)]
    public async Task<IActionResult> Calculate(
        OvertimeCalculationRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        OvertimeCalculationResultDto result;
        try
        {
            result = await _calculations.CalculateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = result.Message, data = result });
    }

    private IActionResult ActionError(string message) =>
        BadRequest(new
        {
            success = false,
            message,
            errors = new Dictionary<string, string[]> { ["Form"] = [message] }
        });

    private IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

        return BadRequest(new { success = false, message = "Please fix the highlighted fields.", errors });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmOvertimeCalculation, CrudAction.Update);
    }
}
