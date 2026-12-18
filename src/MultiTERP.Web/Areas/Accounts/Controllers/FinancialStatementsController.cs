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
public sealed class FinancialStatementsController : BaseController
{
    private readonly IFinancialStatementsService _statements;

    public FinancialStatementsController(IFinancialStatementsService statements)
    {
        _statements = statements;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsFinancialStatements, CrudAction.Read)]
    public async Task<IActionResult> Index(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var model = await _statements.GetPageAsync(
                new FinancialStatementFilter(fromDate, toDate),
                cancellationToken);
            return View("FinancialStatementsIndex", model);
        }
        catch (ValidationAppException exception)
        {
            var model = await _statements.GetPageAsync(
                new FinancialStatementFilter(null, null),
                cancellationToken);
            ModelState.AddModelError(string.Empty, string.Join(" ", exception.Errors));
            return View("FinancialStatementsIndex", model);
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.AccountsFinancialStatements, CrudAction.Read)]
    public async Task<IActionResult> IncomeStatement(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var report = await _statements.GetIncomeStatementAsync(
                new FinancialStatementFilter(fromDate, toDate),
                cancellationToken);
            return Json(report);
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
    [RequirePermission(PageKeys.AccountsFinancialStatements, CrudAction.Read)]
    public async Task<IActionResult> BalanceSheet(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var report = await _statements.GetBalanceSheetAsync(
                new FinancialStatementFilter(fromDate, toDate),
                cancellationToken);
            return Json(report);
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
    [RequirePermission(PageKeys.AccountsFinancialStatements, CrudAction.Read)]
    public async Task<IActionResult> Summary(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var summary = await _statements.GetSummaryAsync(
                new FinancialStatementFilter(fromDate, toDate),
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
