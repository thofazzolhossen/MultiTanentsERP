using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MultiTERP.Application.Common.Exceptions;

namespace MultiTERP.Web.Filters;

/// <summary>Maps application exceptions to friendly MVC responses and preserves TempData messages.</summary>
public sealed class AppExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case ValidationAppException validation:
                SetError(context, string.Join(" ", validation.Errors));
                context.Result = new RedirectResult(GetReturnUrl(context.HttpContext));
                context.ExceptionHandled = true;
                break;

            case NotFoundException:
                context.Result = new NotFoundResult();
                context.ExceptionHandled = true;
                break;

            case ForbiddenException:
                context.Result = new ForbidResult();
                context.ExceptionHandled = true;
                break;

            case TenantNotResolvedException:
                SetError(context, context.Exception.Message);
                context.Result = new RedirectResult("/");
                context.ExceptionHandled = true;
                break;

            case OperationCanceledException
                when context.HttpContext.RequestAborted.IsCancellationRequested:
                context.Result = new EmptyResult();
                context.ExceptionHandled = true;
                break;
        }
    }

    private static void SetError(ExceptionContext context, string message)
    {
        var factory = context.HttpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>();
        var tempData = factory.GetTempData(context.HttpContext);
        tempData["Error"] = message;
    }

    private static string GetReturnUrl(HttpContext httpContext)
    {
        var referer = httpContext.Request.Headers.Referer.ToString();
        return string.IsNullOrWhiteSpace(referer) ? "/" : referer;
    }
}
