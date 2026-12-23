using MultiTERP.Application.Common.Models;

namespace MultiTERP.Application.Administration.DTOs;

public sealed record UserDto(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    bool IsHost,
    IReadOnlyList<string> Roles,
    DateTime CreatedAtUtc,
    string? ProfileImagePath);

public sealed class CreateTenantUserRequest
{
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool IsTenantAdmin { get; set; }
    public string? ProfileImagePath { get; set; }
}

public sealed class UpdateTenantUserRequest
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Password { get; set; }
    public bool IsTenantAdmin { get; set; }
    public string? ProfileImagePath { get; set; }
}

public sealed class PagePermissionInput
{
    public string PageKey { get; set; } = string.Empty;
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
}

public sealed class SaveUserPermissionsRequest
{
    public Guid UserId { get; set; }
    public List<PagePermissionInput> Rows { get; set; } = [];
}

public sealed record PermissionRowDto(
    string ModuleKey,
    string ModuleName,
    string Section,
    string Subsection,
    string PageKey,
    string PageName,
    CrudPermission Direct,
    CrudPermission Inherited,
    CrudPermission Effective,
    bool IsAdminOnly = false);

public sealed record PermissionMatrixDto(
    Guid UserId,
    string DisplayName,
    string Email,
    bool IsTenantAdmin,
    IReadOnlyList<PermissionRowDto> Rows);

public sealed record AuthenticatedUser(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsHost,
    Guid? TenantId,
    string? TenantSlug,
    string? TenantName,
    IReadOnlyList<string> Roles,
    string? ProfileImagePath);

public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? TenantSlug { get; set; }
    public bool RememberMe { get; set; }
}
