using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Domain.HRM.Entities;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Shared.Utilities;

namespace MultiTERP.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    private static readonly string[] BaselineRoleReadPages =
    [
        PageKeys.CrmSalesExecutiveDashboard, PageKeys.CrmMonthlyTargets, PageKeys.CrmCustomerTypes,
        PageKeys.CrmLeadSources, PageKeys.CrmLeadStages, PageKeys.CrmSalesPipelines,
        PageKeys.CrmServices, PageKeys.CrmLeads, PageKeys.CrmProposals, PageKeys.CrmDeals,
        PageKeys.CrmFollowUps, PageKeys.CrmLeadDetails, PageKeys.CrmLeadStageHistories,
        PageKeys.SalesQuotations, PageKeys.SalesOrders, PageKeys.SalesInvoices,
        PageKeys.SalesCustomerCollections,
        PageKeys.AccountsChartOfAccounts,
        PageKeys.AccountsVoucherEntry,
        PageKeys.AccountsGeneralLedger,
        PageKeys.AccountsTrialBalance,
        PageKeys.AccountsFinancialStatements,
        PageKeys.HrmCompanySetup, PageKeys.HrmBranchSetup, PageKeys.HrmDepartmentSetup,
        PageKeys.HrmSectionSetup, PageKeys.HrmDesignationSetup,
        PageKeys.HrmJobGradeSetup, PageKeys.HrmEmployeeTypeSetup,
        PageKeys.HrmEmployeeEntry, PageKeys.HrmEmployeeInformation,
        PageKeys.HrmEmployeeTransfer, PageKeys.HrmEmployeePromotion,
        PageKeys.HrmEmployeeTermination, PageKeys.HrmEmployeeNominee,
        PageKeys.HrmAttendancePolicy, PageKeys.HrmShiftManagement,
        PageKeys.HrmShiftSchedule, PageKeys.HrmEmployeeShiftAssignment,
        PageKeys.HrmShiftRotation, PageKeys.HrmWeeklyOffSetup,
        PageKeys.HrmHolidayCalendar, PageKeys.HrmGraceTimeSetup,
        PageKeys.HrmLateEarlyOutPolicy, PageKeys.HrmOvertimePolicy,
        PageKeys.HrmAttendanceDeviceSetup, PageKeys.HrmAttendanceLocationSetup,
        PageKeys.HrmDailyAttendance, PageKeys.HrmManualAttendanceEntry,
        PageKeys.HrmAttendanceCorrection, PageKeys.HrmMissingAttendance,
        PageKeys.HrmAttendanceRegularization, PageKeys.HrmAttendanceApproval,
        PageKeys.HrmEmployeeCheckInOut, PageKeys.HrmBulkAttendanceProcessing,
        PageKeys.HrmAttendanceImport, PageKeys.HrmAttendanceDeviceLogs,
        PageKeys.HrmPunchMachineAttendance,
        PageKeys.HrmAttendanceDashboard, PageKeys.HrmPresentEmployees,
        PageKeys.HrmAbsentEmployees, PageKeys.HrmLateEmployees,
        PageKeys.HrmEarlyOutEmployees, PageKeys.HrmMissingPunch,
        PageKeys.HrmOnLeaveEmployees, PageKeys.HrmOutOfOffice,
        PageKeys.HrmLiveAttendance, PageKeys.HrmEmployeeAttendanceHistory,
        PageKeys.HrmOvertimeRequest, PageKeys.HrmOvertimeEntry,
        PageKeys.HrmOvertimeApproval, PageKeys.HrmOvertimeCalculation,
        PageKeys.HrmOvertimeSummary, PageKeys.HrmOvertimeAdjustment,
        PageKeys.HrmLeaveType, PageKeys.HrmLeavePolicy, PageKeys.HrmLeaveEntitlement,
        PageKeys.HrmLeaveCarryForwardRule, PageKeys.HrmLeaveEncashmentRule,
        PageKeys.HrmLeaveOpeningBalance, PageKeys.HrmLeaveYearSelection,
        PageKeys.HrmLeaveApplication, PageKeys.HrmLeaveHalfDayFullDay,
        PageKeys.HrmLeaveReason, PageKeys.HrmLeaveSupportingDocument,
        PageKeys.HrmLeavePendingApplication, PageKeys.HrmLeaveApproveReject,
        PageKeys.HrmLeaveApprovalLevel,
        PageKeys.HrmLeaveBalanceAdjustment, PageKeys.HrmLeaveManualCorrection,
        PageKeys.HrmLeaveAdjustmentReason,
        PageKeys.HrmLeaveEmployeeBalance, PageKeys.HrmLeaveBalanceSummary,
        PageKeys.HrmLeaveCompanyDepartmentBalance, PageKeys.HrmLeaveEmployeeHistory,
        PageKeys.HrmLeaveHistoryStatus, PageKeys.HrmLeavePreviousRecords,
        PageKeys.HrmLeaveAdjustment, PageKeys.HrmLeaveBalance,
        PageKeys.HrmLeaveHistory,
        PageKeys.HrmSalaryComponent, PageKeys.HrmSalaryStructure,
        PageKeys.HrmEmployeeSalaryAssignment, PageKeys.HrmPayrollPolicyRule,
        PageKeys.HrmSalaryIncrement, PageKeys.HrmBonusIncentive,
        PageKeys.HrmPayrollDeduction, PageKeys.HrmPayrollInput,
        PageKeys.HrmPayrollProcessing, PageKeys.HrmPayrollReview,
        PageKeys.HrmPayrollApproval, PageKeys.HrmPayrollDisbursement,
        PageKeys.HrmSalarySheet, PageKeys.HrmEmployeePayslip,
        PageKeys.HrmPayrollSummary,
        PageKeys.AutomationGoogleSheet, PageKeys.AutomationFacebookMessenger
    ];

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
        await MigrateDatabaseAsync(db, cancellationToken);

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

        // Role-level baseline: every standard user can read CRM/HRM/Sales pages.
        foreach (var pageKey in BaselineRoleReadPages)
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

        SeedSampleSalesDocuments(db, acme, globex, acmeLead, globexLead, now);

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

        var acmeEngineering = new Department
        {
            TenantId = acme.Id,
            Name = "Engineering",
            Code = "ENG",
            Description = "Product engineering",
            IsActive = true,
            CreationTime = now,
            CreatorId = acmeAdmin.Id
        };
        var acmeSales = new Department
        {
            TenantId = acme.Id,
            Name = "Sales",
            Code = "SAL",
            Description = "Revenue team",
            IsActive = true,
            CreationTime = now,
            CreatorId = acmeAdmin.Id
        };
        var globexOperations = new Department
        {
            TenantId = globex.Id,
            Name = "Operations",
            Code = "OPS",
            Description = "Business operations",
            IsActive = true,
            CreationTime = now,
            CreatorId = globexAdmin.Id
        };

        db.Departments.AddRange(acmeEngineering, acmeSales, globexOperations);

        db.Sections.AddRange(
            new Section
            {
                TenantId = acme.Id,
                DepartmentId = acmeEngineering.Id,
                Name = "Product Development",
                Code = "DEV",
                Description = "Software design and development",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new Section
            {
                TenantId = acme.Id,
                DepartmentId = acmeSales.Id,
                Name = "Enterprise Sales",
                Code = "ENT-SALES",
                Description = "Enterprise account management",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new Section
            {
                TenantId = globex.Id,
                DepartmentId = globexOperations.Id,
                Name = "Logistics",
                Code = "LOG",
                Description = "Supply chain and logistics",
                IsActive = true,
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        db.Designations.AddRange(
            new Designation
            {
                TenantId = acme.Id,
                Name = "Software Engineer",
                Code = "SWE",
                Description = "Builds and maintains product software",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new Designation
            {
                TenantId = acme.Id,
                Name = "Sales Executive",
                Code = "SALES-EXEC",
                Description = "Manages customer accounts and sales pipelines",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new Designation
            {
                TenantId = globex.Id,
                Name = "Operations Manager",
                Code = "OPS-MGR",
                Description = "Leads business operations",
                IsActive = true,
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        db.JobGrades.AddRange(
            new JobGrade
            {
                TenantId = acme.Id,
                Name = "Associate",
                Code = "JG-1",
                Description = "Early-career professional grade",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new JobGrade
            {
                TenantId = acme.Id,
                Name = "Senior Professional",
                Code = "JG-4",
                Description = "Experienced individual contributor grade",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new JobGrade
            {
                TenantId = globex.Id,
                Name = "Operations Lead",
                Code = "OPS-LEAD",
                Description = "Operations leadership grade",
                IsActive = true,
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        db.EmployeeTypes.AddRange(
            new EmployeeType
            {
                TenantId = acme.Id,
                Name = "Full Time",
                Code = "FT",
                Description = "Permanent full-time employment",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new EmployeeType
            {
                TenantId = acme.Id,
                Name = "Contract",
                Code = "CT",
                Description = "Fixed-term contract employment",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new EmployeeType
            {
                TenantId = globex.Id,
                Name = "Part Time",
                Code = "PT",
                Description = "Part-time employment",
                IsActive = true,
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        db.Shifts.AddRange(
            new Shift
            {
                TenantId = acme.Id,
                Name = "Day Shift",
                Code = "DAY",
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                Description = "Standard business hours",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new Shift
            {
                TenantId = acme.Id,
                Name = "Night Shift",
                Code = "NIGHT",
                StartTime = new TimeSpan(21, 0, 0),
                EndTime = new TimeSpan(5, 0, 0),
                Description = "Overnight operations coverage",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new Shift
            {
                TenantId = globex.Id,
                Name = "General Shift",
                Code = "GEN",
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(16, 0, 0),
                Description = "General operations shift",
                IsActive = true,
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        db.CompanySetups.AddRange(
            new CompanySetup
            {
                TenantId = acme.Id,
                CompanyName = "Acme Corporation",
                LegalName = "Acme Corporation Ltd.",
                CompanyCode = "ACME",
                Email = "hr@acme.example",
                Phone = "+1 555 0100",
                Website = "https://acme.example",
                AddressLine1 = "1 Acme Plaza",
                City = "Springfield",
                State = "IL",
                PostalCode = "62701",
                Country = "United States",
                TaxIdentifier = "US-ACME-001",
                CurrencyCode = "USD",
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new CompanySetup
            {
                TenantId = globex.Id,
                CompanyName = "Globex Inc.",
                LegalName = "Globex Incorporated",
                CompanyCode = "GLBX",
                Email = "hr@globex.example",
                Phone = "+1 555 0199",
                Website = "https://globex.example",
                AddressLine1 = "10 Globex Way",
                City = "Shelbyville",
                State = "IL",
                PostalCode = "62565",
                Country = "United States",
                TaxIdentifier = "US-GLBX-001",
                CurrencyCode = "USD",
                IsActive = true,
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        db.Branches.AddRange(
            new Branch
            {
                TenantId = acme.Id,
                Name = "Acme Headquarters",
                Code = "ACME-HQ",
                ContactPerson = "Jordan Lee",
                Email = "hq@acme.example",
                Phone = "+1 555 0100",
                AddressLine1 = "1 Acme Plaza",
                City = "Springfield",
                State = "IL",
                PostalCode = "62701",
                Country = "United States",
                IsHeadOffice = true,
                IsActive = true,
                CreationTime = now,
                CreatorId = acmeAdmin.Id
            },
            new Branch
            {
                TenantId = globex.Id,
                Name = "Globex Headquarters",
                Code = "GLBX-HQ",
                ContactPerson = "Morgan Patel",
                Email = "hq@globex.example",
                Phone = "+1 555 0199",
                AddressLine1 = "10 Globex Way",
                City = "Shelbyville",
                State = "IL",
                PostalCode = "62565",
                Country = "United States",
                IsHeadOffice = true,
                IsActive = true,
                CreationTime = now,
                CreatorId = globexAdmin.Id
            });

        var acmeAccounts = SeedDefaultChartOfAccounts(db, acme, acmeAdmin.Id, now);
        var globexAccounts = SeedDefaultChartOfAccounts(db, globex, globexAdmin.Id, now);
        SeedSampleVoucher(db, acme, acmeAdmin.Id, now, acmeAccounts);
        SeedSampleVoucher(db, globex, globexAdmin.Id, now, globexAccounts);

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task MigrateDatabaseAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        await BaselineExistingDatabaseAsync(db, cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        await DisableDatabaseAutoCloseAsync(db, cancellationToken);
    }

    /// <summary>
    /// LocalDB creates databases with AUTO_CLOSE enabled. After an idle gap the
    /// database shuts down and the next pooled connection can stall or be
    /// cancelled before a query completes. Keep it open for the app lifetime.
    /// </summary>
    private static async Task DisableDatabaseAutoCloseAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsSqlServer())
        {
            return;
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            IF (SELECT is_auto_close_on FROM sys.databases WHERE name = DB_NAME()) = 1
                ALTER DATABASE CURRENT SET AUTO_CLOSE OFF;
            """,
            cancellationToken);
    }

    /// <summary>
    /// Databases created by older builds with EnsureCreated have no migration
    /// history. Mark their current schema as the initial migration so
    /// <c>MigrateAsync</c> can take over without recreating existing tables.
    /// </summary>
    private static async Task BaselineExistingDatabaseAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsSqlServer())
        {
            return;
        }

        if (!await db.Database.CanConnectAsync(cancellationToken))
        {
            return;
        }

        var historyRepository = db.GetService<IHistoryRepository>();
        if (await historyRepository.ExistsAsync(cancellationToken))
        {
            return;
        }

        var tableCount = await db.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE [is_ms_shipped] = 0")
            .SingleAsync(cancellationToken);

        if (tableCount == 0)
        {
            return;
        }

        var initialMigration = db.Database.GetMigrations().FirstOrDefault();
        if (initialMigration is null)
        {
            return;
        }

        await db.Database.ExecuteSqlRawAsync(
            historyRepository.GetCreateScript(),
            cancellationToken);

        await db.Database.ExecuteSqlRawAsync(
            historyRepository.GetInsertScript(
                new HistoryRow(initialMigration, ProductInfo.GetVersion())),
            cancellationToken);
    }

    private static Dictionary<string, ChartOfAccount> SeedDefaultChartOfAccounts(
        ApplicationDbContext db,
        Tenant tenant,
        Guid creatorId,
        DateTime now)
    {
        var assets = CreateAccount(tenant.Id, "1000", "Assets", AccountType.Asset, "Resources owned by the business.", creatorId, now);
        var liabilities = CreateAccount(tenant.Id, "2000", "Liabilities", AccountType.Liability, "Amounts owed to creditors and tax authorities.", creatorId, now);
        var equity = CreateAccount(tenant.Id, "3000", "Equity", AccountType.Equity, "Owner investment and retained earnings.", creatorId, now);
        var revenue = CreateAccount(tenant.Id, "4000", "Revenue", AccountType.Revenue, "Income earned from sales and services.", creatorId, now);
        var expenses = CreateAccount(tenant.Id, "5000", "Expenses", AccountType.Expense, "Costs incurred to operate the business.", creatorId, now);

        var accounts = new List<ChartOfAccount>
        {
            assets,
            liabilities,
            equity,
            revenue,
            expenses,
            CreateAccount(tenant.Id, "1100", "Cash and Cash Equivalents", AccountType.Asset, "Bank and cash balances.", creatorId, now, assets),
            CreateAccount(tenant.Id, "1200", "Accounts Receivable", AccountType.Asset, "Amounts due from customers.", creatorId, now, assets),
            CreateAccount(tenant.Id, "2100", "Accounts Payable", AccountType.Liability, "Amounts due to suppliers.", creatorId, now, liabilities),
            CreateAccount(tenant.Id, "2200", "Sales Tax Payable", AccountType.Liability, "Sales tax collected and awaiting remittance.", creatorId, now, liabilities),
            CreateAccount(tenant.Id, "3100", "Owner's Capital", AccountType.Equity, "Capital contributed by the owner.", creatorId, now, equity),
            CreateAccount(tenant.Id, "4100", "Sales Revenue", AccountType.Revenue, "Revenue from product and service sales.", creatorId, now, revenue),
            CreateAccount(tenant.Id, "5100", "Cost of Goods Sold", AccountType.Expense, "Direct cost of goods and services sold.", creatorId, now, expenses),
            CreateAccount(tenant.Id, "5200", "Operating Expenses", AccountType.Expense, "General and administrative running costs.", creatorId, now, expenses)
        };

        db.ChartOfAccounts.AddRange(accounts);
        return accounts.ToDictionary(account => account.Code, StringComparer.OrdinalIgnoreCase);
    }

    private static void SeedSampleVoucher(
        ApplicationDbContext db,
        Tenant tenant,
        Guid creatorId,
        DateTime now,
        IReadOnlyDictionary<string, ChartOfAccount> accounts)
    {
        var voucherDate = now.Date;
        var voucher = new Voucher
        {
            TenantId = tenant.Id,
            VoucherNumber = $"VCH-{voucherDate.Year}-0001",
            VoucherType = VoucherType.Journal,
            Status = VoucherStatus.Posted,
            VoucherDate = voucherDate,
            Reference = "OPENING-001",
            Notes = "Opening capital introduced to the business.",
            TotalDebit = 2500m,
            TotalCredit = 2500m,
            CreationTime = now,
            CreatorId = creatorId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        voucher.Lines.AddRange(
        [
            new VoucherLine
            {
                TenantId = tenant.Id,
                VoucherId = voucher.Id,
                Position = 1,
                AccountId = accounts["1100"].Id,
                Description = "Cash introduced as opening capital",
                DebitAmount = 2500m,
                CreditAmount = 0m,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            },
            new VoucherLine
            {
                TenantId = tenant.Id,
                VoucherId = voucher.Id,
                Position = 2,
                AccountId = accounts["3100"].Id,
                Description = "Owner's capital contribution",
                DebitAmount = 0m,
                CreditAmount = 2500m,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            }
        ]);

        db.Vouchers.Add(voucher);
    }

    private static ChartOfAccount CreateAccount(
        Guid tenantId,
        string code,
        string name,
        AccountType accountType,
        string description,
        Guid creatorId,
        DateTime now,
        ChartOfAccount? parent = null) =>
        new()
        {
            TenantId = tenantId,
            Code = code,
            Name = name,
            AccountType = accountType,
            ParentAccountId = parent?.Id,
            ParentAccount = parent,
            Description = description,
            IsActive = true,
            CreationTime = now,
            CreatorId = creatorId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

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

        var rolePermissions = await db.RolePermissions
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var userPermissions = await db.UserPermissions
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var changed = false;

        // Catalog pages removed by newer builds must not linger in tenant grants
        // or user/role permission matrices. Hard-delete them so unique indexes on
        // (TenantId, PageKey) / (RoleId, PageKey) / (UserId, PageKey) stay clean.
        var validPageKeys = ModuleCatalog.TenantModules
            .SelectMany(m => m.Pages)
            .Select(p => p.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var staleTenantPageKeys = pageRows
            .Where(p => !validPageKeys.Contains(p.PageKey))
            .Select(p => p.PageKey)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var staleKey in staleTenantPageKeys)
        {
            await db.TenantPages
                .IgnoreQueryFilters()
                .Where(p => p.PageKey == staleKey)
                .ExecuteDeleteAsync(cancellationToken);
        }

        var staleRolePageKeys = rolePermissions
            .Where(p => !validPageKeys.Contains(p.PageKey))
            .Select(p => p.PageKey)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var staleKey in staleRolePageKeys)
        {
            await db.RolePermissions
                .IgnoreQueryFilters()
                .Where(p => p.PageKey == staleKey)
                .ExecuteDeleteAsync(cancellationToken);
        }

        var staleUserPageKeys = userPermissions
            .Where(p => !validPageKeys.Contains(p.PageKey))
            .Select(p => p.PageKey)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var staleKey in staleUserPageKeys)
        {
            await db.UserPermissions
                .IgnoreQueryFilters()
                .Where(p => p.PageKey == staleKey)
                .ExecuteDeleteAsync(cancellationToken);
        }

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

        // Existing tenant-level role grants should inherit baseline pages added
        // after the database was first seeded.
        var tenantUserRoles = await db.Roles
            .IgnoreQueryFilters()
            .Where(r => !r.IsDeleted && r.Name == SystemRoleNames.TenantUser && r.TenantId != null)
            .ToListAsync(cancellationToken);

        foreach (var role in tenantUserRoles)
        {
            foreach (var pageKey in BaselineRoleReadPages)
            {
                var exists = rolePermissions.Any(p =>
                    p.RoleId == role.Id &&
                    string.Equals(p.PageKey, pageKey, StringComparison.OrdinalIgnoreCase));

                if (exists)
                {
                    continue;
                }

                var grant = new RolePermission
                {
                    TenantId = role.TenantId,
                    RoleId = role.Id,
                    PageKey = pageKey,
                    CanRead = true,
                    CreationTime = now
                };
                db.RolePermissions.Add(grant);
                rolePermissions.Add(grant);
                changed = true;
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static void SeedSampleSalesDocuments(
        ApplicationDbContext db,
        Tenant acme,
        Tenant globex,
        CrmLeads acmeLead,
        CrmLeads globexLead,
        DateTime now)
    {
        var year = now.Year;

        var acmeProposal = new CrmSalesDocuments
        {
            TenantId = acme.Id,
            DocumentType = SalesDocumentType.Proposal,
            DocumentNumber = $"PROP-{year}-0001",
            Title = "Enterprise rollout proposal",
            Status = SalesDocumentStatus.Draft,
            CustomerName = acmeLead.Name,
            CompanyName = acmeLead.CompanyName,
            CustomerEmail = acmeLead.Email,
            CustomerPhone = acmeLead.Phone,
            LeadId = acmeLead.Id,
            IssueDate = now.Date,
            ValidUntil = now.Date.AddDays(14),
            Currency = "USD",
            Notes = "Phased enterprise rollout with onboarding and enablement.",
            Terms = "Valid for 14 days. Payment due within 30 days of acceptance.",
            Subtotal = 28000m,
            DiscountAmount = 1000m,
            TaxPercent = 10m,
            TaxAmount = 2700m,
            Total = 29700m,
            CreationTime = now,
            CreatorId = acmeLead.CreatorId
        };
        acmeProposal.Items.AddRange(
        [
            new CrmSalesDocumentItems
            {
                TenantId = acme.Id,
                SalesDocumentId = acmeProposal.Id,
                Position = 1,
                Description = "Enterprise implementation",
                Quantity = 1m,
                UnitPrice = 25000m,
                LineTotal = 25000m,
                CreationTime = now,
                CreatorId = acmeLead.CreatorId
            },
            new CrmSalesDocumentItems
            {
                TenantId = acme.Id,
                SalesDocumentId = acmeProposal.Id,
                Position = 2,
                Description = "Team onboarding workshop",
                Quantity = 2m,
                UnitPrice = 1500m,
                LineTotal = 3000m,
                CreationTime = now,
                CreatorId = acmeLead.CreatorId
            }
        ]);

        var acmeQuotation = new CrmSalesDocuments
        {
            TenantId = acme.Id,
            DocumentType = SalesDocumentType.Quotation,
            DocumentNumber = $"QUOT-{year}-0001",
            Title = "Implementation services quotation",
            Status = SalesDocumentStatus.Sent,
            CustomerName = acmeLead.Name,
            CompanyName = acmeLead.CompanyName,
            CustomerEmail = acmeLead.Email,
            CustomerPhone = acmeLead.Phone,
            LeadId = acmeLead.Id,
            IssueDate = now.Date,
            ValidUntil = now.Date.AddDays(30),
            Currency = "USD",
            Notes = "Implementation scope covering discovery, configuration and launch.",
            Terms = "Valid for 30 days. Prices exclude travel unless stated.",
            Subtotal = 25000m,
            DiscountAmount = 0m,
            TaxPercent = 5m,
            TaxAmount = 1250m,
            Total = 26250m,
            SentAt = now,
            SentChannel = SalesDocumentChannel.Email,
            SentTo = acmeLead.Email,
            CreationTime = now,
            CreatorId = acmeLead.CreatorId
        };
        acmeQuotation.Items.Add(new CrmSalesDocumentItems
        {
            TenantId = acme.Id,
            SalesDocumentId = acmeQuotation.Id,
            Position = 1,
            Description = "Enterprise implementation",
            Quantity = 1m,
            UnitPrice = 25000m,
            LineTotal = 25000m,
            CreationTime = now,
            CreatorId = acmeLead.CreatorId
        });

        var globexQuotation = new CrmSalesDocuments
        {
            TenantId = globex.Id,
            DocumentType = SalesDocumentType.Quotation,
            DocumentNumber = $"QUOT-{year}-0001",
            Title = "Annual support quotation",
            Status = SalesDocumentStatus.Sent,
            CustomerName = globexLead.Name,
            CompanyName = globexLead.CompanyName,
            CustomerEmail = globexLead.Email,
            CustomerPhone = globexLead.Phone,
            LeadId = globexLead.Id,
            IssueDate = now.Date,
            ValidUntil = now.Date.AddDays(30),
            Currency = "USD",
            Notes = "Twelve months of support coverage.",
            Terms = "Valid for 30 days. Renews annually unless cancelled.",
            Subtotal = 6000m,
            DiscountAmount = 0m,
            TaxPercent = 0m,
            TaxAmount = 0m,
            Total = 6000m,
            SentAt = now,
            SentChannel = SalesDocumentChannel.Email,
            SentTo = globexLead.Email,
            CreationTime = now,
            CreatorId = globexLead.CreatorId
        };
        globexQuotation.Items.Add(new CrmSalesDocumentItems
        {
            TenantId = globex.Id,
            SalesDocumentId = globexQuotation.Id,
            Position = 1,
            Description = "Ongoing support retainer",
            Quantity = 12m,
            UnitPrice = 500m,
            LineTotal = 6000m,
            CreationTime = now,
            CreatorId = globexLead.CreatorId
        });

        db.CrmSalesDocuments.AddRange(acmeProposal, acmeQuotation, globexQuotation);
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
