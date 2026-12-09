using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Web.Extensions;

namespace MultiTERP.Web.Filters;

/// <summary>
/// Page-level CRUD gate. Example: [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Update)].
/// The effective permission already includes the host's tenant module/page grant.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    public RequirePermissionAttribute(string pageKey, CrudAction action)
    {
        PageKey = pageKey;
        Action = action;
    }

    public string PageKey { get; }
    public CrudAction Action { get; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        var userId = context.HttpContext.User.GetUserId();
        if (userId is null)
        {
            context.Result = new ForbidResult();
            return;
        }

        var permissions = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
        var allowed = await permissions.HasPermissionAsync(userId.Value, PageKey, Action, context.HttpContext.RequestAborted);

        if (!allowed)
        {
            context.Result = new ForbidResult();
        }
    }
}

/// <summary>
/// Module gate. Host users can only enter host modules; tenant users can only enter
/// modules the host enabled for their tenant.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequireModuleAttribute : Attribute, IAsyncAuthorizationFilter
{
    public RequireModuleAttribute(string moduleKey)
    {
        ModuleKey = moduleKey;
    }

    public string ModuleKey { get; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        var userId = context.HttpContext.User.GetUserId();
        if (userId is null)
        {
            context.Result = new ForbidResult();
            return;
        }

        var permissions = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
        var enabled = await permissions.IsModuleEnabledAsync(userId.Value, ModuleKey, context.HttpContext.RequestAborted);

        if (!enabled)
        {
            context.Result = new ForbidResult();
        }
    }
}
