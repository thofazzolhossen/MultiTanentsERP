# Multi-tenant permissions

This document describes the exact model, tables, flows and edge cases.

## Actors

| Actor | Identified by | Powers |
|---|---|---|
| **Host admin** | `AppUser.IsHost = true`, no `TenantId`, claim `is_host=true` | Create/suspend tenants; grant modules/pages to one tenant or all tenants |
| **Tenant admin** | Role `Tenant Admin` | Create users in own tenant; grant C/R/U/D per user/page |
| **Tenant user** | Role `Tenant User` (or custom role) | Only effective permissions |

Host and tenant consoles are separated by policy + page grants. A host user cannot open tenant CRM/HRM pages, because the host snapshot only contains `IsHostOnly` module pages. A tenant user cannot open host pages because those pages are absent from the tenant snapshot (and the controller requires the `HostOnly` policy).

## Tables

| Entity | Scope | Purpose |
|---|---|---|
| `Tenant` | host | Workspace, slug, active flag, optional per-tenant connection string |
| `AppUser` | host or tenant | `TenantId` null + `IsHost` true = host user |
| `AppRole` / `UserRole` | tenant | Role baseline for grants |
| `TenantModule` | tenant | Host grant: module on/off |
| `TenantPage` | tenant | Host grant: page on/off (only effective when module is on) |
| `RolePermission` | tenant | Role C/R/U/D per page |
| `UserPermission` | tenant | Direct user C/R/U/D per page |
| `AuditLog` | host/tenant | Permission and provisioning trail |

`CrudAction` is a `[Flags]` enum: `Create = 1`, `Read = 2`, `Update = 4`, `Delete = 8`, `Full = 15`. Grants store four booleans and convert to flags for efficient unioning.

## Host flow — page/module access

Page: **Administration → Tenants → Modules & pages**

```
TenantModule (CRM = on)
   └── TenantPage (CRM.CustomerTypes = on)

TenantModule (HRM = on)
   └── TenantPage (HRM.Employees     = on)
   └── TenantPage (HRM.Departments   = off)
```

Rules:

1. A page is host-enabled only if **module** and **page** are both on.
2. Turning a module off hides all of its pages without deleting prior tenant grants.
3. **Apply to all tenants** upserts the module and every page for all active tenants in one operation.
4. New tenants receive `TenantModule`/`TenantPage` rows from the selected modules at creation; no lazy defaults.
5. `TenantPage.PageKey` is validated against `ModuleCatalog` in the UI; unknown keys are ignored by the save loop.

## Tenant flow — user CRUD

Page: **Administration → Users → Permissions**

For each host-enabled page the tenant admin sees four checkboxes plus two read-only columns:

| Column | Meaning |
|---|---|
| C/R/U/D checkboxes | Direct `UserPermission` grant |
| Inherited | Union of role permissions (`RolePermission`) |
| Effective | Host page grant ∩ (direct ∪ inherited), or Full for Tenant Admin |

### Effective access algorithm

```
if user.IsHost:
    effective(page) = Full if page is a host page, else None

if !tenantModuleEnabled(page.module): effective(page) = None
if !tenantPageEnabled(page):          effective(page) = None
if user has role "Tenant Admin":      effective(page) = Full
else:
    effective(page) = union(UserPermission(page), RolePermission(roles, page))
```

Saving the matrix on a page that is **not** host-enabled is rejected by the service (`ValidationAppException`), so a tenant admin cannot escalate beyond host grants.

### Tenant admin status

Tenant Admin is a system role by name (`SystemRoleNames.TenantAdmin`). The check is intentionally dynamic: if the host later enables a new page, the tenant admin immediately has full access to it without reseeding role permissions.

## Isolation guarantees

1. **Read isolation** — every tenant aggregate implements `ITenantEntity` or declares an explicit global query filter; setting no tenant returns no tenant rows.
2. **Write isolation** — the audit interceptor assigns the ambient tenant on insert and throws when a tenant entity has no tenant. Cross-tenant ID guessing cannot read or update: `Find/FirstOrDefault` is filtered too.
3. **Host isolation** — host context bypasses filters for host management queries, but host controllers are host-only and the host snapshot excludes tenant pages. There is no accidental "host browses all tenant CRM" screen.
4. **Login isolation** — the login query uses `IgnoreQueryFilters` deliberately, requires the tenant code for tenant users, and checks tenant active status. Tenant code is part of the credential scope.
5. **Suspension** — deactivating a tenant blocks new logins and signs out existing cookies on the next request.

## Authorization surface

| Mechanism | Where | What it protects |
|---|---|---|
| `[Authorize(Policy = HostOnly)]` | Host controllers | Tenant users cannot reach host console |
| `[RequireModule("CRM")]` | Area controllers | Module disabled by host |
| `[RequirePermission(page, action)]` | Actions | C/R/U/D per page |
| `NavigationService` | Layout | Hides links the user cannot use |
| EF query filters | DbContext | Cross-tenant data leak |
| Interceptor | SaveChanges | Missing tenant / soft delete |
| Service checks | Access services | Actor cannot manage another tenant's users |

## Adding a permission-controlled action

```csharp
[HttpPost]
[RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Delete)]
public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
{
    await _customerTypes.DeleteAsync(id, ct);
    return RedirectToAction(nameof(Index));
}
```

If the page key does not exist in `ModuleCatalog`, the host cannot enable it and the tenant cannot grant it — so the action is effectively unreachable. Add pages to the catalog first.

## Known constraints / next steps

- The permission snapshot is cached per request only. At very high scale, add a distributed cache keyed by `userId + tenantId` and invalidate on `UserPermissionsChangedEvent` / `TenantAccessChangedEvent`.
- Role management UI is read-only in this starter (roles are seeded and selected at user creation). The entities and union logic already support custom role matrices.
- `Tenant.ConnectionString` is modelled but not used. Implement DB-per-tenant when a tenant needs physical isolation.
- Soft delete is applied via the interceptor; hard-delete policies can be added per entity in configurations.
