using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Accounts;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Accounts.Controllers;

[Area("Accounts")]
[Authorize]
[RequireModule(ModuleKeys.Accounts)]
public sealed class ChartOfAccountsController : BaseController
{
    private readonly IChartOfAccountsService _chartOfAccounts;
    private readonly IPermissionService _permissions;
    private readonly IValidator<ChartOfAccountRequest> _validator;

    public ChartOfAccountsController(
        IChartOfAccountsService chartOfAccounts,
        IPermissionService permissions,
        IValidator<ChartOfAccountRequest> validator)
    {
        _chartOfAccounts = chartOfAccounts;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsChartOfAccounts, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("ChartOfAccountsIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsChartOfAccounts, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var accounts = await _chartOfAccounts.GetAllAsync(cancellationToken);
        return Json(accounts);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsChartOfAccounts, CrudAction.Read)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var account = await _chartOfAccounts.GetAsync(id, cancellationToken);
        return account is null ? NotFound() : Json(account);
    }

    [HttpPost]
    [RequirePermission(PageKeys.AccountsChartOfAccounts, CrudAction.Create)]
    public async Task<IActionResult> Create(
        ChartOfAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        ChartOfAccountDto created;
        try
        {
            created = await _chartOfAccounts.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new
        {
            success = true,
            message = "Account created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.AccountsChartOfAccounts, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        ChartOfAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _chartOfAccounts.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Account updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.AccountsChartOfAccounts, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _chartOfAccounts.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Account deleted." });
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

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.AccountsChartOfAccounts, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.AccountsChartOfAccounts, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.AccountsChartOfAccounts, CrudAction.Delete);
    }
}
