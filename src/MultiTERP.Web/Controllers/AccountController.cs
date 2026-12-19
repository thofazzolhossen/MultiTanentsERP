using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Shared.Constants;
using MultiTERP.Web.Models;
using AuthService = MultiTERP.Application.Administration.Interfaces.IAuthenticationService;

namespace MultiTERP.Web.Controllers;

public sealed class AccountController : BaseController
{
    private readonly AuthService _authentication;
    private readonly IValidator<LoginRequest> _validator;

    public AccountController(AuthService authentication, IValidator<LoginRequest> validator)
    {
        _authentication = authentication;
        _validator = validator;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null, string? reason = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        if (reason == "tenant-inactive")
        {
            TempData["Error"] = "That tenant is suspended. Contact the platform administrator.";
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        var request = new LoginRequest
        {
            Email = model.Email,
            Password = model.Password,
            TenantSlug = model.TenantSlug,
            RememberMe = model.RememberMe
        };

        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return View(model);
        }

        var user = await _authentication.ValidateCredentialsAsync(request, cancellationToken);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid credentials, tenant code, or suspended account.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(AppClaimTypes.DisplayName, user.DisplayName),
            new(AppClaimTypes.IsHost, user.IsHost ? "true" : "false")
        };

        if (user.TenantId is Guid tenantId)
        {
            claims.Add(new Claim(AppClaimTypes.TenantId, tenantId.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(user.TenantSlug))
        {
            claims.Add(new Claim(AppClaimTypes.TenantSlug, user.TenantSlug));
        }

        if (!string.IsNullOrWhiteSpace(user.TenantName))
        {
            claims.Add(new Claim(AppClaimTypes.TenantName, user.TenantName));
        }

        if (!string.IsNullOrWhiteSpace(user.ProfileImagePath))
        {
            claims.Add(new Claim(AppClaimTypes.ProfileImagePath, user.ProfileImagePath));
        }

        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return user.IsHost
            ? RedirectToAction("Index", "Tenants", new { area = "Administration" })
            : RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
