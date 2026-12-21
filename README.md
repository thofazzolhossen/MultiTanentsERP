# MultiTERP

A multi-tenant, modular ERP starter built with **.NET 10**, **ASP.NET Core MVC Areas**, **EF Core (SQL Server)** and a two-level permission model:

1. **Host admin** decides which **modules and pages** each tenant (or all tenants) may access.
2. **Tenant admin** decides **C/R/U/D** permissions for each user on each host-enabled page.

The solution is a modular monolith: one deployable web app, isolated modules (CRM, HRM, Automation, Administration) and strict layer boundaries.

---

## Quick start

```powershell
cd MultiTERP
dotnet build
dotnet run --project src/MultiTERP.Web
```

Then open the URL printed by ASP.NET Core. The launch profile uses:

- `https://localhost:7080`
- `http://localhost:5080`

The demo database (`MultiTERP_App` on `(localdb)\MSSQLLocalDB`) is created and updated on every startup with EF Core migrations (`Database.MigrateAsync`) and seeded with two tenants. Change `ConnectionStrings:Default` in `appsettings.json` to target another SQL Server instance.

### Demo accounts

| Role | E-mail | Password | Tenant code |
|---|---|---|---|
| Host admin | `host@multiterp.local` | `Host@12345` | *(leave blank)* |
| Acme tenant admin | `admin@acme.local` | `Tenant@12345` | `acme` |
| Acme standard user | `user@acme.local` | `User@12345` | `acme` |
| Globex tenant admin | `admin@globex.local` | `Tenant@12345` | `globex` |

`user@acme.local` has **read-only** role grants on CRM/HRM plus a **direct Create** grant on Customer Types, so the difference between role grants, direct grants and effective access is visible immediately.

### Google Sheets automation

The **Automation** module captures leads from a Google Sheet through a key-protected webhook:

1. Open **Automation → Google Sheet**, save the sheet/tab names and generate an API key.
2. Copy the generated Apps Script into **Extensions → Apps Script**, paste the key, and add an installable `onSheetEdit` trigger.
3. New rows post to `/api/automation/sheet/leads` with the `X-Automation-Key` header. The API resolves tenant lookups by name, skips duplicate e-mails and records every attempt in the live activity feed.
4. Accepted rows become normal leads on **CRM → Leads**; the Automation module keeps only the sheet activity feed.

### Tests

```powershell
dotnet test
```

- **UnitTests** — permission resolution, host vs tenant access, global query-filter isolation.
- **IntegrationTests** — login, host console, tenant CRM isolation, host-only route protection, tenant provisioning, the permission matrix round-trip, and CRUD enforcement.
- **ArchitectureTests** — layer dependency rules.

### Code quality (SonarQube)

A local SonarQube stack is available in [`devops/`](devops/README.md):

```powershell
cd devops
Copy-Item .env.example .env
docker compose up -d
cd ..
```

Open <http://localhost:9000> (`admin` / `admin` on first login), create a token,
then run the scanner from the repository root:

```powershell
$env:SONAR_TOKEN = "<token>"
pwsh devops/sonar/scan.ps1
```

The same folder is the place to add future developer tools (see
[devops/README.md](devops/README.md)).

---

## Solution layout

