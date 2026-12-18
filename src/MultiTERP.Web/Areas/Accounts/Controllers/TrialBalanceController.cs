using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Accounts;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Accounts.Controllers;

[Area("Accounts")]
[Authorize]
[RequireModule(ModuleKeys.Accounts)]
public sealed class TrialBalanceController : BaseController
{
    private readonly ITrialBalanceService _trialBalance;

    public TrialBalanceController(ITrialBalanceService trialBalance)
    {
        _trialBalance = trialBalance;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsTrialBalance, CrudAction.Read)]
    public async Task<IActionResult> Index(
        DateTime? asOfDate,
        CancellationToken cancellationToken)
    {
        var model = await _trialBalance.GetPageAsync(
            new TrialBalanceFilter(asOfDate),
            cancellationToken);
        return View("TrialBalanceIndex", model);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsTrialBalance, CrudAction.Read)]
    public async Task<IActionResult> Rows(
        DateTime? asOfDate,
        CancellationToken cancellationToken)
    {
        var rows = await _trialBalance.GetRowsAsync(
            new TrialBalanceFilter(asOfDate),
            cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsTrialBalance, CrudAction.Read)]
    public async Task<IActionResult> Summary(
        DateTime? asOfDate,
        CancellationToken cancellationToken)
    {
        var summary = await _trialBalance.GetSummaryAsync(
            new TrialBalanceFilter(asOfDate),
            cancellationToken);
        return Json(summary);
    }
}
