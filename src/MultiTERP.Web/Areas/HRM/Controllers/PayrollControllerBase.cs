using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Web.Controllers;

namespace MultiTERP.Web.Areas.HRM.Controllers;

public abstract class PayrollControllerBase : BaseController
{
    private readonly IPermissionService _permissions;

    protected PayrollControllerBase(IPermissionService permissions)
    {
        _permissions = permissions;
    }

    protected IActionResult ActionError(string message) =>
        BadRequest(new
        {
            success = false,
            message,
            errors = new Dictionary<string, string[]> { ["Form"] = [message] }
        });

    protected IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());
        return BadRequest(new { success = false, message = "Please fix the highlighted fields.", errors });
    }

    protected async Task SetActionFlagsAsync(string pageKey, CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(pageKey, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(pageKey, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(pageKey, CrudAction.Delete);
    }
}