```
MultiTERP/
├── src/
│   ├── MultiTERP.Web/                  # Composition root, MVC Areas, filters, middleware
│   │   ├── Areas/
│   │   │   ├── Administration/         # Host console + tenant admin (users, permissions)
│   │   │   ├── Automation/             # Google Sheet ingress, live activity and Sheet leads
│   │   │   ├── CRM/                    # Customer types, lead sources, sales pipelines and services
│   │   │   └── HRM/                    # Employees, departments
│   │   ├── Controllers/                # Account, dashboard + automation webhook API
│   │   ├── Filters/                    # RequireModule, RequirePermission, exception filter
│   │   ├── Middleware/                 # TenantResolutionMiddleware
│   │   ├── Services/                   # CurrentUserService, NavigationService
│   │   ├── wwwroot/                    # css / js / plugins
│   │   └── Program.cs
│   │
│   ├── MultiTERP.Application/          # Use cases, DTOs, validators, permission engine
│   │   ├── Common/                     # Interfaces, models, behaviors, security, exceptions
│   │   ├── Administration/             # Tenant/user/access services + validators
│   │   ├── Automation/                 # Sheet settings, key handling, ingestion, live feed
│   │   ├── CRM/                        # DTOs, interfaces, services, validators, mappings
│   │   └── HRM/
│   │
│   ├── MultiTERP.Domain/               # Entities and domain events, no framework dependencies
│   │   ├── Common/                     # BaseEntity, AuditableEntity, ITenantEntity
│   │   ├── Administration/             # Tenant, users, roles, grants, audit
│   │   ├── Automation/                 # Sheet connection and append-only activity events
│   │   ├── CRM/
│   │   └── HRM/
│   │
│   ├── MultiTERP.Infrastructure/       # EF Core, SQL Server, seeding, interceptors
│   │   ├── Persistence/
│   │   │   ├── ApplicationDbContext.cs # Global tenant filters
│   │   │   ├── Configurations/
│   │   │   ├── Interceptors/           # Audit + tenant stamping + soft delete
│   │   │   └── Migrations/             # EF Core migrations (applied on startup)
│   │   ├── Identity/                   # PBKDF2 password hasher
│   │   ├── Repositories/               # TenantStore
│   │   └── Services/
│   │
│   └── MultiTERP.Shared/               # Cross-layer contracts
│       ├── Constants/                  # claims, policies, role names
│       ├── Enums/                      # CrudAction flags
│       ├── Modules/                    # ModuleCatalog (single source of truth)
│       ├── Responses/
│       └── Utilities/
│
├── tests/
│   ├── MultiTERP.UnitTests/
│   ├── MultiTERP.IntegrationTests/
│   └── MultiTERP.ArchitectureTests/
│
├── devops/                             # Local Docker tooling (SonarQube, ...)
│
├── docs/
│   ├── architecture.md
│   └── multi-tenant-permissions.md
├── Directory.Build.props
├── Directory.Packages.props
└── MultiTERP.sln
```

---

## The two-level permission model

```
Host admin                          Tenant admin
    │                                    │
    │ TenantModule  (module on/off)      │ UserPermission (C/R/U/D per page)
    │ TenantPage    (page on/off)        │ RolePermission (C/R/U/D per page)
    ▼                                    ▼
┌──────────────────────────────────────────────────────┐
│ Effective permission for user U on page P            │
│ = hostEnabled(U.tenant, P)                           │
│   AND (directGrant(U, P) OR roleGrant(U.roles, P))   │
└──────────────────────────────────────────────────────┘
```

- A **Tenant Admin** always receives full C/R/U/D on every page the host enabled.
- The host never sees tenant CRM/HRM data from the host console; host pages and tenant pages are separate.
- Disabling a module/page immediately removes effective access. Existing tenant CRUD grants are retained so re-enabling restores them.

### Where it is enforced

| Layer | Mechanism |
|---|---|
| Route/action | `[RequireModule("CRM")]`, `[RequirePermission("CRM.CustomerTypes", CrudAction.Update)]` |
| Menu | `NavigationService` only renders modules/pages with `Read` access |
| Database | EF Core global query filters on every `ITenantEntity` |
| Writes | `AuditableEntityInterceptor` stamps/requires `TenantId` |
| Tenant selection | `TenantResolutionMiddleware` from auth claims (`X-Tenant` supported for anonymous/API use) |

See [docs/multi-tenant-permissions.md](docs/multi-tenant-permissions.md) for the full matrix and entity model.

---

## Adding a module

1. Add entities under `Domain/<Module>/Entities` implementing `ITenantEntity`.
2. Add configurations and `DbSet`s; query filters are explicit in `ApplicationDbContext`.
3. Add the module + page definitions to `ModuleCatalog` (Shared). **No schema change is needed** — the host access matrix and tenant permission matrix are catalog-driven.
4. Add `[Area("<Module>")]` controllers with `[RequireModule(...)]` and per-action `[RequirePermission(...)]`.
5. Add application services/DTOs/validators and Razor views.
6. The host can now enable the module/page from **Tenants → Modules & pages**. Tenant admins immediately see new rows in **Users → Permissions**.

---

## Production notes

- The app uses **SQL Server** only and applies EF Core migrations automatically at startup, so the database is always up to date. Existing `EnsureCreated` databases without migration history are baselined once before migrating. To change the model, add a migration:
  ```powershell
  dotnet ef migrations add <Name> --project src/MultiTERP.Infrastructure --startup-project src/MultiTERP.Web
  ```
- Cookie authentication is intentionally dependency-free for the starter. Swap in ASP.NET Core Identity / OpenIddict without touching the permission engine.
- Store secrets (connection strings, cookie data protection keys) in user-secrets / Key Vault, not `appsettings.json`.
- Add rate limiting, account lockout and audit retention before exposing the login endpoint publicly.
