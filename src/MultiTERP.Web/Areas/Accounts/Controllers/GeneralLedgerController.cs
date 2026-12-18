using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Accounts;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Accounts.Controllers;

[Area("Accounts")]
[Authorize]
[RequireModule(ModuleKeys.Accounts)]
public sealed class GeneralLedgerController : BaseController
{
    private readonly IGeneralLedgerService _ledger;

    public GeneralLedgerController(IGeneralLedgerService ledger)
    {
        _ledger = ledger;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsGeneralLedger, CrudAction.Read)]
    public async Task<IActionResult> Index(
        Guid? accountId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var model = await _ledger.GetPageAsync(
                new GeneralLedgerFilter(accountId, fromDate, toDate),
                cancellationToken);
            return View("GeneralLedgerIndex", model);
        }
        catch (ValidationAppException exception)
        {
            var model = await _ledger.GetPageAsync(
                new GeneralLedgerFilter(null, null, null),
                cancellationToken);
            ModelState.AddModelError(string.Empty, string.Join(" ", exception.Errors));
            return View("GeneralLedgerIndex", model);
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsGeneralLedger, CrudAction.Read)]
    public async Task<IActionResult> Entries(
        Guid? accountId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var entries = await _ledger.GetEntriesAsync(
                new GeneralLedgerFilter(accountId, fromDate, toDate),
                cancellationToken);
            return Json(entries);
        }
        catch (ValidationAppException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join(" ", exception.Errors)
            });
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsGeneralLedger, CrudAction.Read)]
    public async Task<IActionResult> Summary(
        Guid? accountId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var summary = await _ledger.GetSummaryAsync(
                new GeneralLedgerFilter(accountId, fromDate, toDate),
                cancellationToken);
            return Json(summary);
        }
        catch (ValidationAppException exception)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join(" ", exception.Errors)
            });
        }
    }
}
