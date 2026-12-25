using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Models;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Web.Services;

public sealed record NavItem(string Text, string Url, string Icon, string Section = "", string Subsection = "");

public sealed record NavSection(string Title, IReadOnlyList<NavItem> Items);

/// <summary>A single accessible page shown in the module directory.</summary>
public sealed record NavPage(
    string Key,
    string Name,
    string Route,
    string Description,
    string Section,
    string Subsection,
    bool AdminOnly);

/// <summary>An accessible module and the pages the current user may read inside it.</summary>
public sealed record NavModule(
    string Key,
    string Name,
    string Description,
    string Area,
    string Icon,
    IReadOnlyList<NavPage> Pages);

public sealed class NavigationService
{
    private readonly IPermissionService _permissions;
    private readonly ICurrentUserService _currentUser;

    public NavigationService(IPermissionService permissions, ICurrentUserService currentUser)
    {
        _permissions = permissions;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Returns only the modules (and pages) the signed-in user can actually read.
    /// The root dashboard route ("/") is excluded because it is linked separately.
    /// </summary>
    public async Task<IReadOnlyList<NavModule>> BuildModulesAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId)
        {
            return [];
        }

        var snapshot = await _permissions.GetSnapshotAsync(userId, cancellationToken);
        var modules = new List<NavModule>();

        if (snapshot.IsHost)
        {
            foreach (var module in ModuleCatalog.HostModules)
            {
                AddModule(modules, module, BuildPages(module, snapshot));
            }

            return modules;
        }

        foreach (var module in ModuleCatalog.TenantModules)
        {
            if (!snapshot.IsModuleEnabled(module.Key))
            {
                continue;
            }

            AddModule(modules, module, BuildPages(module, snapshot));
        }

        return modules;
    }

    public async Task<IReadOnlyList<NavSection>> BuildAsync(CancellationToken cancellationToken = default)
    {
        var modules = await BuildModulesAsync(cancellationToken);

        return modules
            .Select(module => new NavSection(
                module.Name,
                module.Pages
                    .Select(page => new NavItem(page.Name, page.Route, module.Icon, page.Section, page.Subsection))
                    .ToList()))
            .ToList();
    }

    private static IReadOnlyList<NavPage> BuildPages(ModuleDefinition module, UserAccessSnapshot snapshot)
    {
        return module.Pages
            .Where(page => snapshot.Can(page.Key, CrudAction.Read))
            .Where(page => !string.Equals(page.Route, "/", StringComparison.OrdinalIgnoreCase))
            .GroupBy(page => page.Route, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Select(page => new NavPage(
                page.Key,
                page.Name,
                page.Route,
                page.Description,
                page.Section ?? string.Empty,
                page.Subsection ?? string.Empty,
                page.AdminOnly))
            .ToList();
    }

    private static void AddModule(List<NavModule> modules, ModuleDefinition module, IReadOnlyList<NavPage> pages)
    {
        if (pages.Count == 0)
        {
            return;
        }

        modules.Add(new NavModule(
            module.Key,
            module.Name,
            module.Description,
            module.Area,
            module.Icon,
            pages));
    }
}
