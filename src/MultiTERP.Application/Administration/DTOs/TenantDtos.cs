namespace MultiTERP.Application.Administration.DTOs;

public sealed record TenantDto(
    Guid Id,
    string Name,
    string Slug,
    bool IsActive,
    string? Plan,
    DateTime CreatedAtUtc,
    int UserCount,
    string? LogoPath);

public sealed class CreateTenantRequest
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Plan { get; set; } = "Standard";
    public string AdminDisplayName { get; set; } = string.Empty;
    public string AdminEmail { get; set; } = string.Empty;
    public string AdminPassword { get; set; } = string.Empty;
    public List<string> EnabledModules { get; set; } = [];
    public string? LogoPath { get; set; }
    public string? AdminProfileImagePath { get; set; }
}

public sealed class UpdateTenantRequest
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Plan { get; set; }
    public string? LogoPath { get; set; }
}

public sealed record PageAccessDto(
    string PageKey,
    string Name,
    string Route,
    string Description,
    string Section,
    string Subsection,
    bool IsEnabled);

public sealed record ModuleAccessDto(
    string ModuleKey,
    string Name,
    string Description,
    string Icon,
    bool IsEnabled,
    IReadOnlyList<PageAccessDto> Pages);

public sealed record TenantAccessDto(
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    bool IsActive,
    IReadOnlyList<ModuleAccessDto> Modules);

public sealed class SaveTenantAccessRequest
{
    public Guid TenantId { get; set; }
    public List<string> EnabledModules { get; set; } = [];
    public List<string> EnabledPages { get; set; } = [];
}

public sealed record ApplyModuleRequest(string ModuleKey, bool Enabled);
