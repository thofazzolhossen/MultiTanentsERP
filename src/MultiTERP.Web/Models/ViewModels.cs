using MultiTERP.Application.Administration.DTOs;
using MultiTERP.Application.Common.Models;
using MultiTERP.Web.Services;

namespace MultiTERP.Web.Models;

public sealed class PagesIndexViewModel
{
    public required IReadOnlyList<NavModule> Modules { get; init; }
    public NavModule? SelectedModule { get; init; }
}

public sealed class LoginViewModel
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? TenantSlug { get; set; }
    public bool RememberMe { get; set; } = true;
    public string? ReturnUrl { get; set; }
}

public sealed class DashboardViewModel
{
    public required UserAccessSnapshot Access { get; init; }
    public string? TenantName { get; set; }
    public int TenantCount { get; set; }
    public int ActiveTenantCount { get; set; }
}

public sealed class PermissionEditViewModel
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsTenantAdmin { get; set; }
    public List<PermissionRowViewModel> Rows { get; set; } = [];
}

public sealed class PermissionRowViewModel
{
    public string ModuleName { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string Subsection { get; set; } = string.Empty;
    public string PageKey { get; set; } = string.Empty;
    public string PageName { get; set; } = string.Empty;
    public bool IsAdminOnly { get; set; }
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public bool InheritedCreate { get; set; }
    public bool InheritedRead { get; set; }
    public bool InheritedUpdate { get; set; }
    public bool InheritedDelete { get; set; }
    public bool EffectiveCreate { get; set; }
    public bool EffectiveRead { get; set; }
    public bool EffectiveUpdate { get; set; }
    public bool EffectiveDelete { get; set; }
}
