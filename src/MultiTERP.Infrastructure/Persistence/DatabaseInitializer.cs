using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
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

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var now = DateTime.UtcNow;

        var alreadySeeded = await db.Users.IgnoreQueryFilters().AnyAsync(cancellationToken);
        if (alreadySeeded)
        {
            // Existing databases still receive the demo login accounts so the
            // seeded logins work. The routine is idempotent.
            await EnsureDemoAccountsAsync(db, hasher, now, cancellationToken);
            return;
        }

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

        db.OfficeTimeSetups.AddRange(
            new OfficeTimeSetup
            {
                TenantId = acme.Id,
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
                CreatorId = acmeAdmin.Id
            },
            new OfficeTimeSetup
            {
                TenantId = globex.Id,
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
        await SeedPayrollDemoDataAsync(db, now, cancellationToken);
    }

    /// <summary>
    /// Idempotently restores the demo tenants and their login accounts for
    /// databases that were already seeded (for example after a host-only
    /// bootstrap). Existing passwords and user changes are left untouched.
    /// </summary>
    private static async Task EnsureDemoAccountsAsync(
        ApplicationDbContext db,
        IPasswordHasher hasher,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var acme = await EnsureDemoTenantAsync(
            db,
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "Acme Corporation",
            "acme",
            "Enterprise",
            now,
            cancellationToken);
        var globex = await EnsureDemoTenantAsync(
            db,
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            "Globex Inc.",
            "globex",
            "Standard",
            now,
            cancellationToken);

        var acmeAdminRole = await EnsureTenantRoleAsync(db, acme, SystemRoleNames.TenantAdmin, cancellationToken);
        var acmeUserRole = await EnsureTenantRoleAsync(db, acme, SystemRoleNames.TenantUser, cancellationToken);
        var globexAdminRole = await EnsureTenantRoleAsync(db, globex, SystemRoleNames.TenantAdmin, cancellationToken);
        var globexUserRole = await EnsureTenantRoleAsync(db, globex, SystemRoleNames.TenantUser, cancellationToken);

        var acmeAdmin = await EnsureTenantUserAsync(
            db, hasher, acme, "admin@acme.local", "Acme Administrator", "Tenant@12345", cancellationToken);
        var acmeUser = await EnsureTenantUserAsync(
            db, hasher, acme, "user@acme.local", "Acme Sales User", "User@12345", cancellationToken);
        var globexAdmin = await EnsureTenantUserAsync(
            db, hasher, globex, "admin@globex.local", "Globex Administrator", "Tenant@12345", cancellationToken);

        await EnsureUserRoleAsync(db, acmeAdmin.Id, acmeAdminRole.Id, acme.Id, cancellationToken);
        await EnsureUserRoleAsync(db, acmeUser.Id, acmeUserRole.Id, acme.Id, cancellationToken);
        await EnsureUserRoleAsync(db, globexAdmin.Id, globexAdminRole.Id, globex.Id, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        // Role-level baseline: every standard user can read CRM/HRM/Sales pages.
        await EnsureBaselineRolePermissionsAsync(db, acme.Id, acmeUserRole.Id, now, cancellationToken);
        await EnsureBaselineRolePermissionsAsync(db, globex.Id, globexUserRole.Id, now, cancellationToken);

        // Direct user grant: the Acme sales user can create customer types on top of the role's read access.
        await EnsureUserPermissionAsync(
            db,
            acme.Id,
            acmeUser.Id,
            PageKeys.CrmCustomerTypes,
            canCreate: true,
            canRead: true,
            now,
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Tenant> EnsureDemoTenantAsync(
        ApplicationDbContext db,
        Guid id,
        string name,
        string slug,
        string plan,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);

        if (tenant is not null)
        {
            if (tenant.IsDeleted)
            {
                tenant.IsDeleted = false;
                tenant.DeletionTime = null;
                tenant.DeleterId = null;
            }

            return tenant;
        }

        tenant = new Tenant
        {
            Id = id,
            Name = name,
            Slug = slug,
            Plan = plan,
            IsActive = true
        };

        db.Tenants.Add(tenant);
        SeedTenantModules(db, tenant, now);

        return tenant;
    }

    private static async Task<AppRole> EnsureTenantRoleAsync(
        ApplicationDbContext db,
        Tenant tenant,
        string name,
        CancellationToken cancellationToken)
    {
        var normalizedName = name.ToUpperInvariant();
        var role = await db.Roles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                r => r.TenantId == tenant.Id && r.NormalizedName == normalizedName,
                cancellationToken);

        if (role is not null)
        {
            if (role.IsDeleted)
            {
                role.IsDeleted = false;
                role.DeletionTime = null;
                role.DeleterId = null;
            }

            return role;
        }

        role = new AppRole
        {
            TenantId = tenant.Id,
            Name = name,
            NormalizedName = normalizedName,
            Description = name == SystemRoleNames.TenantAdmin
                ? "Full access to every page the host has enabled for this tenant."
                : "Standard tenant user. Permissions are granted per user.",
            IsSystem = true
        };

        db.Roles.Add(role);
        return role;
    }

    private static async Task<AppUser> EnsureTenantUserAsync(
        ApplicationDbContext db,
        IPasswordHasher hasher,
        Tenant tenant,
        string email,
        string displayName,
        string password,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.NormalizeEmail();
        var user = await db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                u => u.TenantId == tenant.Id && u.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (user is not null)
        {
            if (user.IsDeleted)
            {
                user.IsDeleted = false;
                user.DeletionTime = null;
                user.DeleterId = null;
            }

            return user;
        }

        user = new AppUser
        {
            TenantId = tenant.Id,
            Email = email,
            NormalizedEmail = normalizedEmail,
            DisplayName = displayName,
            PasswordHash = hasher.Hash(password),
            IsHost = false,
            IsActive = true
        };

        db.Users.Add(user);
        return user;
    }

    private static async Task EnsureUserRoleAsync(
        ApplicationDbContext db,
        Guid userId,
        Guid roleId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var userRole = await db.UserRoles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                ur => ur.UserId == userId && ur.RoleId == roleId,
                cancellationToken);

        if (userRole is not null)
        {
            if (userRole.IsDeleted)
            {
                userRole.IsDeleted = false;
                userRole.DeletionTime = null;
                userRole.DeleterId = null;
            }

            return;
        }

        db.UserRoles.Add(new UserRole
        {
            UserId = userId,
            RoleId = roleId,
            TenantId = tenantId
        });
    }

    private static async Task EnsureBaselineRolePermissionsAsync(
        ApplicationDbContext db,
        Guid tenantId,
        Guid roleId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var existingPageKeys = await db.RolePermissions
            .IgnoreQueryFilters()
            .Where(p => p.RoleId == roleId)
            .Select(p => p.PageKey)
            .ToListAsync(cancellationToken);

        var existing = existingPageKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var pageKey in BaselineRoleReadPages)
        {
            if (!existing.Add(pageKey))
            {
                continue;
            }

            db.RolePermissions.Add(new RolePermission
            {
                TenantId = tenantId,
                RoleId = roleId,
                PageKey = pageKey,
                CanRead = true,
                CreationTime = now
            });
        }
    }

    private static async Task EnsureUserPermissionAsync(
        ApplicationDbContext db,
        Guid tenantId,
        Guid userId,
        string pageKey,
        bool canCreate,
        bool canRead,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var permission = await db.UserPermissions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                p => p.UserId == userId && p.PageKey == pageKey,
                cancellationToken);

        if (permission is not null)
        {
            if (permission.IsDeleted)
            {
                permission.IsDeleted = false;
                permission.DeletionTime = null;
                permission.DeleterId = null;
            }

            return;
        }

        db.UserPermissions.Add(new UserPermission
        {
            TenantId = tenantId,
            UserId = userId,
            PageKey = pageKey,
            CanCreate = canCreate,
            CanRead = canRead,
            CreationTime = now
        });
    }

    private static async Task SeedPayrollDemoDataAsync(
        ApplicationDbContext db,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var tenants = await db.Tenants
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        foreach (var tenant in tenants)
        {
            var creatorId = await db.Users
                .IgnoreQueryFilters()
                .Where(u => u.TenantId == tenant.Id && !u.IsDeleted)
                .OrderBy(u => u.Email)
                .Select(u => (Guid?)u.Id)
                .FirstOrDefaultAsync(cancellationToken);

            creatorId ??= await db.Users
                .IgnoreQueryFilters()
                .Where(u => u.IsHost && !u.IsDeleted)
                .OrderBy(u => u.Email)
                .Select(u => (Guid?)u.Id)
                .FirstOrDefaultAsync(cancellationToken);

            await SeedPayrollDemoDataForTenantAsync(db, tenant, creatorId, now, cancellationToken);
            await SeedBenefitsWelfareDemoDataForTenantAsync(db, tenant, creatorId, now, cancellationToken);
            db.ChangeTracker.Clear();
        }
    }

    private static readonly JsonSerializerOptions PayrollDemoJsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly (string Code, string Name, string Type, string Calculation, decimal Amount, decimal Percent,
        string Base, bool Taxable, bool Statutory, bool IncludeInGross, int Order, string Description)[] PayrollDemoComponents =
    [
        ("SC-001", "Basic Pay", "Earning", "Fixed", 0m, 0m, "Basic", true, false, true, 1, "Core fixed pay component."),
        ("SC-002", "House Rent Allowance", "Earning", "Percentage", 0m, 40m, "Basic", true, false, true, 2, "Housing allowance calculated on basic pay."),
        ("SC-003", "Conveyance Allowance", "Earning", "Fixed", 150m, 0m, "Basic", true, false, true, 3, "Monthly commuting allowance."),
        ("SC-004", "Medical Allowance", "Earning", "Fixed", 200m, 0m, "Basic", false, false, true, 4, "Medical expense reimbursement allowance."),
        ("SC-005", "Special Allowance", "Earning", "Percentage", 0m, 10m, "Basic", true, false, true, 5, "Role-based special allowance."),
        ("SC-006", "Overtime Pay", "Earning", "Fixed", 0m, 0m, "Basic", true, false, true, 6, "Approved overtime compensation."),
        ("SC-007", "Shift Allowance", "Earning", "Fixed", 120m, 0m, "Basic", true, false, true, 7, "Night and rotating shift allowance."),
        ("SC-008", "Performance Bonus", "Earning", "Percentage", 0m, 5m, "Basic", true, false, true, 8, "Recurring performance bonus component."),
        ("SC-009", "Income Tax", "Deduction", "Percentage", 0m, 10m, "Gross", false, false, false, 9, "Withholding tax calculated on gross earnings."),
        ("SC-010", "Provident Fund", "Deduction", "Percentage", 0m, 8m, "Basic", false, true, false, 10, "Employee provident fund contribution."),
        ("SC-011", "Health Insurance", "Deduction", "Fixed", 80m, 0m, "Basic", false, false, false, 11, "Employee share of group health insurance."),
        ("SC-012", "Loan Recovery", "Deduction", "Fixed", 0m, 0m, "Basic", false, false, false, 12, "Salary-linked loan recovery component."),
        ("SC-013", "Late Attendance", "Deduction", "Fixed", 25m, 0m, "Basic", false, false, false, 13, "Late attendance penalty component."),
        ("SC-014", "Welfare Fund", "Deduction", "Fixed", 30m, 0m, "Basic", false, false, false, 14, "Employee welfare fund contribution.")
    ];

    private static readonly string[] PayrollDemoStructureNames =
    [
        "Entry Level Structure", "Associate Structure", "Professional Structure", "Senior Professional Structure",
        "Lead Structure", "Manager Structure", "Senior Manager Structure", "Operations Structure",
        "Sales Structure", "Engineering Structure", "Finance Structure", "Executive Structure"
    ];

    private static readonly string[] PayrollDemoPolicyNames =
    [
        "Standard Monthly Payroll Policy", "Sales Commission Policy", "Engineering Overtime Policy",
        "Operations Shift Policy", "Executive Tax Policy", "Contract Staff Policy", "Intern Stipend Policy",
        "Part-Time Attendance Policy", "Branch Late Deduction Policy", "Provident Fund Policy",
        "Festival Bonus Policy", "Annual Compliance Policy"
    ];

    private static readonly (string First, string Last)[] PayrollDemoPeople =
    [
        ("Aarav", "Mehta"), ("Sofia", "Garcia"), ("Liam", "Johnson"), ("Priya", "Sharma"),
        ("Noah", "Williams"), ("Emma", "Brown"), ("Ethan", "Davis"), ("Olivia", "Miller"),
        ("Lucas", "Wilson"), ("Mia", "Moore"), ("Arjun", "Patel"), ("Chloe", "Taylor")
    ];

    private static readonly string[] PayrollDemoBonusTitles =
    [
        "Annual Performance Bonus", "Quarterly Sales Incentive", "Project Completion Bonus", "Festival Bonus",
        "Customer Referral Bonus", "Retention Bonus", "Team Leadership Award", "Overtime Incentive",
        "Year-End Bonus", "Onboarding Referral Bonus", "Excellence Award", "Commission Payout"
    ];

    private static readonly string[] PayrollDemoDeductionDescriptions =
    [
        "Personal loan installment recovery", "Salary advance recovery installment", "Late attendance fine",
        "Canteen and welfare charges", "Equipment recovery adjustment", "Travel advance settlement"
    ];

    private static decimal RoundDemoMoney(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static (decimal Gross, decimal Deductions, decimal Net,
        List<PayrollBreakdownItemDto> Earnings, List<PayrollBreakdownItemDto> DeductionItems)
        CalculateDemoStructureBreakdown(IEnumerable<SalaryStructureItem>? items, decimal basicSalary)
    {
        var basic = RoundDemoMoney(basicSalary);
        var earnings = new List<PayrollBreakdownItemDto> { new("Basic Salary", basic) };
        var deductionItems = new List<PayrollBreakdownItemDto>();
        var runningGrossBase = basic;
        decimal earningItems = 0m;
        decimal deductionItemsTotal = 0m;

        foreach (var item in (items ?? []).OrderBy(x => x.DisplayOrder).ThenBy(x => x.SalaryComponentId))
        {
            var component = item.SalaryComponent;
            if (component is null)
            {
                continue;
            }

            var baseAmount = string.Equals(item.PercentageBase, "Gross", StringComparison.OrdinalIgnoreCase)
                ? runningGrossBase
                : basic;
            var amount = string.Equals(item.CalculationType, "Percentage", StringComparison.OrdinalIgnoreCase)
                ? RoundDemoMoney(baseAmount * item.Percentage / 100m)
                : RoundDemoMoney(item.Amount);
            amount = Math.Max(0m, amount);

            if (string.Equals(component.ComponentType, "Deduction", StringComparison.OrdinalIgnoreCase))
            {
                deductionItems.Add(new PayrollBreakdownItemDto(component.Name, amount));
                deductionItemsTotal += amount;
            }
            else
            {
                earnings.Add(new PayrollBreakdownItemDto(component.Name, amount));
                earningItems += amount;
                if (component.IncludeInGross)
                {
                    runningGrossBase += amount;
                }
            }
        }

        var gross = RoundDemoMoney(basic + earningItems);
        var deductions = RoundDemoMoney(deductionItemsTotal);
        return (gross, deductions, RoundDemoMoney(gross - deductions), earnings, deductionItems);
    }

    private static async Task SeedPayrollDemoDataForTenantAsync(
        ApplicationDbContext db,
        Tenant tenant,
        Guid? creatorId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var today = now.Date;
        var slugUpper = tenant.Slug.Trim().ToUpperInvariant();
        var shortCode = slugUpper == "GLOBEX" ? "GLBX" : slugUpper;
        var prefix = tenant.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? shortCode;

        // 1. Ensure a usable company / branch and HRM lookups exist for the tenant.
        var branches = await db.Branches
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        var branch = branches.FirstOrDefault(x => x.IsActive) ?? branches.FirstOrDefault();
        if (branch is null)
        {
            var baseCode = $"{shortCode}-HQ";
            var existingBranchCodes = await db.Branches.IgnoreQueryFilters()
                .Where(x => x.TenantId == tenant.Id)
                .Select(x => x.Code)
                .ToListAsync(cancellationToken);
            var code = baseCode;
            var suffix = 2;
            while (existingBranchCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
            {
                code = $"{baseCode}-{suffix++}";
            }

            branch = new Branch
            {
                TenantId = tenant.Id,
                Name = $"{prefix} Headquarters",
                Code = code,
                ContactPerson = "Jordan Lee",
                Email = $"hq@{tenant.Slug}.example",
                Phone = "+1 555 0100",
                AddressLine1 = "1 Corporate Plaza",
                City = "Springfield",
                State = "IL",
                PostalCode = "62701",
                Country = "United States",
                IsHeadOffice = true,
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.Branches.Add(branch);
            branches.Add(branch);
        }
        else if (!branch.IsActive)
        {
            branch.IsActive = true;
            branch.LastModificationTime = now;
            branch.LastModifierId = creatorId;
            branch.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        if (!await db.CompanySetups.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenant.Id, cancellationToken))
        {
            db.CompanySetups.Add(new CompanySetup
            {
                TenantId = tenant.Id,
                CompanyName = tenant.Name,
                LegalName = tenant.Name,
                CompanyCode = shortCode,
                Email = $"hr@{tenant.Slug}.example",
                Phone = "+1 555 0100",
                AddressLine1 = "1 Corporate Plaza",
                City = "Springfield",
                State = "IL",
                PostalCode = "62701",
                Country = "United States",
                CurrencyCode = "USD",
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
        }

        var departments = await db.Departments
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        foreach (var (code, name) in new[] { ("ENG", "Engineering"), ("SAL", "Sales"), ("FIN", "Finance"), ("OPS", "Operations"), ("HR", "Human Resources") })
        {
            if (departments.Count >= 3)
            {
                break;
            }

            if (departments.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var department = new Department
            {
                TenantId = tenant.Id,
                Name = name,
                Code = code,
                Description = $"{name} department",
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.Departments.Add(department);
            departments.Add(department);
        }

        departments = departments.OrderBy(x => x.Code).ToList();

        var sections = await db.Sections
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        foreach (var department in departments.Take(3))
        {
            if (sections.Count >= 3)
            {
                break;
            }

            var code = $"SEC-{department.Code}";
            if (sections.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var section = new Section
            {
                TenantId = tenant.Id,
                DepartmentId = department.Id,
                Name = $"{department.Name} Operations",
                Code = code,
                Description = $"{department.Name} operations section",
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.Sections.Add(section);
            sections.Add(section);
        }

        sections = sections.OrderBy(x => x.Code).ToList();

        var designations = await db.Designations
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        foreach (var (code, name) in new[] { ("SWE", "Software Engineer"), ("SALES-EXEC", "Sales Executive"), ("OPS-MGR", "Operations Manager"), ("FIN-ANALYST", "Finance Analyst"), ("HR-GEN", "HR Generalist") })
        {
            if (designations.Count >= 3)
            {
                break;
            }

            if (designations.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var designation = new Designation
            {
                TenantId = tenant.Id,
                Name = name,
                Code = code,
                Description = $"{name} designation",
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.Designations.Add(designation);
            designations.Add(designation);
        }

        designations = designations.OrderBy(x => x.Code).ToList();

        var jobGrades = await db.JobGrades
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        foreach (var (code, name) in new[] { ("JG-1", "Associate"), ("JG-2", "Professional"), ("JG-4", "Senior Professional") })
        {
            if (jobGrades.Count >= 3)
            {
                break;
            }

            if (jobGrades.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var jobGrade = new JobGrade
            {
                TenantId = tenant.Id,
                Name = name,
                Code = code,
                Description = $"{name} grade",
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.JobGrades.Add(jobGrade);
            jobGrades.Add(jobGrade);
        }

        jobGrades = jobGrades.OrderBy(x => x.Code).ToList();

        var employeeTypes = await db.EmployeeTypes
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        foreach (var (code, name) in new[] { ("FT", "Full Time"), ("CT", "Contract"), ("PT", "Part Time") })
        {
            if (employeeTypes.Count >= 2)
            {
                break;
            }

            if (employeeTypes.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var employeeType = new EmployeeType
            {
                TenantId = tenant.Id,
                Name = name,
                Code = code,
                Description = $"{name} employment",
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.EmployeeTypes.Add(employeeType);
            employeeTypes.Add(employeeType);
        }

        employeeTypes = employeeTypes.OrderBy(x => x.Code).ToList();

        var shifts = await db.Shifts
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        if (shifts.Count == 0)
        {
            var shift = new Shift
            {
                TenantId = tenant.Id,
                Name = "Day Shift",
                Code = "DAY",
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                Description = "Standard business hours",
                IsActive = true,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.Shifts.Add(shift);
            shifts.Add(shift);
        }

        await db.SaveChangesAsync(cancellationToken);

        var departmentById = departments.ToDictionary(x => x.Id);
        var sectionById = sections.ToDictionary(x => x.Id);
        var designationById = designations.ToDictionary(x => x.Id);
        var jobGradeById = jobGrades.ToDictionary(x => x.Id);
        var employeeTypeById = employeeTypes.ToDictionary(x => x.Id);

        // 2. Ensure 12 demo employees so every employee-driven payroll page has data.
        var existingEmployees = await db.Employees
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.EmployeeNo)
            .ToListAsync(cancellationToken);

        var demoEmployees = new List<Employee>();
        for (var i = 0; i < 12; i++)
        {
            var employeeNo = $"{shortCode}-D{i + 1:000}";
            var employee = existingEmployees.FirstOrDefault(x =>
                string.Equals(x.EmployeeNo, employeeNo, StringComparison.OrdinalIgnoreCase));

            if (employee is null)
            {
                var (first, last) = PayrollDemoPeople[i];
                var fullName = $"{first} {last}";
                var department = departments[i % departments.Count];
                var section = sections[i % sections.Count];
                var designation = designations[i % designations.Count];
                var jobGrade = jobGrades[i % jobGrades.Count];
                var employeeType = employeeTypes[i % employeeTypes.Count];
                var shift = shifts[i % shifts.Count];
                var monthlySalary = 3800m + i * 350m;

                employee = new Employee
                {
                    TenantId = tenant.Id,
                    EmployeeNo = employeeNo,
                    FirstName = first,
                    LastName = last,
                    PreferredName = first,
                    DateOfBirth = new DateTime(1985 + (i % 10), (i % 12) + 1, 10 + (i % 15)),
                    Gender = i % 2 == 0 ? "Male" : "Female",
                    MaritalStatus = i % 3 == 0 ? "Married" : "Single",
                    BloodGroup = i % 2 == 0 ? "O+" : "A+",
                    Nationality = "United States",
                    Email = $"{first.ToLowerInvariant()}.{last.ToLowerInvariant()}.{i + 1:000}@{tenant.Slug}.example",
                    PhoneNumber = $"+1 555 01{i + 10:00}",
                    PresentAddress = $"{100 + i} Market Street",
                    PresentCity = "Springfield",
                    PresentState = "IL",
                    PresentPostalCode = "62701",
                    PresentCountry = "United States",
                    PermanentAddress = $"{200 + i} Oak Avenue",
                    PermanentCity = "Springfield",
                    PermanentState = "IL",
                    PermanentPostalCode = "62701",
                    PermanentCountry = "United States",
                    WorkLocation = branch.City ?? "Springfield",
                    DepartmentId = department.Id,
                    SectionId = section.Id,
                    DesignationId = designation.Id,
                    Designation = designation.Name,
                    JobGradeId = jobGrade.Id,
                    EmployeeTypeId = employeeType.Id,
                    ShiftId = shift.Id,
                    BranchId = branch.Id,
                    JoinedOn = today.AddMonths(-(24 - i)),
                    EmploymentStatus = "Active",
                    MonthlySalary = monthlySalary,
                    IsActive = true,
                    BankName = "First National Bank",
                    BankAccountTitle = fullName,
                    BankAccountNumber = $"1000{shortCode}{i + 1:0000}",
                    BankBranch = "Springfield Main",
                    BankRoutingNumber = "021000021",
                    TaxIdentifier = $"TAX-{shortCode}-{i + 1:000}",
                    SocialSecurityNumber = $"SSN-{shortCode}-{i + 1:000}",
                    ProvidentFundNumber = $"PF-{shortCode}-{i + 1:000}",
                    Remarks = "Payroll demo employee.",
                    CreationTime = now,
                    CreatorId = creatorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                db.Employees.Add(employee);
                existingEmployees.Add(employee);
            }

            demoEmployees.Add(employee);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 3. Salary components (master earning / deduction heads).
        var components = await db.SalaryComponents
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
        foreach (var def in PayrollDemoComponents)
        {
            if (components.Any(x => string.Equals(x.Code, def.Code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var component = new SalaryComponent
            {
                TenantId = tenant.Id,
                Name = def.Name,
                Code = def.Code,
                ComponentType = def.Type,
                CalculationType = def.Calculation,
                DefaultAmount = def.Amount,
                Percentage = def.Percent,
                PercentageBase = def.Base,
                IsTaxable = def.Taxable,
                IsStatutory = def.Statutory,
                IncludeInGross = def.IncludeInGross,
                DisplayOrder = def.Order,
                IsActive = true,
                Description = def.Description,
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.SalaryComponents.Add(component);
            components.Add(component);
        }

        await db.SaveChangesAsync(cancellationToken);
        var componentByCode = components
            .GroupBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        // 4. Salary structures with their reusable component lines.
        var existingStructures = await db.SalaryStructures
            .Where(x => x.TenantId == tenant.Id)
            .Include(x => x.Items)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < 12; i++)
        {
            var code = $"SS-{i + 1:000}";
            if (existingStructures.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var structure = new SalaryStructure
            {
                TenantId = tenant.Id,
                Name = PayrollDemoStructureNames[i],
                Code = code,
                BranchId = branch.Id,
                EffectiveFrom = today.AddMonths(-12),
                PayFrequency = "Monthly",
                Currency = "USD",
                IsDefault = i == 0,
                IsActive = true,
                Description = $"Demo salary structure for {PayrollDemoStructureNames[i]}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };

            var itemDefs = new (string ComponentCode, string Calculation, decimal Amount, decimal Percent, string Base)[]
            {
                ("SC-002", "Percentage", 0m, 35m + (i % 4) * 5m, "Basic"),
                ("SC-003", "Fixed", 150m + i * 10m, 0m, "Basic"),
                ("SC-004", "Fixed", 200m, 0m, "Basic"),
                ("SC-005", "Percentage", 0m, 8m + (i % 3) * 2m, "Basic"),
                ("SC-010", "Percentage", 0m, 8m, "Basic"),
                ("SC-009", "Percentage", 0m, 10m, "Gross")
            };

            for (var j = 0; j < itemDefs.Length; j++)
            {
                if (!componentByCode.TryGetValue(itemDefs[j].ComponentCode, out var component))
                {
                    continue;
                }

                structure.Items.Add(new SalaryStructureItem
                {
                    TenantId = tenant.Id,
                    SalaryStructureId = structure.Id,
                    SalaryComponentId = component.Id,
                    SalaryComponent = component,
                    CalculationType = itemDefs[j].Calculation,
                    Amount = itemDefs[j].Amount,
                    Percentage = itemDefs[j].Percent,
                    PercentageBase = itemDefs[j].Base,
                    DisplayOrder = j + 1,
                    CreationTime = now,
                    CreatorId = creatorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                });
            }

            db.SalaryStructures.Add(structure);
            existingStructures.Add(structure);
        }

        await db.SaveChangesAsync(cancellationToken);

        var structures = await db.SalaryStructures
            .Where(x => x.TenantId == tenant.Id)
            .Include(x => x.Items)
            .ThenInclude(x => x.SalaryComponent)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        var structureByCode = structures
            .GroupBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreationTime).First(), StringComparer.OrdinalIgnoreCase);
        var structureById = structures.ToDictionary(x => x.Id);

        // 5. Employee salary assignments.
        var existingAssignments = await db.EmployeeSalaryAssignments
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        var assignmentByEmployee = new Dictionary<Guid, EmployeeSalaryAssignment>();
        for (var i = 0; i < demoEmployees.Count; i++)
        {
            var employee = demoEmployees[i];
            var assignment = existingAssignments
                .Where(x => x.EmployeeId == employee.Id)
                .OrderByDescending(x => x.EffectiveFrom)
                .ThenByDescending(x => x.CreationTime)
                .FirstOrDefault();

            if (assignment is null)
            {
                var structure = structureByCode.TryGetValue($"SS-{i + 1:000}", out var mapped)
                    ? mapped
                    : structures[i % structures.Count];
                var basic = 3800m + i * 350m;
                var totals = CalculateDemoStructureBreakdown(structure.Items, basic);
                assignment = new EmployeeSalaryAssignment
                {
                    TenantId = tenant.Id,
                    EmployeeId = employee.Id,
                    SalaryStructureId = structure.Id,
                    BranchId = branch.Id,
                    EffectiveFrom = new DateTime(today.Year, 1, 1),
                    BasicSalary = basic,
                    GrossSalary = totals.Gross,
                    TotalDeductions = totals.Deductions,
                    NetSalary = totals.Net,
                    Currency = "USD",
                    PayFrequency = "Monthly",
                    PaymentMethod = i % 3 == 0 ? "Cash" : "Bank Transfer",
                    Status = "Active",
                    Remarks = "Initial demo salary assignment.",
                    CreationTime = now,
                    CreatorId = creatorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                db.EmployeeSalaryAssignments.Add(assignment);
                existingAssignments.Add(assignment);
            }

            assignmentByEmployee[employee.Id] = assignment;
        }

        await db.SaveChangesAsync(cancellationToken);

        // 6. Payroll policies and calculation rules.
        var existingPolicies = await db.PayrollPolicyRules
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < 12; i++)
        {
            var code = $"PP-{i + 1:000}";
            if (existingPolicies.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var policy = new PayrollPolicyRule
            {
                TenantId = tenant.Id,
                Name = PayrollDemoPolicyNames[i],
                Code = code,
                BranchId = i % 2 == 0 ? branch.Id : null,
                EffectiveFrom = i == 0 ? new DateTime(today.Year - 1, 1, 1) : today.AddMonths(-(i % 6 + 1)),
                WorkingDaysPerMonth = i % 3 == 0 ? 26m : 22m,
                WorkingHoursPerDay = 8m,
                AttendanceIntegrationEnabled = true,
                AbsentDeductionEnabled = true,
                LateGraceMinutes = 10m + (i % 3) * 5m,
                AllowedLateCount = 3,
                LateDeductionEnabled = i % 3 == 0,
                LateDeductionAmount = i % 3 == 0 ? 25m : 0m,
                OvertimeEnabled = true,
                OvertimeRateMultiplier = i % 2 == 0 ? 1.5m : 2m,
                BonusIncluded = true,
                TaxEnabled = i % 4 != 3,
                TaxPercentage = i % 4 == 3 ? 0m : 10m + (i % 3) * 2m,
                ProvidentFundEnabled = i % 2 == 0,
                ProvidentFundEmployeePercent = i % 2 == 0 ? 8m : 0m,
                ProvidentFundEmployerPercent = i % 2 == 0 ? 8m : 0m,
                RoundOffMode = i % 4 == 0 ? "Nearest" : "None",
                IsDefault = i == 0,
                IsActive = true,
                Description = $"Demo payroll policy: {PayrollDemoPolicyNames[i]}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.PayrollPolicyRules.Add(policy);
            existingPolicies.Add(policy);
        }

        // 7. Salary increments / adjustments.
        var existingIncrements = await db.SalaryIncrementAdjustments
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < demoEmployees.Count; i++)
        {
            var employee = demoEmployees[i];
            var reason = $"Demo payroll adjustment #{i + 1:00} for {employee.EmployeeNo}: annual review.";
            if (existingIncrements.Any(x => x.EmployeeId == employee.Id && x.Reason == reason))
            {
                continue;
            }

            var basic = assignmentByEmployee.TryGetValue(employee.Id, out var currentAssignment)
                ? currentAssignment.BasicSalary
                : 3800m + i * 350m;
            decimal previous;
            decimal updated;
            string adjustmentType;
            string status;
            DateTime? appliedAt = null;
            if (i <= 6)
            {
                previous = RoundDemoMoney(basic - (150m + i * 10m));
                updated = basic;
                adjustmentType = "Increment";
                status = "Applied";
                appliedAt = now.AddDays(-(30 - i * 2));
            }
            else
            {
                previous = basic;
                if (i == 10)
                {
                    updated = RoundDemoMoney(basic - 100m);
                    adjustmentType = "Decrement";
                }
                else if (i == 9)
                {
                    updated = RoundDemoMoney(basic + 120m);
                    adjustmentType = "Adjustment";
                }
                else
                {
                    updated = RoundDemoMoney(basic + 250m + i * 20m);
                    adjustmentType = "Increment";
                }

                status = "Recorded";
            }

            var incrementAmount = RoundDemoMoney(updated - previous);
            var incrementPercent = previous > 0m
                ? RoundDemoMoney(incrementAmount / previous * 100m)
                : 0m;
            var increment = new SalaryIncrementAdjustment
            {
                TenantId = tenant.Id,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                EffectiveDate = today.AddMonths(-(i % 6 + 1)),
                AdjustmentType = adjustmentType,
                PreviousBasicSalary = previous,
                NewBasicSalary = updated,
                IncrementAmount = incrementAmount,
                IncrementPercent = incrementPercent,
                Reason = reason,
                Status = status,
                AppliedAt = appliedAt,
                AppliedBy = appliedAt.HasValue ? creatorId : null,
                CreationTime = now.AddDays(-(40 - i)),
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.SalaryIncrementAdjustments.Add(increment);
            existingIncrements.Add(increment);
        }

        // 8. Bonus / incentive entries and deduction / other adjustments.
        var existingBonuses = await db.BonusIncentiveEntries
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var existingDeductions = await db.PayrollDeductionAdjustments
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < demoEmployees.Count; i++)
        {
            var employee = demoEmployees[i];
            var period = new DateTime(today.Year, today.Month, 1).AddMonths(-(i % 3));
            var bonusRemarks = $"Demo payroll bonus entry #{i + 1:00}.";
            if (!existingBonuses.Any(x => x.EmployeeId == employee.Id && x.Remarks == bonusRemarks))
            {
                var bonusStatus = i % 4 == 0 ? "Pending" : i % 4 == 3 ? "Rejected" : "Approved";
                var bonus = new BonusIncentiveEntry
                {
                    TenantId = tenant.Id,
                    EmployeeId = employee.Id,
                    BranchId = branch.Id,
                    EntryType = new[] { "Bonus", "Incentive", "Commission", "Ex-gratia" }[i % 4],
                    Title = PayrollDemoBonusTitles[i],
                    PayYear = period.Year,
                    PayMonth = period.Month,
                    Amount = 100m + i * 25m + (i % 4) * 10m,
                    IsTaxable = i % 3 != 0,
                    Status = bonusStatus,
                    ApprovedAt = bonusStatus == "Pending" ? null : now.AddDays(-(i + 5)),
                    Remarks = bonusRemarks,
                    CreationTime = now.AddDays(-(25 - i)),
                    CreatorId = creatorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                db.BonusIncentiveEntries.Add(bonus);
                existingBonuses.Add(bonus);
            }

            var deductionRemarks = $"Demo payroll deduction entry #{i + 1:00}.";
            if (!existingDeductions.Any(x => x.EmployeeId == employee.Id && x.Remarks == deductionRemarks))
            {
                var deductionStatus = i % 4 == 0 ? "Pending" : i % 4 == 3 ? "Rejected" : "Approved";
                var deduction = new PayrollDeductionAdjustment
                {
                    TenantId = tenant.Id,
                    EmployeeId = employee.Id,
                    BranchId = branch.Id,
                    DeductionType = new[] { "Loan", "Salary Advance", "Fine", "Other" }[i % 4],
                    Description = PayrollDemoDeductionDescriptions[i % PayrollDemoDeductionDescriptions.Length],
                    PayYear = period.Year,
                    PayMonth = period.Month,
                    Amount = 40m + i * 12m,
                    RecoveryMode = i % 2 == 0 ? "Installment" : "One-time",
                    Status = deductionStatus,
                    ApprovedAt = deductionStatus == "Pending" ? null : now.AddDays(-(i + 4)),
                    Remarks = deductionRemarks,
                    CreationTime = now.AddDays(-(24 - i)),
                    CreatorId = creatorId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                };
                db.PayrollDeductionAdjustments.Add(deduction);
                existingDeductions.Add(deduction);
            }
        }

        // 9. Current-period payroll inputs.
        var existingInputs = await db.PayrollInputs
            .Where(x => x.TenantId == tenant.Id && x.PayYear == today.Year && x.PayMonth == today.Month)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < demoEmployees.Count; i++)
        {
            var employee = demoEmployees[i];
            if (existingInputs.Any(x => x.EmployeeId == employee.Id))
            {
                continue;
            }

            const decimal workingDays = 26m;
            var absentDays = i % 5 == 0 ? 1m : 0m;
            var paidLeaveDays = i % 4 == 0 ? 1m : 0m;
            var input = new PayrollInput
            {
                TenantId = tenant.Id,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                PayYear = today.Year,
                PayMonth = today.Month,
                WorkingDays = workingDays,
                PresentDays = workingDays - absentDays - paidLeaveDays,
                PaidLeaveDays = paidLeaveDays,
                AbsentDays = absentDays,
                OvertimeHours = i % 3 == 0 ? 4m + (i % 4) * 2m : 0m,
                LateCount = i % 4 == 0 ? 2 : 0,
                Source = i % 3 == 0 ? "Attendance" : "Manual",
                Remarks = $"Demo payroll input for {today.Month:00}/{today.Year}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            db.PayrollInputs.Add(input);
            existingInputs.Add(input);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 10. Payroll runs across the last three months with mixed workflow states.
        var existingRuns = await db.PayrollRuns
            .Where(x => x.TenantId == tenant.Id)
            .Include(x => x.Lines)
            .ToListAsync(cancellationToken);
        var runStatuses = new[]
        {
            "Disbursed", "Disbursed", "Rejected", "Approved",
            "Disbursed", "Disbursed", "Reviewed", "Processed",
            "Draft", "Processed", "Reviewed", "Approved"
        };
        var monthOffsets = new[] { -2, -2, -2, -2, -1, -1, -1, -1, 0, 0, 0, 0 };

        for (var i = 0; i < runStatuses.Length; i++)
        {
            var status = runStatuses[i];
            var periodStart = new DateTime(today.Year, today.Month, 1).AddMonths(monthOffsets[i]);
            var year = periodStart.Year;
            var month = periodStart.Month;
            var periodEnd = periodStart.AddMonths(1).AddDays(-1);
            var payDate = periodEnd > today ? today : periodEnd;
            var batch = (char)('A' + (i % 4));
            var title = $"Payroll - {periodStart:MMMM yyyy} - Batch {batch}";
            if (existingRuns.Any(x =>
                    x.PayYear == year &&
                    x.PayMonth == month &&
                    x.BranchId == branch.Id &&
                    string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var prefixNo = $"PR-{year}{month:00}-";
            var sequence = existingRuns.Count(x => x.RunNo.StartsWith(prefixNo, StringComparison.OrdinalIgnoreCase)) + 1;
            string runNo;
            do
            {
                runNo = $"{prefixNo}{sequence:000}";
                sequence++;
            }
            while (existingRuns.Any(x => string.Equals(x.RunNo, runNo, StringComparison.OrdinalIgnoreCase)));

            var anchor = payDate;
            var creationTime = anchor.AddDays(-5);
            var processedAt = anchor.AddDays(-4);
            var reviewedAt = anchor.AddDays(-3);
            var approvedAt = anchor.AddDays(-2);
            var disbursedAt = anchor.AddDays(-1);
            var hasProcess = status != "Draft";
            var hasReview = status is "Reviewed" or "Approved" or "Rejected" or "Disbursed";
            var hasApproval = status is "Approved" or "Rejected" or "Disbursed";
            var isDisbursed = status == "Disbursed";

            var run = new PayrollRun
            {
                TenantId = tenant.Id,
                RunNo = runNo,
                Title = title,
                PayYear = year,
                PayMonth = month,
                PayDate = payDate,
                BranchId = branch.Id,
                PayFrequency = "Monthly",
                Status = status,
                Notes = status == "Draft"
                    ? $"Draft payroll for {periodStart:MMMM yyyy} (Batch {batch}) awaiting processing."
                    : $"Demo payroll run for {periodStart:MMMM yyyy} (Batch {batch}).",
                ProcessedBy = hasProcess ? creatorId : null,
                ProcessedAt = hasProcess ? processedAt : null,
                ReviewedBy = hasReview ? creatorId : null,
                ReviewedAt = hasReview ? reviewedAt : null,
                ReviewRemarks = hasReview ? "Verified by payroll review." : null,
                ApprovedBy = hasApproval ? creatorId : null,
                ApprovedAt = hasApproval ? approvedAt : null,
                ApprovalRemarks = status == "Rejected"
                    ? "Rejected due to variance in overtime claim."
                    : hasApproval ? "Approved for disbursement." : null,
                PaymentMethod = isDisbursed ? new[] { "Bank Transfer", "Cash", "Cheque" }[i % 3] : null,
                PaymentReference = isDisbursed ? $"PAY-{year}{month:00}-{i + 1:000}" : null,
                DisbursedBy = isDisbursed ? creatorId : null,
                DisbursedAt = isDisbursed ? disbursedAt : null,
                CreationTime = creationTime,
                CreatorId = creatorId,
                LastModificationTime = status == "Draft" ? null : anchor,
                LastModifierId = status == "Draft" ? null : creatorId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };

            if (status != "Draft")
            {
                decimal grossTotal = 0m;
                decimal deductionTotal = 0m;
                decimal netTotal = 0m;
                for (var e = 0; e < demoEmployees.Count; e++)
                {
                    var employee = demoEmployees[e];
                    if (!assignmentByEmployee.TryGetValue(employee.Id, out var assignment))
                    {
                        continue;
                    }

                    var structure = assignment.SalaryStructureId is Guid structureId &&
                                    structureById.TryGetValue(structureId, out var assignedStructure)
                        ? assignedStructure
                        : structures[e % structures.Count];
                    var basic = RoundDemoMoney(assignment.BasicSalary);
                    var breakdown = CalculateDemoStructureBreakdown(structure.Items, basic);
                    var taxAmount = breakdown.DeductionItems
                        .Where(x => x.Name == "Income Tax")
                        .Sum(x => x.Amount);
                    var pfAmount = breakdown.DeductionItems
                        .Where(x => x.Name == "Provident Fund")
                        .Sum(x => x.Amount);
                    var department = employee.DepartmentId is Guid departmentId &&
                                     departmentById.TryGetValue(departmentId, out var assignedDepartment)
                        ? assignedDepartment.Name
                        : null;
                    var designation = employee.DesignationId is Guid designationId &&
                                      designationById.TryGetValue(designationId, out var assignedDesignation)
                        ? assignedDesignation.Name
                        : employee.Designation;

                    var line = new PayrollRunLine
                    {
                        TenantId = tenant.Id,
                        PayrollRunId = run.Id,
                        EmployeeId = employee.Id,
                        EmployeeNo = employee.EmployeeNo,
                        EmployeeName = $"{employee.FirstName} {employee.LastName}".Trim(),
                        DepartmentName = department,
                        BranchName = branch.Name,
                        DesignationName = designation,
                        BasicSalary = basic,
                        StructureGross = breakdown.Gross,
                        TotalEarnings = breakdown.Gross,
                        TotalDeductions = breakdown.Deductions,
                        NetPay = breakdown.Net,
                        WorkingDays = 26m,
                        PresentDays = 26m,
                        PaidLeaveDays = 0m,
                        AbsentDays = 0m,
                        OvertimeHours = 0m,
                        OvertimeAmount = 0m,
                        BonusAmount = 0m,
                        LopAmount = 0m,
                        OtherDeductionAmount = 0m,
                        TaxAmount = RoundDemoMoney(taxAmount),
                        ProvidentFundAmount = RoundDemoMoney(pfAmount),
                        EmployerPfAmount = 0m,
                        IsVerified = hasReview,
                        VerifiedBy = hasReview ? creatorId : null,
                        VerifiedAt = hasReview ? reviewedAt : null,
                        Remarks = status == "Rejected"
                            ? "Included in rejected payroll batch."
                            : "Demo payroll line.",
                        EarningBreakdownJson = JsonSerializer.Serialize(breakdown.Earnings, PayrollDemoJsonOptions),
                        DeductionBreakdownJson = JsonSerializer.Serialize(breakdown.DeductionItems, PayrollDemoJsonOptions),
                        CreationTime = processedAt,
                        CreatorId = creatorId,
                        ConcurrencyStamp = Guid.NewGuid().ToString("N")
                    };
                    run.Lines.Add(line);
                    grossTotal += line.TotalEarnings;
                    deductionTotal += line.TotalDeductions;
                    netTotal += line.NetPay;
                }

                run.EmployeeCount = run.Lines.Count;
                run.GrossTotal = RoundDemoMoney(grossTotal);
                run.DeductionTotal = RoundDemoMoney(deductionTotal);
                run.NetTotal = RoundDemoMoney(netTotal);
                run.EmployerCost = run.GrossTotal;
            }

            db.PayrollRuns.Add(run);
            existingRuns.Add(run);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Seeds 12 idempotent demo rows per Employee Benefits &amp; Welfare table for a tenant.
    /// Reuses the payroll demo employees ({SHORTCODE}-D001..D012) and the tenant's first
    /// active branch created by the payroll demo routine.
    /// </summary>
    private static async Task SeedBenefitsWelfareDemoDataForTenantAsync(
        ApplicationDbContext db,
        Tenant tenant,
        Guid? creatorId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var today = now.Date;
        var slugUpper = tenant.Slug.Trim().ToUpperInvariant();
        var shortCode = slugUpper == "GLOBEX" ? "GLBX" : slugUpper;

        var branch = await db.Branches
            .Where(x => x.TenantId == tenant.Id)
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Name)
            .FirstOrDefaultAsync(cancellationToken);
        if (branch is null)
        {
            return;
        }

        var employees = await db.Employees
            .Where(x => x.TenantId == tenant.Id)
            .OrderBy(x => x.EmployeeNo)
            .ToListAsync(cancellationToken);
        var demoEmployees = employees
            .Where(x => x.EmployeeNo.StartsWith($"{shortCode}-D", StringComparison.OrdinalIgnoreCase))
            .Take(12)
            .ToList();
        if (demoEmployees.Count == 0)
        {
            demoEmployees = employees.Take(12).ToList();
        }

        if (demoEmployees.Count == 0)
        {
            return;
        }

        var salaryAssignments = await db.EmployeeSalaryAssignments
            .Where(x => x.TenantId == tenant.Id)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        var basicByEmployee = salaryAssignments
            .GroupBy(x => x.EmployeeId)
            .ToDictionary(g => g.Key, g => g.First().BasicSalary);

        decimal BasicOf(Employee employee) =>
            basicByEmployee.TryGetValue(employee.Id, out var basic) && basic > 0m
                ? RoundDemoMoney(basic)
                : RoundDemoMoney(employee.MonthlySalary is > 0m ? employee.MonthlySalary.Value : 3800m);

        string Stamp() => Guid.NewGuid().ToString("N");

        // 1. Employee benefit assignments.
        var benefitDefs = new (string Name, string Code, string Type)[]
        {
            ("Group Health Insurance", "BEN-001", "Health Insurance"),
            ("Group Life Insurance", "BEN-002", "Life Insurance"),
            ("Corporate Pension Plan", "BEN-003", "Pension"),
            ("Employee Provident Fund", "BEN-004", "Provident Fund"),
            ("Meal Allowance", "BEN-005", "Allowance"),
            ("Annual Wellness Checkup", "BEN-006", "Wellness"),
            ("Higher Education Assistance", "BEN-007", "Education"),
            ("Dental Care Plan", "BEN-008", "Health Insurance"),
            ("Vision Care Plan", "BEN-009", "Health Insurance"),
            ("Gym & Fitness Membership", "BEN-010", "Wellness"),
            ("Child Education Allowance", "BEN-011", "Education"),
            ("Travel & Accident Cover", "BEN-012", "Other")
        };
        var existingBenefits = await db.EmployeeBenefitAssignments
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < benefitDefs.Length; i++)
        {
            var employee = demoEmployees[i % demoEmployees.Count];
            var def = benefitDefs[i];
            if (existingBenefits.Any(x =>
                    x.EmployeeId == employee.Id &&
                    string.Equals(x.BenefitCode, def.Code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            db.EmployeeBenefitAssignments.Add(new EmployeeBenefitAssignment
            {
                TenantId = tenant.Id,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                BenefitName = def.Name,
                BenefitCode = def.Code,
                BenefitType = def.Type,
                EnrollmentDate = today.AddMonths(-(i % 10 + 1)),
                EffectiveFrom = today.AddMonths(-(i % 8 + 1)),
                EffectiveTo = i % 4 == 3 ? today.AddMonths(6) : null,
                EmployerContribution = 60m + i * 15m,
                EmployeeContribution = 25m + i * 10m,
                CoverageAmount = 5000m + i * 2500m,
                Status = i % 5 == 4 ? "Inactive" : "Active",
                Remarks = $"Demo benefit assignment for {employee.EmployeeNo}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            });
            existingBenefits.Add(db.EmployeeBenefitAssignments.Local.Last());
        }

        await db.SaveChangesAsync(cancellationToken);

        // 2. Bonus setups.
        var bonusDefs = new (string Name, string Type, string Calculation, decimal Amount, decimal Percentage,
            string Base, bool Taxable, bool Active)[]
        {
            ("Eid-ul-Fitr Festival Bonus", "Festival Bonus", "Percentage", 0m, 50m, "Basic Salary", true, true),
            ("Eid-ul-Adha Festival Bonus", "Festival Bonus", "Percentage", 0m, 50m, "Basic Salary", true, true),
            ("Diwali Festival Bonus", "Festival Bonus", "Fixed", 750m, 0m, "Basic Salary", true, true),
            ("Christmas Festival Bonus", "Festival Bonus", "Fixed", 800m, 0m, "Basic Salary", true, true),
            ("Annual Performance Bonus", "Performance Bonus", "Percentage", 0m, 10m, "Gross Salary", true, true),
            ("Mid-Year Performance Bonus", "Performance Bonus", "Percentage", 0m, 5m, "Gross Salary", true, true),
            ("Annual Company Bonus", "Annual Bonus", "Percentage", 0m, 8m, "Basic Salary", true, true),
            ("Year-End Loyalty Bonus", "Annual Bonus", "Fixed", 1000m, 0m, "Basic Salary", true, true),
            ("Perfect Attendance Bonus", "Attendance Bonus", "Fixed", 300m, 0m, "Basic Salary", true, true),
            ("Quarterly Attendance Bonus", "Attendance Bonus", "Fixed", 150m, 0m, "Basic Salary", false, true),
            ("Profit Sharing Plan", "Profit Sharing", "Percentage", 0m, 4m, "Gross Salary", true, true),
            ("Leadership Profit Share", "Profit Sharing", "Percentage", 0m, 6m, "Gross Salary", true, false)
        };
        var bonusSetups = await db.BonusSetups
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < bonusDefs.Length; i++)
        {
            var code = $"BNS-{i + 1:000}";
            if (bonusSetups.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var def = bonusDefs[i];
            var setup = new BonusSetup
            {
                TenantId = tenant.Id,
                Name = def.Name,
                Code = code,
                BonusType = def.Type,
                CalculationType = def.Calculation,
                Amount = def.Amount,
                Percentage = def.Percentage,
                PercentageBase = def.Base,
                EligibilityMonths = (i % 4) * 3,
                IsTaxable = def.Taxable,
                EffectiveFrom = i < 4 ? new DateTime(today.Year, 1, 1) : today.AddMonths(-(i % 6 + 1)),
                IsActive = def.Active,
                Description = $"Demo bonus setup: {def.Name}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.BonusSetups.Add(setup);
            bonusSetups.Add(setup);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 3. Festival bonus entries.
        var festivals = new[]
        {
            "Eid-ul-Fitr", "Diwali", "Christmas", "Eid-ul-Adha", "New Year", "Holi",
            "Durga Puja", "Baisakhi", "Easter", "Thanksgiving", "Independence Day", "Year-End Bonus"
        };
        var festivalStatuses = new[]
        {
            "Pending", "Approved", "Paid", "Pending", "Paid", "Approved",
            "Rejected", "Pending", "Approved", "Paid", "Paid", "Pending"
        };
        var existingFestivalBonuses = await db.FestivalBonusEntries
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < festivals.Length; i++)
        {
            var employee = demoEmployees[i % demoEmployees.Count];
            var festival = festivals[i];
            if (existingFestivalBonuses.Any(x =>
                    x.EmployeeId == employee.Id &&
                    x.BonusYear == today.Year &&
                    string.Equals(x.FestivalName, festival, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var status = festivalStatuses[i];
            var basic = BasicOf(employee);
            var amount = RoundDemoMoney(i % 2 == 0 ? basic : basic * 0.5m);
            var setup = bonusSetups.Count > 0 ? bonusSetups[i % bonusSetups.Count] : null;
            db.FestivalBonusEntries.Add(new FestivalBonusEntry
            {
                TenantId = tenant.Id,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                BonusSetupId = setup?.Id,
                FestivalName = festival,
                BonusYear = today.Year,
                BasicSalary = basic,
                BonusAmount = amount,
                Status = status,
                ApprovedAt = status is "Approved" or "Paid" ? today.AddDays(-(i + 5)) : null,
                PaymentDate = status == "Paid" ? today.AddDays(-(i + 2)) : null,
                Remarks = $"Demo festival bonus - {status}.",
                CreationTime = now.AddDays(-(i + 7)),
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // 4. Provident fund setups.
        var pfDefs = new (string Name, decimal EmployeePercent, decimal EmployerPercent, string Base,
            decimal Interest, int Eligibility, bool Active)[]
        {
            ("Standard Provident Fund", 12m, 12m, "Basic Salary", 6.5m, 0, true),
            ("Statutory PF Scheme", 10m, 10m, "Basic Salary", 6.0m, 3, true),
            ("Executive PF Plan", 15m, 15m, "Basic Salary", 7.0m, 6, true),
            ("Management PF Plan", 12m, 15m, "Gross Salary", 7.5m, 6, true),
            ("Senior Staff PF Plan", 10m, 12m, "Basic Salary", 6.75m, 3, true),
            ("Branch Staff PF Plan", 8m, 8m, "Basic Salary", 6.25m, 0, true),
            ("Probation PF Plan", 8m, 8m, "Basic Salary", 5.5m, 0, true),
            ("Contract Staff PF Plan", 10m, 10m, "Gross Salary", 6.0m, 1, true),
            ("Voluntary PF Plan", 12m, 12m, "Basic Salary", 6.5m, 0, true),
            ("Legacy PF Plan", 10m, 10m, "Basic Salary", 5.75m, 3, false),
            ("Sales Team PF Plan", 12m, 12m, "Basic Salary", 6.5m, 0, true),
            ("Operations PF Plan", 8m, 10m, "Basic Salary", 6.0m, 1, true)
        };
        var pfSetups = await db.ProvidentFundSetups
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < pfDefs.Length; i++)
        {
            var code = $"PF-{i + 1:000}";
            if (pfSetups.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var def = pfDefs[i];
            var setup = new ProvidentFundSetup
            {
                TenantId = tenant.Id,
                Name = def.Name,
                Code = code,
                EmployeeContributionPercent = def.EmployeePercent,
                EmployerContributionPercent = def.EmployerPercent,
                ContributionBase = def.Base,
                InterestRatePercent = def.Interest,
                EligibilityMonths = def.Eligibility,
                EffectiveFrom = i == 0 ? new DateTime(today.Year - 1, 1, 1) : today.AddMonths(-(i % 10 + 1)),
                IsActive = def.Active,
                Description = $"Demo provident fund setup: {def.Name}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.ProvidentFundSetups.Add(setup);
            pfSetups.Add(setup);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 5. Employee PF contributions (one per month of the current year).
        var existingPfContributions = await db.EmployeePfContributions
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < 12; i++)
        {
            var employee = demoEmployees[i % demoEmployees.Count];
            var payYear = today.Year;
            var payMonth = i + 1;
            if (existingPfContributions.Any(x =>
                    x.EmployeeId == employee.Id &&
                    x.PayYear == payYear &&
                    x.PayMonth == payMonth))
            {
                continue;
            }

            var setup = pfSetups.Count > 0 ? pfSetups[i % pfSetups.Count] : null;
            var basic = BasicOf(employee);
            var employeePercent = setup?.EmployeeContributionPercent ?? 12m;
            var employerPercent = setup?.EmployerContributionPercent ?? 12m;
            var employeeAmount = RoundDemoMoney(basic * employeePercent / 100m);
            var employerAmount = RoundDemoMoney(basic * employerPercent / 100m);
            var interest = i % 4 == 0
                ? RoundDemoMoney((employeeAmount + employerAmount) * (setup?.InterestRatePercent ?? 6m) / 1200m)
                : 0m;
            db.EmployeePfContributions.Add(new EmployeePfContribution
            {
                TenantId = tenant.Id,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                ProvidentFundSetupId = setup?.Id,
                PayYear = payYear,
                PayMonth = payMonth,
                BasicSalary = basic,
                EmployeeContribution = employeeAmount,
                EmployerContribution = employerAmount,
                InterestAmount = interest,
                TotalContribution = RoundDemoMoney(employeeAmount + employerAmount + interest),
                Status = i % 5 == 4 ? "Draft" : "Posted",
                Remarks = $"Demo PF contribution for {payMonth:00}/{payYear}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // 6. Gratuity policy setups.
        var gratuityPolicyDefs = new (string Name, decimal Days, decimal WorkingDays, decimal Eligibility,
            decimal MaxAmount, string Base, bool Active)[]
        {
            ("Standard Gratuity Policy", 15m, 26m, 5m, 0m, "Last Drawn Salary", true),
            ("Statutory Gratuity Policy", 15m, 26m, 5m, 500000m, "Last Drawn Salary", true),
            ("Management Gratuity Policy", 30m, 26m, 3m, 0m, "Last Drawn Salary", true),
            ("Executive Gratuity Policy", 30m, 22m, 2m, 1000000m, "Last Drawn Salary", true),
            ("Operations Gratuity Policy", 15m, 26m, 5m, 300000m, "Basic Salary", true),
            ("Sales Gratuity Policy", 15m, 26m, 4m, 400000m, "Last Drawn Salary", true),
            ("Contract Gratuity Policy", 15m, 26m, 3m, 250000m, "Basic Salary", true),
            ("Probation Gratuity Policy", 15m, 26m, 1m, 100000m, "Basic Salary", true),
            ("Legacy Gratuity Policy", 15m, 30m, 5m, 0m, "Basic Salary", false),
            ("Senior Staff Gratuity Policy", 21m, 26m, 4m, 750000m, "Last Drawn Salary", true),
            ("Field Staff Gratuity Policy", 15m, 26m, 3m, 200000m, "Basic Salary", true),
            ("Leadership Gratuity Policy", 30m, 26m, 2m, 1500000m, "Last Drawn Salary", true)
        };
        var gratuityPolicies = await db.GratuityPolicySetups
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < gratuityPolicyDefs.Length; i++)
        {
            var code = $"GRT-{i + 1:000}";
            if (gratuityPolicies.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var def = gratuityPolicyDefs[i];
            var policy = new GratuityPolicySetup
            {
                TenantId = tenant.Id,
                Name = def.Name,
                Code = code,
                GratuityDaysPerYear = def.Days,
                WorkingDaysPerMonth = def.WorkingDays,
                EligibilityYears = def.Eligibility,
                MaximumAmount = def.MaxAmount,
                CalculationBase = def.Base,
                EffectiveFrom = i == 0 ? new DateTime(today.Year - 2, 1, 1) : today.AddMonths(-(i % 8 + 1)),
                IsActive = def.Active,
                Description = $"Demo gratuity policy: {def.Name}.",
                CreationTime = now,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.GratuityPolicySetups.Add(policy);
            gratuityPolicies.Add(policy);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 7. Gratuity calculations (one per demo employee).
        var calculations = await db.GratuityCalculations
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var calcByEmployee = new Dictionary<Guid, GratuityCalculation>();
        for (var i = 0; i < demoEmployees.Count && i < 12; i++)
        {
            var employee = demoEmployees[i];
            var existing = calculations
                .Where(x => x.EmployeeId == employee.Id && x.CalculationDate == today)
                .OrderByDescending(x => x.CreationTime)
                .FirstOrDefault();
            if (existing is null)
            {
                var policy = gratuityPolicies[i % gratuityPolicies.Count];
                var joinDate = employee.JoinedOn != default ? employee.JoinedOn.Date : today.AddYears(-(i % 6 + 2));
                var years = BenefitsDemoYears(joinDate, today);
                var lastBasic = BasicOf(employee);
                var amount = BenefitsDemoGratuity(lastBasic, years, policy.GratuityDaysPerYear,
                    policy.WorkingDaysPerMonth, policy.MaximumAmount);
                existing = new GratuityCalculation
                {
                    TenantId = tenant.Id,
                    EmployeeId = employee.Id,
                    BranchId = branch.Id,
                    GratuityPolicySetupId = policy.Id,
                    JoinDate = joinDate,
                    CalculationDate = today,
                    YearsOfService = years,
                    LastBasicSalary = lastBasic,
                    GratuityAmount = amount,
                    Status = i % 3 == 0 ? "Calculated" : "Approved",
                    Remarks = $"Demo gratuity calculation for {employee.EmployeeNo}.",
                    CreationTime = now,
                    CreatorId = creatorId,
                    ConcurrencyStamp = Stamp()
                };
                db.GratuityCalculations.Add(existing);
                calculations.Add(existing);
            }

            calcByEmployee[employee.Id] = existing;
        }

        await db.SaveChangesAsync(cancellationToken);

        // 8. Gratuity settlements.
        var existingSettlements = await db.GratuitySettlements
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var settlementMethods = new[] { "Bank Transfer", "Cheque", "Cash" };
        for (var i = 0; i < demoEmployees.Count && i < 12; i++)
        {
            var employee = demoEmployees[i];
            var referenceNo = $"GRT-{today.Year}-{i + 1:0000}";
            if (existingSettlements.Any(x =>
                    string.Equals(x.ReferenceNo, referenceNo, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            calcByEmployee.TryGetValue(employee.Id, out var calculation);
            var status = i % 3 == 0 ? "Pending" : i % 6 == 5 ? "Cancelled" : "Settled";
            db.GratuitySettlements.Add(new GratuitySettlement
            {
                TenantId = tenant.Id,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                GratuityCalculationId = calculation?.Id,
                SettlementDate = today.AddDays(-(i * 4)),
                SettledAmount = calculation?.GratuityAmount ?? 0m,
                PaymentMethod = settlementMethods[i % settlementMethods.Length],
                ReferenceNo = referenceNo,
                Status = status,
                Remarks = $"Demo gratuity settlement - {status}.",
                CreationTime = now.AddDays(-(i * 4 + 1)),
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // 9. Employee loan applications.
        var loanStatuses = new[]
        {
            "Pending", "Pending", "Pending", "Approved", "Approved", "Approved",
            "Rejected", "Disbursed", "Disbursed", "Disbursed", "Disbursed", "Closed"
        };
        var loanTypes = new[] { "Personal", "Housing", "Vehicle", "Education", "Medical", "Emergency" };
        var loanPurposes = new[]
        {
            "Medical emergency", "Home renovation", "Vehicle purchase", "Higher education",
            "Wedding expenses", "Debt consolidation", "Family travel", "Emergency home repair",
            "Laptop and equipment", "Family support", "Small business expansion", "Professional certification"
        };
        var loanInstallments = new[] { 12, 24, 18, 36 };
        var loanInterestRates = new[] { 0m, 2.5m, 5m, 7.5m };
        var existingLoans = await db.EmployeeLoanApplications
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var demoLoans = new List<EmployeeLoanApplication>();
        for (var i = 0; i < loanStatuses.Length; i++)
        {
            var loanNo = $"LN-{today.Year}-{i + 1:0000}";
            var existing = existingLoans.FirstOrDefault(x =>
                string.Equals(x.LoanNo, loanNo, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                demoLoans.Add(existing);
                continue;
            }

            var employee = demoEmployees[i % demoEmployees.Count];
            var status = loanStatuses[i];
            var amount = 5000m + i * 1500m;
            var interest = loanInterestRates[i % loanInterestRates.Length];
            var installmentCount = loanInstallments[i % loanInstallments.Length];
            var totalPayable = RoundDemoMoney(amount * (1m + interest / 100m));
            var monthlyInstallment = RoundDemoMoney(totalPayable / installmentCount);
            var applicationDate = today.AddDays(-(48 - i * 3));
            var approvedAt = status is "Approved" or "Disbursed" or "Closed" ? applicationDate.AddDays(2) : (DateTime?)null;
            var disbursedAt = status is "Disbursed" or "Closed" ? approvedAt!.Value.AddDays(3) : (DateTime?)null;

            var loan = new EmployeeLoanApplication
            {
                TenantId = tenant.Id,
                LoanNo = loanNo,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                LoanType = loanTypes[i % loanTypes.Length],
                LoanAmount = amount,
                InstallmentCount = installmentCount,
                MonthlyInstallment = monthlyInstallment,
                InterestRatePercent = interest,
                Purpose = loanPurposes[i],
                ApplicationDate = applicationDate,
                Status = status,
                ApprovedAt = approvedAt,
                ApprovedBy = approvedAt.HasValue ? creatorId : null,
                ApprovalRemarks = status == "Rejected"
                    ? "Rejected due to insufficient repayment capacity."
                    : approvedAt.HasValue ? "Approved after review." : null,
                DisbursedAt = disbursedAt,
                DisbursedBy = disbursedAt.HasValue ? creatorId : null,
                PaymentMethod = disbursedAt.HasValue ? settlementMethods[i % settlementMethods.Length] : null,
                DisbursementReference = disbursedAt.HasValue ? $"DISB-{today.Year}-{i + 1:000}" : null,
                TotalRecovered = status == "Closed" ? totalPayable : 0m,
                OutstandingAmount = status == "Disbursed"
                    ? totalPayable
                    : status == "Closed" ? 0m : status == "Approved" ? totalPayable : 0m,
                Remarks = $"Demo loan application - {status}.",
                CreationTime = applicationDate,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.EmployeeLoanApplications.Add(loan);
            existingLoans.Add(loan);
            demoLoans.Add(loan);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 10. Loan recoveries for disbursed and closed loans (12 rows in total).
        var existingRecoveries = await db.EmployeeLoanRecoveries
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var recoveryModes = new[] { "Salary Deduction", "Bank Transfer", "Cash", "Cheque" };
        var recoverySequence = 0;
        foreach (var loan in demoLoans.Where(x => x.Status is "Disbursed" or "Closed"))
        {
            if (existingRecoveries.Any(x => x.EmployeeLoanApplicationId == loan.Id))
            {
                continue;
            }

            var closed = loan.Status == "Closed";
            var totalPayable = RoundDemoMoney(loan.LoanAmount * (1m + loan.InterestRatePercent / 100m));
            var count = closed ? 4 : 2;
            var baseDate = (loan.DisbursedAt ?? today).Date;
            var remaining = closed ? totalPayable : RoundDemoMoney(loan.OutstandingAmount > 0m ? loan.OutstandingAmount : totalPayable);
            var perInstallment = RoundDemoMoney(totalPayable / count);
            for (var n = 0; n < count; n++)
            {
                var amount = closed
                    ? n == count - 1 ? remaining : perInstallment
                    : Math.Min(loan.MonthlyInstallment > 0m ? loan.MonthlyInstallment : remaining, remaining);
                if (amount <= 0m)
                {
                    break;
                }

                var recoveryDate = baseDate.AddDays(30 * (n + 1));
                if (recoveryDate > today)
                {
                    // Keep demo recovery dates in the past while preserving distinct installments.
                    recoveryDate = today.AddDays(-(count - n));
                }

                var recovery = new EmployeeLoanRecovery
                {
                    TenantId = tenant.Id,
                    EmployeeLoanApplicationId = loan.Id,
                    EmployeeId = loan.EmployeeId,
                    BranchId = loan.BranchId,
                    InstallmentNo = n + 1,
                    RecoveryDate = recoveryDate,
                    Amount = RoundDemoMoney(amount),
                    Mode = recoveryModes[recoverySequence % recoveryModes.Length],
                    Status = "Recovered",
                    Remarks = $"Demo recovery installment #{n + 1}.",
                    CreationTime = recoveryDate,
                    CreatorId = creatorId,
                    ConcurrencyStamp = Stamp()
                };
                db.EmployeeLoanRecoveries.Add(recovery);
                existingRecoveries.Add(recovery);
                remaining = RoundDemoMoney(remaining - amount);
                recoverySequence++;
            }

            loan.TotalRecovered = RoundDemoMoney(totalPayable - (closed ? 0m : remaining));
            loan.OutstandingAmount = closed ? 0m : remaining;
            loan.Status = !closed && remaining <= 0m ? "Closed" : loan.Status;
            loan.LastModificationTime = now;
            loan.LastModifierId = creatorId;
        }

        await db.SaveChangesAsync(cancellationToken);

        // 11. Insurance policies (12 rows per tenant).
        var existingInsurancePolicies = await db.InsurancePolicySetups
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var insurancePolicyTypes = new[]
        {
            "Health Insurance", "Life Insurance", "Accident Insurance", "Critical Illness",
            "Travel Insurance", "Group Personal Accident"
        };
        var insuranceProviders = new[]
        {
            "Guardian Life Assurance", "MetLife Benefits", "Apex Health Cover", "SecureLife Insurance",
            "Star Health Group", "Union Assurance"
        };
        var insurancePolicies = new List<InsurancePolicySetup>();
        for (var i = 0; i < 12; i++)
        {
            var code = $"INP-{i + 1:000}";
            var existing = existingInsurancePolicies.FirstOrDefault(x =>
                string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                insurancePolicies.Add(existing);
                continue;
            }

            var policyType = insurancePolicyTypes[i % insurancePolicyTypes.Length];
            var coverage = 25000m + i * 10000m;
            var policy = new InsurancePolicySetup
            {
                TenantId = tenant.Id,
                Name = $"{policyType} Plan {i + 1:00}",
                Code = code,
                PolicyType = policyType,
                ProviderName = insuranceProviders[i % insuranceProviders.Length],
                CoverageAmount = coverage,
                AnnualPremium = RoundDemoMoney(coverage * 0.045m),
                EmployeeContribution = 60m + i * 15m,
                EmployerContribution = 140m + i * 25m,
                ClaimLimit = 10000m + i * 2500m,
                EligibilityMonths = i % 4 == 0 ? 0 : 6,
                EffectiveFrom = today.AddYears(-1).AddMonths(-(i % 6)),
                EffectiveTo = i % 5 == 4 ? today.AddMonths(6) : null,
                IsActive = i != 11,
                Description = $"Demo insurance policy - {policyType}.",
                CreationTime = now.AddDays(-(60 + i)),
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.InsurancePolicySetups.Add(policy);
            insurancePolicies.Add(policy);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 12. Employee insurance enrollments (12 rows per tenant).
        var existingEnrollments = await db.EmployeeInsuranceEnrollments
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var enrollmentStatuses = new[]
        {
            "Active", "Active", "Active", "Active", "Pending", "Active",
            "Active", "Cancelled", "Active", "Active", "Pending", "Active"
        };
        var enrollmentsByEmployee = new Dictionary<Guid, EmployeeInsuranceEnrollment>();
        for (var i = 0; i < demoEmployees.Count && i < 12; i++)
        {
            var employee = demoEmployees[i];
            var enrollmentNo = $"ENR-{today.Year}-{i + 1:0000}";
            var existing = existingEnrollments.FirstOrDefault(x =>
                string.Equals(x.EnrollmentNo, enrollmentNo, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                enrollmentsByEmployee[employee.Id] = existing;
                continue;
            }

            var policy = insurancePolicies.Count > 0 ? insurancePolicies[i % insurancePolicies.Count] : null;
            var status = enrollmentStatuses[i % enrollmentStatuses.Length];
            var enrollment = new EmployeeInsuranceEnrollment
            {
                TenantId = tenant.Id,
                EnrollmentNo = enrollmentNo,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                InsurancePolicySetupId = policy?.Id,
                EnrollmentDate = today.AddMonths(-(i % 10 + 1)),
                EffectiveFrom = today.AddMonths(-(i % 8 + 1)),
                EffectiveTo = i % 4 == 3 ? today.AddMonths(6) : null,
                CoverageAmount = policy?.CoverageAmount ?? 25000m + i * 5000m,
                EmployeeContribution = policy?.EmployeeContribution ?? 60m + i * 15m,
                EmployerContribution = policy?.EmployerContribution ?? 140m + i * 25m,
                NomineeName = $"Nominee {employee.LastName ?? employee.FirstName}",
                NomineeRelation = i % 3 == 0 ? "Spouse" : i % 3 == 1 ? "Child" : "Parent",
                Status = status,
                ApprovedAt = status == "Active" ? now.AddDays(-(i + 20)) : null,
                Remarks = $"Demo insurance enrollment - {status}.",
                CreationTime = now.AddDays(-(i + 30)),
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.EmployeeInsuranceEnrollments.Add(enrollment);
            enrollmentsByEmployee[employee.Id] = enrollment;
        }

        await db.SaveChangesAsync(cancellationToken);

        // 13. Insurance claims (12 rows per tenant).
        var existingInsuranceClaims = await db.InsuranceClaims
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var insuranceClaimTypes = new[]
        {
            "Hospitalization", "Surgery", "Outpatient", "Maternity", "Dental", "Vision",
            "Accidental", "Critical Illness"
        };
        var claimStatuses = new[]
        {
            "Pending", "Approved", "Rejected", "Settled", "Pending", "Approved",
            "Settled", "Rejected", "Approved", "Settled", "Pending", "Approved"
        };
        var claimProviders = new[]
        {
            "City General Hospital", "St. Mary Medical Center", "Green Valley Clinic",
            "Sunrise Diagnostics", "Metro Care Hospital", "Lifeline Medical Institute"
        };
        for (var i = 0; i < demoEmployees.Count && i < 12; i++)
        {
            var employee = demoEmployees[i];
            var claimNo = $"ICL-{today.Year}-{i + 1:0000}";
            if (existingInsuranceClaims.Any(x =>
                    string.Equals(x.ClaimNo, claimNo, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var enrollment = enrollmentsByEmployee.TryGetValue(employee.Id, out var found) ? found : null;
            var claimDate = today.AddDays(-(i * 4 + 2));
            var status = claimStatuses[i % claimStatuses.Length];
            var claimAmount = 480m + i * 135m;
            var approvedAmount = status is "Approved" or "Settled"
                ? RoundDemoMoney(claimAmount * (i % 3 == 0 ? 0.85m : 0.9m))
                : 0m;
            db.InsuranceClaims.Add(new InsuranceClaim
            {
                TenantId = tenant.Id,
                ClaimNo = claimNo,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                EmployeeInsuranceEnrollmentId = enrollment?.Id,
                InsurancePolicySetupId = enrollment?.InsurancePolicySetupId,
                ClaimDate = claimDate,
                IncidentDate = claimDate.AddDays(-1 - i % 3),
                ClaimType = insuranceClaimTypes[i % insuranceClaimTypes.Length],
                ProviderName = claimProviders[i % claimProviders.Length],
                Diagnosis = $"Demo {insuranceClaimTypes[i % insuranceClaimTypes.Length].ToLowerInvariant()} treatment.",
                ClaimAmount = claimAmount,
                ApprovedAmount = approvedAmount,
                Status = status,
                ApprovedAt = status == "Pending" ? null : claimDate.AddDays(2),
                ApprovedBy = status == "Pending" ? null : creatorId,
                ApprovalRemarks = status == "Pending"
                    ? null
                    : status == "Rejected" ? "Rejected due to incomplete documents." : "Approved after policy verification.",
                SettledAt = status == "Settled" ? claimDate.AddDays(6) : null,
                SettlementReference = status == "Settled" ? $"ISET-{today.Year}-{i + 1:0000}" : null,
                Remarks = $"Demo insurance claim - {status}.",
                CreationTime = claimDate,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // 14. Medical benefit setups (12 rows per tenant).
        var existingMedicalBenefits = await db.MedicalBenefitSetups
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var medicalBenefitTypes = new[]
        {
            "Outpatient", "Hospitalization", "Dental", "Vision", "Maternity", "Diagnostic",
            "Pharmacy", "Wellness"
        };
        var medicalBenefits = new List<MedicalBenefitSetup>();
        for (var i = 0; i < 12; i++)
        {
            var code = $"MBP-{i + 1:000}";
            var existing = existingMedicalBenefits.FirstOrDefault(x =>
                string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                medicalBenefits.Add(existing);
                continue;
            }

            var benefitType = medicalBenefitTypes[i % medicalBenefitTypes.Length];
            var perVisit = 450m + i * 55m;
            var benefit = new MedicalBenefitSetup
            {
                TenantId = tenant.Id,
                Name = $"{benefitType} Care Plan {i + 1:00}",
                Code = code,
                BenefitType = benefitType,
                AnnualLimit = RoundDemoMoney(perVisit * (8 + i % 5)),
                PerVisitLimit = perVisit,
                CoveragePercent = 70m + i % 4 * 10m,
                EligibilityMonths = i % 4 == 0 ? 0 : 3,
                EffectiveFrom = today.AddYears(-1).AddMonths(-(i % 5)),
                IsActive = i != 11,
                Description = $"Demo medical benefit plan - {benefitType}.",
                CreationTime = now.AddDays(-(50 + i)),
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.MedicalBenefitSetups.Add(benefit);
            medicalBenefits.Add(benefit);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 15. Medical claim entries (12 rows per tenant).
        var existingMedicalClaims = await db.MedicalClaimEntries
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var medicalClaimStatuses = new[]
        {
            "Pending", "Approved", "Paid", "Rejected", "Pending", "Paid",
            "Approved", "Rejected", "Paid", "Approved", "Pending", "Paid"
        };
        var medicalProviders = new[]
        {
            "City General Hospital", "Green Valley Clinic", "Sunrise Diagnostics",
            "Metro Care Hospital", "Lifeline Polyclinic", "Northside Pharmacy"
        };
        for (var i = 0; i < demoEmployees.Count && i < 12; i++)
        {
            var employee = demoEmployees[i];
            var claimNo = $"MCL-{today.Year}-{i + 1:0000}";
            if (existingMedicalClaims.Any(x =>
                    string.Equals(x.ClaimNo, claimNo, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var benefit = medicalBenefits.Count > 0 ? medicalBenefits[i % medicalBenefits.Count] : null;
            var claimDate = today.AddDays(-(i * 3 + 1));
            var status = medicalClaimStatuses[i % medicalClaimStatuses.Length];
            var claimAmount = 180m + i * 35m;
            var approvedAmount = status is "Approved" or "Paid"
                ? RoundDemoMoney(claimAmount * (i % 3 == 0 ? 0.8m : 0.9m))
                : 0m;
            db.MedicalClaimEntries.Add(new MedicalClaimEntry
            {
                TenantId = tenant.Id,
                ClaimNo = claimNo,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                MedicalBenefitSetupId = benefit?.Id,
                ClaimDate = claimDate,
                TreatmentDate = claimDate.AddDays(-1 - i % 2),
                ClaimType = benefit?.BenefitType ?? "Outpatient",
                ProviderName = medicalProviders[i % medicalProviders.Length],
                Diagnosis = $"Demo {benefit?.BenefitType.ToLowerInvariant() ?? "outpatient"} consultation and treatment.",
                PatientName = i % 3 == 0 ? $"Nominee {employee.LastName ?? employee.FirstName}" : $"{employee.FirstName} {employee.LastName}".Trim(),
                ClaimAmount = claimAmount,
                ApprovedAmount = approvedAmount,
                Status = status,
                ApprovedAt = status is "Approved" or "Paid" or "Rejected" ? claimDate.AddDays(2) : null,
                ApprovedBy = status is "Approved" or "Paid" or "Rejected" ? creatorId : null,
                ApprovalRemarks = status switch
                {
                    "Rejected" => "Rejected due to missing prescription.",
                    "Approved" or "Paid" => "Approved as per medical benefit plan.",
                    _ => null
                },
                PaidAt = status == "Paid" ? claimDate.AddDays(5) : null,
                PaymentReference = status == "Paid" ? $"MPAY-{today.Year}-{i + 1:0000}" : null,
                Remarks = $"Demo medical claim - {status}.",
                CreationTime = claimDate,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // 16. Welfare fund setups (12 rows per tenant).
        var existingWelfareFunds = await db.WelfareFundSetups
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var welfareFundTypes = new[]
        {
            "General Welfare", "Medical Assistance", "Education Assistance", "Housing Assistance",
            "Family Support", "Emergency Relief", "Recreation"
        };
        var welfareFunds = new List<WelfareFundSetup>();
        for (var i = 0; i < 12; i++)
        {
            var code = $"WFS-{i + 1:000}";
            var existing = existingWelfareFunds.FirstOrDefault(x =>
                string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                welfareFunds.Add(existing);
                continue;
            }

            var fundType = welfareFundTypes[i % welfareFundTypes.Length];
            var fund = new WelfareFundSetup
            {
                TenantId = tenant.Id,
                Name = $"{fundType} Fund {i + 1:00}",
                Code = code,
                FundType = fundType,
                MonthlyEmployeeContribution = 25m + i * 5m,
                MonthlyEmployerContribution = 50m + i * 10m,
                OpeningBalance = 12000m + i * 3500m,
                MaximumAssistanceAmount = 2500m + i * 500m,
                EligibilityMonths = i % 4 == 0 ? 0 : 6,
                EffectiveFrom = today.AddYears(-1).AddMonths(-(i % 6)),
                IsActive = i != 11,
                Description = $"Demo welfare fund - {fundType}.",
                CreationTime = now.AddDays(-(45 + i)),
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            };
            db.WelfareFundSetups.Add(fund);
            welfareFunds.Add(fund);
        }

        await db.SaveChangesAsync(cancellationToken);

        // 17. Employee welfare requests (12 rows per tenant).
        var existingWelfareRequests = await db.EmployeeWelfareRequests
            .Where(x => x.TenantId == tenant.Id)
            .ToListAsync(cancellationToken);
        var welfareAssistanceTypes = new[]
        {
            "Medical Assistance", "Education Assistance", "Housing Assistance", "Marriage Assistance",
            "Funeral Assistance", "Disaster Relief", "Family Support"
        };
        var welfareStatuses = new[]
        {
            "Pending", "Approved", "Disbursed", "Rejected", "Pending", "Approved",
            "Disbursed", "Rejected", "Approved", "Disbursed", "Pending", "Approved"
        };
        var welfarePaymentMethods = new[] { "Bank Transfer", "Cheque", "Cash" };
        for (var i = 0; i < demoEmployees.Count && i < 12; i++)
        {
            var employee = demoEmployees[i];
            var requestNo = $"WFR-{today.Year}-{i + 1:0000}";
            if (existingWelfareRequests.Any(x =>
                    string.Equals(x.RequestNo, requestNo, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var fund = welfareFunds.Count > 0 ? welfareFunds[i % welfareFunds.Count] : null;
            var requestDate = today.AddDays(-(i * 5 + 3));
            var status = welfareStatuses[i % welfareStatuses.Length];
            var maxAssistance = fund?.MaximumAssistanceAmount ?? 2500m;
            var requestedAmount = Math.Min(maxAssistance, 600m + i * 180m);
            var approvedAmount = status is "Approved" or "Disbursed"
                ? RoundDemoMoney(requestedAmount * (i % 3 == 0 ? 0.9m : 1m))
                : 0m;
            db.EmployeeWelfareRequests.Add(new EmployeeWelfareRequest
            {
                TenantId = tenant.Id,
                RequestNo = requestNo,
                EmployeeId = employee.Id,
                BranchId = branch.Id,
                WelfareFundSetupId = fund?.Id,
                AssistanceType = welfareAssistanceTypes[i % welfareAssistanceTypes.Length],
                RequestDate = requestDate,
                RequiredDate = requestDate.AddDays(7),
                RequestedAmount = requestedAmount,
                ApprovedAmount = approvedAmount,
                Reason = $"Demo {welfareAssistanceTypes[i % welfareAssistanceTypes.Length].ToLowerInvariant()} request for {employee.EmployeeNo}.",
                Status = status,
                ApprovedAt = status is "Approved" or "Disbursed" or "Rejected" ? requestDate.AddDays(2) : null,
                ApprovedBy = status is "Approved" or "Disbursed" or "Rejected" ? creatorId : null,
                ApprovalRemarks = status switch
                {
                    "Rejected" => "Rejected due to insufficient supporting documents.",
                    "Approved" or "Disbursed" => "Approved by welfare committee.",
                    _ => null
                },
                DisbursedAt = status == "Disbursed" ? requestDate.AddDays(5) : null,
                DisbursedBy = status == "Disbursed" ? creatorId : null,
                PaymentMethod = status == "Disbursed" ? welfarePaymentMethods[i % welfarePaymentMethods.Length] : null,
                PaymentReference = status == "Disbursed" ? $"WPAY-{today.Year}-{i + 1:0000}" : null,
                Remarks = $"Demo welfare request - {status}.",
                CreationTime = requestDate,
                CreatorId = creatorId,
                ConcurrencyStamp = Stamp()
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static decimal BenefitsDemoYears(DateTime joinDate, DateTime asOf)
    {
        var days = (asOf.Date - joinDate.Date).TotalDays;
        return days <= 0 ? 0m : Math.Round((decimal)days / 365.25m, 2, MidpointRounding.AwayFromZero);
    }

    private static decimal BenefitsDemoGratuity(
        decimal lastBasic,
        decimal years,
        decimal daysPerYear,
        decimal workingDays,
        decimal maximumAmount)
    {
        if (lastBasic <= 0m || years <= 0m || workingDays <= 0m)
        {
            return 0m;
        }

        var amount = Math.Round(lastBasic * (daysPerYear / workingDays) * years, 2, MidpointRounding.AwayFromZero);
        if (maximumAmount > 0m && amount > maximumAmount)
        {
            amount = maximumAmount;
        }

        return amount;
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
