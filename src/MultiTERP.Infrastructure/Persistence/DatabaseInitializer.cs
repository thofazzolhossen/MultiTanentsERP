using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Domain.CRM.Enums;
using MultiTERP.Domain.HRM.Entities;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Modules;
using MultiTERP.Shared.Utilities;

namespace MultiTERP.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        bool seedDemoData = true,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();

        // Seeding runs in host context so query filters do not hide tenant rows.
        var tenantContextSetter = scope.ServiceProvider.GetRequiredService<ITenantContextSetter>();
        tenantContextSetter.SetHost();

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (!seedDemoData)
        {
            return;
        }

        var alreadySeeded = await db.Users.IgnoreQueryFilters().AnyAsync(cancellationToken);
        if (alreadySeeded)
        {
            return;
        }

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var now = DateTime.UtcNow;

        var hostRole = new AppRole
        {
            Name = SystemRoleNames.HostAdmin,
            NormalizedName = SystemRoleNames.HostAdmin.ToUpperInvariant(),
            Description = "Platform administrator.",
            IsSystem = true
        };

        var hostUser = new AppUser
        {
            Email = "host@multiterp.local",
            NormalizedEmail = "host@multiterp.local",
            DisplayName = "Host Administrator",
            PasswordHash = hasher.Hash("Host@12345"),
            IsHost = true,
            IsActive = true,
            LastLoginAtUtc = null
        };

        db.Roles.Add(hostRole);
        db.Users.Add(hostUser);
        db.UserRoles.Add(new UserRole
        {
            UserId = hostUser.Id,
            RoleId = hostRole.Id,
            TenantId = null
        });

        var acme = new Tenant
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Name = "Acme Corporation",
            Slug = "acme",
            Plan = "Enterprise",
            IsActive = true
        };

        var globex = new Tenant
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Name = "Globex Inc.",
            Slug = "globex",
            Plan = "Standard",
            IsActive = true
        };

        db.Tenants.AddRange(acme, globex);

        SeedTenantModules(db, acme, now);
        SeedTenantModules(db, globex, now);

        var acmeAdminRole = CreateTenantRole(db, acme, SystemRoleNames.TenantAdmin, now);
        var acmeUserRole = CreateTenantRole(db, acme, SystemRoleNames.TenantUser, now);
        var globexAdminRole = CreateTenantRole(db, globex, SystemRoleNames.TenantAdmin, now);
        var globexUserRole = CreateTenantRole(db, globex, SystemRoleNames.TenantUser, now);

        var acmeAdmin = CreateTenantUser(db, hasher, acme, "admin@acme.local", "Acme Administrator", "Tenant@12345");
        var acmeUser = CreateTenantUser(db, hasher, acme, "user@acme.local", "Acme Sales User", "User@12345");
        var globexAdmin = CreateTenantUser(db, hasher, globex, "admin@globex.local", "Globex Administrator", "Tenant@12345");

        db.UserRoles.AddRange(
            new UserRole { UserId = acmeAdmin.Id, RoleId = acmeAdminRole.Id, TenantId = acme.Id },
            new UserRole { UserId = acmeUser.Id, RoleId = acmeUserRole.Id, TenantId = acme.Id },
            new UserRole { UserId = globexAdmin.Id, RoleId = globexAdminRole.Id, TenantId = globex.Id });

        // Role-level baseline: every standard user can read CRM/HRM pages.
        foreach (var pageKey in new[]
                 {
                     PageKeys.CrmCustomerTypes, PageKeys.CrmCustomers, PageKeys.CrmLeads, PageKeys.CrmOpportunities,
                     PageKeys.HrmEmployees, PageKeys.HrmDepartments
                 })
        {
            db.RolePermissions.Add(new RolePermission
            {
                TenantId = acme.Id,
                RoleId = acmeUserRole.Id,
                PageKey = pageKey,
                CanRead = true
            });

            db.RolePermissions.Add(new RolePermission
            {
                TenantId = globex.Id,
                RoleId = globexUserRole.Id,
                PageKey = pageKey,
                CanRead = true
            });
        }

        // Direct user grant: the Acme sales user can create customers on top of the role's read access.
        db.UserPermissions.Add(new UserPermission
        {
            TenantId = acme.Id,
            UserId = acmeUser.Id,
            PageKey = PageKeys.CrmCustomers,
            CanCreate = true,
            CanRead = true
        });

        // Demo CRM data (isolated per tenant).
        var northwind = new Customer
        {
            TenantId = acme.Id,
            Name = "Northwind Traders",
            Email = "hello@northwind.example",
            Phone = "+1 555 0100",
            Industry = "Retail",
            OwnerUserId = acmeUser.Id
        };

        var contoso = new Customer
        {
            TenantId = acme.Id,
            Name = "Contoso Medical",
            Email = "contact@contoso.example",
            Industry = "Healthcare"
        };

        var globexCustomer = new Customer
        {
            TenantId = globex.Id,
            Name = "Globex Logistics",
            Email = "ops@globex.example",
            Industry = "Transport"
        };

        db.Customers.AddRange(northwind, contoso, globexCustomer);

        db.Leads.AddRange(
            new Lead
            {
                TenantId = acme.Id,
                CompanyName = "Fabrikam",
                ContactName = "Nancy Davolio",
                Email = "nancy@fabrikam.example",
                Status = LeadStatus.Qualified,
                EstimatedValue = 24000m
            },
            new Lead
            {
                TenantId = globex.Id,
                CompanyName = "Initech",
                ContactName = "Peter Gibbons",
                Email = "peter@initech.example",
                Status = LeadStatus.New,
                EstimatedValue = 8000m
            });

        db.Opportunities.Add(new Opportunity
        {
            TenantId = acme.Id,
            CustomerId = northwind.Id,
            Name = "Northwind annual renewal",
            Amount = 48000m,
            Stage = OpportunityStage.Proposal,
            ExpectedCloseDate = now.AddDays(30)
        });

        var engineering = new Department
        {
            TenantId = acme.Id,
            Name = "Engineering",
            Code = "ENG",
            Description = "Product engineering"
        };

        var sales = new Department
        {
            TenantId = acme.Id,
            Name = "Sales",
            Code = "SAL",
            Description = "Revenue team"
        };

        db.Departments.AddRange(engineering, sales);

        db.Employees.AddRange(
            new Employee
            {
                TenantId = acme.Id,
                EmployeeNo = "ACME-001",
                FirstName = "Ada",
                LastName = "Lovelace",
                Email = "ada@acme.example",
                Designation = "Principal Engineer",
                DepartmentId = engineering.Id,
                JoinedOn = now.AddYears(-3).Date,
                MonthlySalary = 9200m
            },
            new Employee
            {
                TenantId = acme.Id,
                EmployeeNo = "ACME-002",
                FirstName = "Grace",
                LastName = "Hopper",
                Email = "grace@acme.example",
                Designation = "Account Executive",
                DepartmentId = sales.Id,
                JoinedOn = now.AddYears(-1).Date,
                MonthlySalary = 6100m
            });

        await db.SaveChangesAsync(cancellationToken);
    }

    private static void SeedTenantModules(ApplicationDbContext db, Tenant tenant, DateTime now)
    {
        foreach (var module in ModuleCatalog.TenantModules)
        {
            db.TenantModules.Add(new TenantModule
            {
                TenantId = tenant.Id,
                ModuleKey = module.Key,
                IsEnabled = true,
                EnabledAtUtc = now
            });

            foreach (var page in module.Pages)
            {
                db.TenantPages.Add(new TenantPage
                {
                    TenantId = tenant.Id,
                    ModuleKey = module.Key,
                    PageKey = page.Key,
                    IsEnabled = true,
                    EnabledAtUtc = now
                });
            }
        }
    }

    private static AppRole CreateTenantRole(ApplicationDbContext db, Tenant tenant, string name, DateTime now)
    {
        var role = new AppRole
        {
            TenantId = tenant.Id,
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Description = name == SystemRoleNames.TenantAdmin
                ? "Full access to every page the host has enabled for this tenant."
                : "Standard tenant user. Permissions are granted per user.",
            IsSystem = true
        };

        db.Roles.Add(role);
        return role;
    }

    private static AppUser CreateTenantUser(
        ApplicationDbContext db,
        IPasswordHasher hasher,
        Tenant tenant,
        string email,
        string displayName,
        string password)
    {
        var normalized = email.NormalizeEmail();
        var user = new AppUser
        {
            TenantId = tenant.Id,
            Email = email,
            NormalizedEmail = normalized,
            DisplayName = displayName,
            PasswordHash = hasher.Hash(password),
            IsHost = false,
            IsActive = true
        };

        db.Users.Add(user);
        return user;
    }
}
