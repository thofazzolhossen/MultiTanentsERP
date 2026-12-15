using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.CRM.Entities;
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

        // Upgrade databases created before the audit fields moved to AuditableEntity.
        await DatabaseSchemaUpgrader.UpgradeAsync(db, cancellationToken);

        // Keep existing databases in sync when the catalog gains new modules or pages.
        await SyncCatalogAccessAsync(db, DateTime.UtcNow, cancellationToken);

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
                     PageKeys.CrmDashboard, PageKeys.CrmMonthlyTargets, PageKeys.CrmCustomerTypes,
                     PageKeys.CrmLeadSources, PageKeys.CrmLeadStages, PageKeys.CrmSalesPipelines,
                     PageKeys.CrmServices, PageKeys.CrmLeads, PageKeys.CrmDeals, PageKeys.CrmFollowUps,
                     PageKeys.CrmLeadDetails, PageKeys.CrmLeadStageHistories,
                     PageKeys.HrmEmployees, PageKeys.HrmDepartments,
                     PageKeys.AutomationGoogleSheet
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

        // Direct user grant: the Acme sales user can create customer types on top of the role's read access.
        db.UserPermissions.Add(new UserPermission
        {
            TenantId = acme.Id,
            UserId = acmeUser.Id,
            PageKey = PageKeys.CrmCustomerTypes,
            CanCreate = true,
            CanRead = true
        });

        // Demo CRM data (isolated per tenant).
        var acmeCustomerType = new CustomerTypes
        {
            TenantId = acme.Id,
            Name = "VIP",
            Description = "High-value customer",
            CreationTime = now,
            CreatorId = acmeUser.Id
        };

        var globexCustomerType = new CustomerTypes
        {
            TenantId = globex.Id,
            Name = "Standard",
            Description = "Standard customer",
            CreationTime = now,
            CreatorId = globexAdmin.Id
        };

        db.CustomerTypes.AddRange(acmeCustomerType, globexCustomerType);

        var acmeLeadSource = new LeadSources
        {
            TenantId = acme.Id,
            Name = "Website",
            Description = "Inbound website enquiry",
            CreationTime = now,
            CreatorId = acmeUser.Id
        };

        var globexLeadSource = new LeadSources
        {
            TenantId = globex.Id,
            Name = "Referral",
            Description = "Partner referral",
            CreationTime = now,
            CreatorId = globexAdmin.Id
        };

        db.LeadSources.AddRange(acmeLeadSource, globexLeadSource);

        var acmeNewStage = new LeadStages
        {
            TenantId = acme.Id,
            Name = "New",
            Description = "Lead has been captured.",
            CreationTime = now,
            CreatorId = acmeUser.Id
        };

        var acmeQualifiedStage = new LeadStages
        {
            TenantId = acme.Id,
            Name = "Qualified",
            Description = "Lead is qualified and ready for a proposal.",
            CreationTime = now,
            CreatorId = acmeUser.Id
        };

        var acmeWonStage = new LeadStages
        {
            TenantId = acme.Id,
            Name = "Won",
            Description = "Lead converted to a deal.",
            CreationTime = now,
            CreatorId = acmeUser.Id
        };

        var globexNewStage = new LeadStages
        {
            TenantId = globex.Id,
            Name = "New",
            Description = "Lead has been captured.",
            CreationTime = now,
            CreatorId = globexAdmin.Id
        };

        var globexQualifiedStage = new LeadStages
        {
            TenantId = globex.Id,
            Name = "Qualified",
            Description = "Lead is qualified and ready for a proposal.",
            CreationTime = now,
            CreatorId = globexAdmin.Id
        };

        db.LeadStages.AddRange(
            acmeNewStage, acmeQualifiedStage, acmeWonStage,
            globexNewStage, globexQualifiedStage);

        db.SalesPipelines.AddRange(
            new SalesPipelines
            {
                TenantId = acme.Id,
                Name = "Enterprise Sales",
                Description = "High-touch enterprise pipeline",
                CreationTime = now,
                CreatorId = acmeUser.Id
            },
            new SalesPipelines
            {
                TenantId = globex.Id,
                Name = "SMB Sales",
                Description = "Self-serve small business pipeline",
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        var acmeService = new CrmServices
        {
            TenantId = acme.Id,
            Name = "Implementation",
            Description = "Onboarding and implementation services",
            CreationTime = now,
            CreatorId = acmeUser.Id
        };

        var globexService = new CrmServices
        {
            TenantId = globex.Id,
            Name = "Support",
            Description = "Ongoing support services",
            CreationTime = now,
            CreatorId = globexAdmin.Id
        };

        db.Services.AddRange(acmeService, globexService);

        var acmeLead = new CrmLeads
        {
            TenantId = acme.Id,
            Name = "Acme Enterprise Lead",
            CompanyName = "Contoso Ltd",
            Email = "lead@contoso.example",
            Phone = "+1 555 0100",
            EstimatedBudget = 45000m,
            ExpectedCloseDate = now.AddDays(30).Date,
            NextFollowUpDate = now.AddDays(3).Date,
            Remarks = "Interested in an enterprise rollout.",
            CustomerTypeId = acmeCustomerType.Id,
            LeadSourceId = acmeLeadSource.Id,
            LeadStageId = acmeQualifiedStage.Id,
            ServiceId = acmeService.Id,
            AssignedUserId = acmeUser.Id,
            CreationTime = now,
            CreatorId = acmeUser.Id
        };

        var globexLead = new CrmLeads
        {
            TenantId = globex.Id,
            Name = "Globex SMB Lead",
            CompanyName = "Initech LLC",
            Email = "hello@initech.example",
            Phone = "+1 555 0199",
            EstimatedBudget = 8500m,
            NextFollowUpDate = now.AddDays(7).Date,
            CustomerTypeId = globexCustomerType.Id,
            LeadSourceId = globexLeadSource.Id,
            LeadStageId = globexNewStage.Id,
            ServiceId = globexService.Id,
            AssignedUserId = globexAdmin.Id,
            CreationTime = now,
            CreatorId = globexAdmin.Id
        };

        db.CrmLeads.AddRange(acmeLead, globexLead);

        var previousMonth = now.AddMonths(-1);

        db.MonthlyTargets.AddRange(
            new MonthlyTargets
            {
                TenantId = acme.Id,
                Year = now.Year,
                Month = now.Month,
                AssignedUserId = acmeUser.Id,
                TargetAmount = 100000m,
                Notes = "Enterprise expansion push",
                CreationTime = now,
                CreatorId = acmeUser.Id
            },
            new MonthlyTargets
            {
                TenantId = acme.Id,
                Year = previousMonth.Year,
                Month = previousMonth.Month,
                AssignedUserId = acmeUser.Id,
                TargetAmount = 90000m,
                Notes = "Previous month goal",
                CreationTime = previousMonth,
                CreatorId = acmeUser.Id
            },
            new MonthlyTargets
            {
                TenantId = globex.Id,
                Year = now.Year,
                Month = now.Month,
                AssignedUserId = globexAdmin.Id,
                TargetAmount = 25000m,
                Notes = "SMB growth goal",
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        db.LeadStageHistories.AddRange(
            new LeadStageHistories
            {
                TenantId = acme.Id,
                LeadId = acmeLead.Id,
                NewStageId = acmeNewStage.Id,
                Remarks = "Lead created.",
                CreationTime = now,
                CreatorId = acmeUser.Id
            },
            new LeadStageHistories
            {
                TenantId = acme.Id,
                LeadId = acmeLead.Id,
                OldStageId = acmeNewStage.Id,
                NewStageId = acmeQualifiedStage.Id,
                Remarks = "Budget and timeline confirmed.",
                CreationTime = now,
                CreatorId = acmeUser.Id
            },
            new LeadStageHistories
            {
                TenantId = globex.Id,
                LeadId = globexLead.Id,
                NewStageId = globexNewStage.Id,
                Remarks = "Lead created.",
                CreationTime = now,
                CreatorId = globexAdmin.Id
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

    /// <summary>
    /// Adds catalog modules/pages that are missing from an already-seeded database.
    /// New pages inherit their module's enabled state so existing tenants keep working.
    /// </summary>
    private static async Task SyncCatalogAccessAsync(
        ApplicationDbContext db,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var tenants = await db.Tenants
            .IgnoreQueryFilters()
            .Where(t => !t.IsDeleted)
            .ToListAsync(cancellationToken);

        if (tenants.Count == 0)
        {
            return;
        }

        var moduleRows = await db.TenantModules
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var pageRows = await db.TenantPages
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var changed = false;

        foreach (var tenant in tenants)
        {
            foreach (var module in ModuleCatalog.TenantModules)
            {
                var moduleRow = moduleRows.FirstOrDefault(m =>
                    m.TenantId == tenant.Id &&
                    string.Equals(m.ModuleKey, module.Key, StringComparison.OrdinalIgnoreCase));

                if (moduleRow is null)
                {
                    moduleRow = new TenantModule
                    {
                        TenantId = tenant.Id,
                        ModuleKey = module.Key,
                        IsEnabled = false
                    };
                    db.TenantModules.Add(moduleRow);
                    moduleRows.Add(moduleRow);
                    changed = true;
                }

                foreach (var page in module.Pages)
                {
                    var exists = pageRows.Any(p =>
                        p.TenantId == tenant.Id &&
                        string.Equals(p.PageKey, page.Key, StringComparison.OrdinalIgnoreCase));

                    if (exists)
                    {
                        continue;
                    }

                    db.TenantPages.Add(new TenantPage
                    {
                        TenantId = tenant.Id,
                        ModuleKey = module.Key,
                        PageKey = page.Key,
                        IsEnabled = moduleRow.IsEnabled,
                        EnabledAtUtc = moduleRow.IsEnabled ? now : null
                    });
                    changed = true;
                }
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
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
