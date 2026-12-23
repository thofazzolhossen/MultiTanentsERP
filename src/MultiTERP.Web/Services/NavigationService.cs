using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Web.Services;

public sealed record NavItem(string Text, string Url, string Icon, string Section = "", string Subsection = "");

public sealed record NavSection(string Title, IReadOnlyList<NavItem> Items);

public sealed class NavigationService
{
    private readonly IPermissionService _permissions;
    private readonly ICurrentUserService _currentUser;

    public NavigationService(IPermissionService permissions, ICurrentUserService currentUser)
    {
        _permissions = permissions;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<NavSection>> BuildAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId)
        {
            return [];
        }

        var snapshot = await _permissions.GetSnapshotAsync(userId, cancellationToken);
        var sections = new List<NavSection>();

        if (snapshot.IsHost)
        {
            foreach (var module in ModuleCatalog.HostModules)
            {
                var items = module.Pages
                    .Where(p => snapshot.Can(p.Key, CrudAction.Read))
                    .Where(p => !string.Equals(p.Route, "/", StringComparison.OrdinalIgnoreCase))
                    .Select(p => new NavItem(p.Name, p.Route, module.Icon, p.Section, p.Subsection))
                    .ToList();

                if (items.Count > 0)
                {
                    sections.Add(new NavSection(module.Name, items));
                }
            }

            return sections;
        }

        foreach (var module in ModuleCatalog.TenantModules)
        {
            if (!snapshot.IsModuleEnabled(module.Key))
            {
                continue;
            }

            var items = module.Pages
                .Where(p => snapshot.Can(p.Key, CrudAction.Read))
                .GroupBy(p => p.Route, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .Select(p => new NavItem(p.Name, p.Route, module.Icon, p.Section, p.Subsection))
                .ToList();

            if (items.Count > 0)
            {
                sections.Add(new NavSection(module.Name, items));
            }
        }

        return sections;
    }
}
