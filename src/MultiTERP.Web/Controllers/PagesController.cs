using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Web.Models;
using MultiTERP.Web.Services;

namespace MultiTERP.Web.Controllers;

/// <summary>
/// Module directory: lists every accessible module and its pages grouped by
/// section. The selected module is switchable through a dropdown and is
/// remembered between visits.
/// </summary>
[Authorize]
public sealed class PagesController : BaseController
{
    private const string ModuleCookieName = "mt.pages.module";

    private readonly NavigationService _navigation;

    public PagesController(NavigationService navigation)
    {
        _navigation = navigation;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? module, CancellationToken cancellationToken)
    {
        var modules = await _navigation.BuildModulesAsync(cancellationToken);
        var rememberedKey = Request.Cookies[ModuleCookieName];

        var selected = modules.FirstOrDefault(m => string.Equals(m.Key, module?.Trim(), StringComparison.OrdinalIgnoreCase))
                       ?? modules.FirstOrDefault(m => string.Equals(m.Key, rememberedKey, StringComparison.OrdinalIgnoreCase))
                       ?? modules.FirstOrDefault();

        if (selected is not null && !string.Equals(rememberedKey, selected.Key, StringComparison.OrdinalIgnoreCase))
        {
            Response.Cookies.Append(ModuleCookieName, selected.Key, new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(30),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps,
                Path = "/"
            });
        }

        return View(new PagesIndexViewModel
        {
            Modules = modules,
            SelectedModule = selected
        });
    }
}
