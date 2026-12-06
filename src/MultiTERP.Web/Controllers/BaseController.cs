using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Web.Extensions;

namespace MultiTERP.Web.Controllers;

public abstract class BaseController : Controller
{
    protected Guid CurrentUserId =>
        User.GetUserId() ?? throw new UnauthorizedAccessException("No authenticated user.");

    protected Guid? CurrentTenantId => User.GetTenantId();

    protected bool IsHostUser => User.IsHost();

    protected async Task<bool> ValidateAsync<T>(
        FluentValidation.IValidator<T> validator,
        T model,
        CancellationToken cancellationToken = default)
    {
        var result = await validator.ValidateAsync(model, cancellationToken);
        foreach (var failure in result.Errors)
        {
            ModelState.AddModelError(failure.PropertyName, failure.ErrorMessage);
        }

        return result.IsValid;
    }
}
