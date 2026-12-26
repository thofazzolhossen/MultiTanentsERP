using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.HRM.Entities;
using MultiTERP.Shared.Constants;
using MultiTERP.Shared.Modules;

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
        PageKeys.HrmHolidayCalendar, PageKeys.HrmGraceTimeSetup, PageKeys.HrmOfficeTimeSetup,
        PageKeys.HrmLateEarlyOutPolicy, PageKeys.HrmOvertimePolicy,
        PageKeys.HrmAttendanceDeviceSetup, PageKeys.HrmAttendanceLocationSetup,
        PageKeys.HrmDailyAttendance, PageKeys.HrmManualAttendanceEntry,
        PageKeys.HrmAttendanceCorrection, PageKeys.HrmMissingAttendance,
        PageKeys.HrmAttendanceRegularization, PageKeys.HrmAttendanceApproval,
        PageKeys.HrmEmployeeCheckInOut, PageKeys.HrmBulkAttendanceProcessing,
        PageKeys.HrmAttendanceImport, PageKeys.HrmAttendanceDeviceLogs,
        PageKeys.HrmPunchMachineAttendance,
        PageKeys.HrmEmployeeBiometricMapping, PageKeys.HrmUnmatchedPunches,
        PageKeys.HrmDeviceSyncStatus, PageKeys.HrmDeviceConnectionCodes,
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
        PageKeys.HrmEmployeeBenefitAssignment, PageKeys.HrmEmployeeBenefitRegister,
        PageKeys.HrmBonusSetup, PageKeys.HrmFestivalBonus,
        PageKeys.HrmProvidentFundSetup, PageKeys.HrmEmployeePfContribution,
        PageKeys.HrmPfStatement, PageKeys.HrmGratuityPolicySetup,
        PageKeys.HrmGratuityCalculation, PageKeys.HrmGratuitySettlement,
        PageKeys.HrmLoanApplication, PageKeys.HrmLoanApproval,
        PageKeys.HrmLoanDisbursement, PageKeys.HrmLoanRecovery,
        PageKeys.HrmInsurancePolicySetup, PageKeys.HrmEmployeeInsuranceEnrollment,
        PageKeys.HrmInsuranceClaim, PageKeys.HrmMedicalBenefitSetup,
        PageKeys.HrmMedicalClaimEntry, PageKeys.HrmMedicalClaimApproval,
        PageKeys.HrmWelfareFundSetup, PageKeys.HrmEmployeeWelfareRequest,
        PageKeys.HrmWelfareAssistanceApproval, PageKeys.HrmEmployeeBenefitSummary,
        PageKeys.HrmBonusReport, PageKeys.HrmProvidentFundReport,
        PageKeys.HrmGratuityReport, PageKeys.HrmEmployeeLoanReport,
        PageKeys.HrmInsuranceReport, PageKeys.HrmMedicalClaimReport,
        PageKeys.HrmWelfareExpenseReport,
        PageKeys.HrmOrganizationStructureReport, PageKeys.HrmEmployeeMasterReport,
        PageKeys.HrmEmployeeHeadcountReport, PageKeys.HrmEmployeeMovementReport,
        PageKeys.HrmEmployeeAttritionReport, PageKeys.HrmDailyAttendanceRegisterReport,
        PageKeys.HrmMonthlyAttendanceSummaryReport, PageKeys.HrmAbsenteeismReport,
        PageKeys.HrmOvertimeReport, PageKeys.HrmLeaveUtilizationReport,
        PageKeys.HrmLeaveLiabilityReport, PageKeys.HrmMonthlyLeaveReport,
        PageKeys.HrmLeaveAdjustmentReport, PageKeys.HrmBankTransferReport,
        PageKeys.HrmPayrollCostSummaryReport,
        PageKeys.AutomationGoogleSheet, PageKeys.AutomationFacebookMessenger
    ];

    public static async Task InitializeAsync(
        IServiceProvider services,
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
        await EnsureHostAdminAsync(scope.ServiceProvider, db, cancellationToken);
    }

    private static async Task EnsureHostAdminAsync(
        IServiceProvider serviceProvider,
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var hasHost = await db.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.IsHost && !u.IsDeleted, cancellationToken);
        if (hasHost)
        {
            return;
        }

        var hostRole = await db.Roles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.TenantId == null &&
                                      r.Name == SystemRoleNames.HostAdmin &&
                                      !r.IsDeleted,
                cancellationToken);
        if (hostRole is null)
        {
            hostRole = new AppRole
            {
                Name = SystemRoleNames.HostAdmin,
                NormalizedName = SystemRoleNames.HostAdmin.ToUpperInvariant(),
                Description = "Platform administrator.",
                IsSystem = true
            };
            db.Roles.Add(hostRole);
        }

        var hasher = serviceProvider.GetRequiredService<IPasswordHasher>();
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

        db.Users.Add(hostUser);
        db.UserRoles.Add(new UserRole
        {
            UserId = hostUser.Id,
            RoleId = hostRole.Id,
            TenantId = null
        });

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

        foreach (var tenant in tenants)
        {
            var hasOfficeTime = await db.OfficeTimeSetups
                .IgnoreQueryFilters()
                .AnyAsync(x => x.TenantId == tenant.Id && !x.IsDeleted, cancellationToken);

            if (!hasOfficeTime)
            {
                db.OfficeTimeSetups.Add(new OfficeTimeSetup
                {
                    TenantId = tenant.Id,
                    Name = "Default Office Time",
                    Code = "DEFAULT",
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = new TimeSpan(18, 0, 0),
                    BreakMinutes = 0,
                    StandardWorkHours = 8m,
                    HalfDayHours = 4m,
                    OvertimeEnabled = false,
                    OvertimeAfterMinutes = 0,
                    IsDefault = true,
                    Description = "Default office hours used when an employee has no shift assignment.",
                    IsActive = true,
                    CreationTime = now,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                });
                changed = true;
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
