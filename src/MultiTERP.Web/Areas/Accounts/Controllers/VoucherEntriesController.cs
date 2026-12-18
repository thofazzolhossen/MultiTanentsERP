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
public sealed class VoucherEntriesController : BaseController
{
    private readonly IVoucherEntriesService _vouchers;
    private readonly IPermissionService _permissions;
    private readonly IValidator<VoucherRequest> _validator;

    public VoucherEntriesController(
        IVoucherEntriesService vouchers,
        IPermissionService permissions,
        IValidator<VoucherRequest> validator)
    {
        _vouchers = vouchers;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        var model = await _vouchers.GetPageAsync(cancellationToken);
        return View("VoucherEntriesIndex", model);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var vouchers = await _vouchers.GetAllAsync(cancellationToken);
        return Json(vouchers);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Read)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var summary = await _vouchers.GetSummaryAsync(cancellationToken);
        return Json(summary);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Read)]
    public async Task<IActionResult> Accounts(CancellationToken cancellationToken)
    {
        var accounts = await _vouchers.GetAccountsAsync(cancellationToken);
        return Json(accounts);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Read)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var voucher = await _vouchers.GetAsync(id, cancellationToken);
        return voucher is null ? NotFound() : Json(voucher);
    }

    [HttpPost]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Create)]
    public async Task<IActionResult> Create(
        VoucherRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        VoucherDto created;
        try
        {
            created = await _vouchers.CreateAsync(request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new
        {
            success = true,
            message = "Voucher created.",
            data = created
        });
    }

    [HttpPost]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        VoucherRequest request,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        try
        {
            await _vouchers.UpdateAsync(id, request, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Voucher updated." });
    }

    [HttpPost]
    [RequirePermission(PageKeys.AccountsVoucherEntry, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _vouchers.DeleteAsync(id, cancellationToken);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Voucher deleted." });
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
        ViewBag.CanCreate = snapshot.Can(PageKeys.AccountsVoucherEntry, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.AccountsVoucherEntry, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.AccountsVoucherEntry, CrudAction.Delete);
    }
}
