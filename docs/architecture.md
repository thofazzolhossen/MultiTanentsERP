# Architecture

## Style

Modular monolith with Clean Architecture dependencies:

```
Web ──────────────► Application ──────► Domain ──────► Shared
 │                       ▲
 └──────────────► Infrastructure ──────┘
```

- **Domain** has no EF/ASP.NET dependency. It owns entities, enums, and domain events.
- **Application** owns use cases, DTOs, FluentValidation validators, and the permission engine.
- **Infrastructure** owns EF Core, seed data, password hashing and tenant persistence.
- **Web** is the composition root: MVC Areas, cookie auth, tenant middleware, authorization filters, navigation.
- **Shared** holds catalog/contract types used by every layer (module catalog, `CrudAction`, claim names).

Architecture tests fail the build if Domain starts depending on EF/ASP.NET, or if Application depends on Infrastructure/Web.

## Modules

A module is a vertical slice described by `ModuleDefinition` in `MultiTERP.Shared/Modules/ModuleCatalog.cs`:

```csharp
new ModuleDefinition(
    key: "CRM",
    name: "CRM",
    area: "CRM",
    isHostOnly: false,
    pages: [
        new PageDefinition("CRM.CustomerTypes", "Customer Types", "/CRM/CustomerTypes"),
        new PageDefinition("CRM.LeadSources", "Lead Sources", "/CRM/LeadSources"),
        new PageDefinition("CRM.SalesPipelines", "Sales Pipelines", "/CRM/SalesPipelines"),
        new PageDefinition("CRM.Services", "Services", "/CRM/Services"),
        ...
    ]);
```

Each page key is a permission unit. Adding a page to the catalog automatically:

- appears in the host tenant access matrix (`TenantPage` rows are persisted on save),
- appears in the tenant admin permission matrix (only when host-enabled),
- can be used in `[RequirePermission("CRM.CustomerTypes", CrudAction.Read)]`,
- appears in the sidebar when the user has `Read`.

Host modules (`IsHostOnly = true`) are never available to tenants.

## Request pipeline

```
Request
  → UseAuthentication
  → TenantResolutionMiddleware   (claims → ITenantContext; host vs tenant)
  → UseAuthorization
  → MVC authorization filters     (RequireModule / RequirePermission)
  → Controller → Application service
  → ApplicationDbContext          (global query filters see ITenantContext)
```

Tenant resolution:

| Caller | Context | Effect |
|---|---|---|
| Host user (`is_host=true`) | `IsHost = true` | Query filters bypassed; only host pages granted |
| Tenant user (`tenant_id` claim) | `TenantId = claim` | Filters restrict to own tenant; module/page grants apply |
| Anonymous + `X-Tenant` header | `TenantId` resolved by slug | For future APIs/public tenant pages |
| Anonymous / unresolved | no tenant | Tenant tables return zero rows |

If a tenant is suspended, the middleware signs the user out and redirects to login.

## Tenant isolation

Tenant-owned aggregates are isolated through `ITenantEntity` or an explicit global filter in `ApplicationDbContext` (as used by `CustomerTypes`):

```csharp
modelBuilder.Entity<CustomerTypes>()
    .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
```

`CurrentTenantId` and `IsHostContext` are DbContext properties, so EF parameterises them per query.

The write side is guarded too: `AuditableEntityInterceptor` sets `TenantId` from the ambient tenant and throws if a tenant-owned row is added without a tenant (e.g. a host request trying to write CRM data). It also stamps audit fields and converts deletes into soft deletes.

## Authorization

Two filters implement the model:

```csharp
[Area("CRM")]
[Authorize]
[RequireModule(ModuleKeys.Crm)]
public class CustomerTypesController : BaseController
{
    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Read)]
    public Task<IActionResult> Index(...) { ... }

    [RequirePermission(PageKeys.CrmCustomerTypes, CrudAction.Create)]
    public Task<IActionResult> Create(...) { ... }
}
```

`IPermissionService` resolves the **effective** access:

1. Load the user with `IgnoreQueryFilters`.
2. Host → host pages only, full CRUD.
3. Tenant user → verify tenant is active.
4. Load host grants (`TenantModule` + `TenantPage`).
5. Union direct (`UserPermission`) and role (`RolePermission`) grants.
6. Tenant Admin role → full CRUD on enabled pages.
7. Snapshot is cached per scope (request) to avoid repeated queries during layout + view rendering.

## Error handling

`AppExceptionFilter` maps:

| Exception | Result |
|---|---|
| `ValidationAppException` | TempData error + redirect back |
| `NotFoundException` | 404 |
| `ForbiddenException` | 403 / access denied |
| `TenantNotResolvedException` | redirect to dashboard with message |

## Tests

- Unit tests exercise `PermissionService` and the EF global filters with an in-memory provider.
- Integration tests use `WebApplicationFactory<Program>` against a temporary SQL Server LocalDB database created through the EF Core migrations.
- Architecture tests validate the dependency direction.

## Extension points

- **Database per tenant**: `Tenant.ConnectionString` is already modelled. Replace the single `ApplicationDbContext` registration with a tenant-aware `DbContextFactory` and route by `ITenantContext.TenantId`.
- **Feature flags/plans**: add plan-to-module defaults on `Tenant.Plan` and seed `TenantModule`/`TenantPage` from the plan at creation.
- **CQRS**: MediatR + `ValidationBehavior` are wired in Application; add commands/queries where the CRUD services are not enough.
- **Audit UI**: `AuditLog` is written for tenant creation, access changes, user creation and permission changes; add an Administration page key to expose it.
