using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.Automation.Entities;
using MultiTERP.Domain.Common;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Domain.HRM.Entities;
using MultiTERP.Domain.Sales.Entities;

namespace MultiTERP.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ITenantContext _tenantContext;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    /// <summary>Used by global query filters. EF parameterises this per query.</summary>
    public Guid? CurrentTenantId => _tenantContext.TenantId;

    /// <summary>Used by global query filters. Host users bypass tenant isolation.</summary>
    public bool IsHostContext => _tenantContext.IsHost;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<TenantModule> TenantModules => Set<TenantModule>();
    public DbSet<TenantPage> TenantPages => Set<TenantPage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<DocumentDeliverySettings> DocumentDeliverySettings => Set<DocumentDeliverySettings>();

    public DbSet<CustomerTypes> CustomerTypes => Set<CustomerTypes>();
    public DbSet<LeadSources> LeadSources => Set<LeadSources>();
    public DbSet<LeadStages> LeadStages => Set<LeadStages>();
    public DbSet<SalesPipelines> SalesPipelines => Set<SalesPipelines>();
    public DbSet<CrmServices> Services => Set<CrmServices>();
    public DbSet<CrmLeads> CrmLeads => Set<CrmLeads>();
    public DbSet<LeadStageHistories> LeadStageHistories => Set<LeadStageHistories>();
    public DbSet<MonthlyTargets> MonthlyTargets => Set<MonthlyTargets>();
    public DbSet<CrmSalesDocuments> CrmSalesDocuments => Set<CrmSalesDocuments>();
    public DbSet<CrmSalesDocumentItems> CrmSalesDocumentItems => Set<CrmSalesDocumentItems>();

    public DbSet<SalesOrders> SalesOrders => Set<SalesOrders>();
    public DbSet<SalesOrderItems> SalesOrderItems => Set<SalesOrderItems>();
    public DbSet<SalesInvoices> SalesInvoices => Set<SalesInvoices>();
    public DbSet<SalesInvoiceItems> SalesInvoiceItems => Set<SalesInvoiceItems>();
    public DbSet<CustomerCollections> CustomerCollections => Set<CustomerCollections>();
    public DbSet<CustomerCollectionAllocations> CustomerCollectionAllocations => Set<CustomerCollectionAllocations>();

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Designation> Designations => Set<Designation>();
    public DbSet<JobGrade> JobGrades => Set<JobGrade>();
    public DbSet<EmployeeType> EmployeeTypes => Set<EmployeeType>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeEducation> EmployeeEducations => Set<EmployeeEducation>();
    public DbSet<EmployeeAcademicRecord> EmployeeAcademicRecords => Set<EmployeeAcademicRecord>();
    public DbSet<EmployeeEmploymentRecord> EmployeeEmploymentRecords => Set<EmployeeEmploymentRecord>();
    public DbSet<EmployeeParent> EmployeeParents => Set<EmployeeParent>();
    public DbSet<EmployeeJobResponsibility> EmployeeJobResponsibilities => Set<EmployeeJobResponsibility>();
    public DbSet<EmployeeSalaryDetail> EmployeeSalaryDetails => Set<EmployeeSalaryDetail>();
    public DbSet<EmployeeChild> EmployeeChildren => Set<EmployeeChild>();
    public DbSet<EmployeeEmergencyContact> EmployeeEmergencyContacts => Set<EmployeeEmergencyContact>();
    public DbSet<EmployeeFile> EmployeeFiles => Set<EmployeeFile>();
    public DbSet<CompanySetup> CompanySetups => Set<CompanySetup>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<EmployeeTransfer> EmployeeTransfers => Set<EmployeeTransfer>();
    public DbSet<EmployeePromotion> EmployeePromotions => Set<EmployeePromotion>();
    public DbSet<EmployeeTermination> EmployeeTerminations => Set<EmployeeTermination>();
    public DbSet<EmployeeNominee> EmployeeNominees => Set<EmployeeNominee>();
    public DbSet<AttendancePolicy> AttendancePolicies => Set<AttendancePolicy>();
    public DbSet<ShiftSchedule> ShiftSchedules => Set<ShiftSchedule>();
    public DbSet<EmployeeShiftAssignment> EmployeeShiftAssignments => Set<EmployeeShiftAssignment>();
    public DbSet<ShiftRotation> ShiftRotations => Set<ShiftRotation>();
    public DbSet<ShiftRotationItem> ShiftRotationItems => Set<ShiftRotationItem>();
    public DbSet<WeeklyOffSetup> WeeklyOffSetups => Set<WeeklyOffSetup>();
    public DbSet<HolidayCalendar> HolidayCalendars => Set<HolidayCalendar>();
    public DbSet<OfficeTimeSetup> OfficeTimeSetups => Set<OfficeTimeSetup>();
    public DbSet<OvertimePolicy> OvertimePolicies => Set<OvertimePolicy>();
    public DbSet<AttendanceDeviceSetup> AttendanceDevices => Set<AttendanceDeviceSetup>();
    public DbSet<AttendanceLocationSetup> AttendanceLocations => Set<AttendanceLocationSetup>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<AttendancePunch> AttendancePunches => Set<AttendancePunch>();
    public DbSet<AttendanceDeviceLog> AttendanceDeviceLogs => Set<AttendanceDeviceLog>();
    public DbSet<EmployeeBiometricMapping> EmployeeBiometricMappings => Set<EmployeeBiometricMapping>();
    public DbSet<AttendanceDeviceConnection> AttendanceDeviceConnections => Set<AttendanceDeviceConnection>();
    public DbSet<AttendanceRegularization> AttendanceRegularizations => Set<AttendanceRegularization>();
    public DbSet<AttendanceImportBatch> AttendanceImportBatches => Set<AttendanceImportBatch>();
    public DbSet<OvertimeRequest> OvertimeRequests => Set<OvertimeRequest>();
    public DbSet<OvertimeEntry> OvertimeEntries => Set<OvertimeEntry>();
    public DbSet<OvertimeAdjustment> OvertimeAdjustments => Set<OvertimeAdjustment>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeavePolicy> LeavePolicies => Set<LeavePolicy>();
    public DbSet<LeaveEntitlement> LeaveEntitlements => Set<LeaveEntitlement>();
    public DbSet<LeaveOpeningBalance> LeaveOpeningBalances => Set<LeaveOpeningBalance>();
    public DbSet<LeaveApplication> LeaveApplications => Set<LeaveApplication>();
    public DbSet<LeaveApproval> LeaveApprovals => Set<LeaveApproval>();
    public DbSet<LeaveAdjustment> LeaveAdjustments => Set<LeaveAdjustment>();
    public DbSet<LeaveCarryForwardRule> LeaveCarryForwardRules => Set<LeaveCarryForwardRule>();
    public DbSet<LeaveEncashmentRule> LeaveEncashmentRules => Set<LeaveEncashmentRule>();
    public DbSet<LeaveYearSetting> LeaveYearSettings => Set<LeaveYearSetting>();
    public DbSet<LeaveDayType> LeaveDayTypes => Set<LeaveDayType>();
    public DbSet<LeaveReason> LeaveReasons => Set<LeaveReason>();
    public DbSet<LeaveSupportingDocument> LeaveSupportingDocuments => Set<LeaveSupportingDocument>();
    public DbSet<LeaveApprovalLevel> LeaveApprovalLevels => Set<LeaveApprovalLevel>();
    public DbSet<LeaveBalanceAdjustment> LeaveBalanceAdjustments => Set<LeaveBalanceAdjustment>();
    public DbSet<LeaveManualCorrection> LeaveManualCorrections => Set<LeaveManualCorrection>();
    public DbSet<LeaveAdjustmentReason> LeaveAdjustmentReasons => Set<LeaveAdjustmentReason>();

    public DbSet<SalaryComponent> SalaryComponents => Set<SalaryComponent>();
    public DbSet<SalaryStructure> SalaryStructures => Set<SalaryStructure>();
    public DbSet<SalaryStructureItem> SalaryStructureItems => Set<SalaryStructureItem>();
    public DbSet<EmployeeSalaryAssignment> EmployeeSalaryAssignments => Set<EmployeeSalaryAssignment>();
    public DbSet<PayrollPolicyRule> PayrollPolicyRules => Set<PayrollPolicyRule>();
    public DbSet<SalaryIncrementAdjustment> SalaryIncrementAdjustments => Set<SalaryIncrementAdjustment>();
    public DbSet<BonusIncentiveEntry> BonusIncentiveEntries => Set<BonusIncentiveEntry>();
    public DbSet<PayrollDeductionAdjustment> PayrollDeductionAdjustments => Set<PayrollDeductionAdjustment>();
    public DbSet<PayrollInput> PayrollInputs => Set<PayrollInput>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollRunLine> PayrollRunLines => Set<PayrollRunLine>();

    public DbSet<EmployeeBenefitAssignment> EmployeeBenefitAssignments => Set<EmployeeBenefitAssignment>();
    public DbSet<BonusSetup> BonusSetups => Set<BonusSetup>();
    public DbSet<FestivalBonusEntry> FestivalBonusEntries => Set<FestivalBonusEntry>();
    public DbSet<ProvidentFundSetup> ProvidentFundSetups => Set<ProvidentFundSetup>();
    public DbSet<EmployeePfContribution> EmployeePfContributions => Set<EmployeePfContribution>();
    public DbSet<GratuityPolicySetup> GratuityPolicySetups => Set<GratuityPolicySetup>();
    public DbSet<GratuityCalculation> GratuityCalculations => Set<GratuityCalculation>();
    public DbSet<GratuitySettlement> GratuitySettlements => Set<GratuitySettlement>();
    public DbSet<EmployeeLoanApplication> EmployeeLoanApplications => Set<EmployeeLoanApplication>();
    public DbSet<EmployeeLoanRecovery> EmployeeLoanRecoveries => Set<EmployeeLoanRecovery>();

    public DbSet<InsurancePolicySetup> InsurancePolicySetups => Set<InsurancePolicySetup>();
    public DbSet<EmployeeInsuranceEnrollment> EmployeeInsuranceEnrollments => Set<EmployeeInsuranceEnrollment>();
    public DbSet<InsuranceClaim> InsuranceClaims => Set<InsuranceClaim>();
    public DbSet<MedicalBenefitSetup> MedicalBenefitSetups => Set<MedicalBenefitSetup>();
    public DbSet<MedicalClaimEntry> MedicalClaimEntries => Set<MedicalClaimEntry>();
    public DbSet<WelfareFundSetup> WelfareFundSetups => Set<WelfareFundSetup>();
    public DbSet<EmployeeWelfareRequest> EmployeeWelfareRequests => Set<EmployeeWelfareRequest>();

    public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<VoucherLine> VoucherLines => Set<VoucherLine>();

    public DbSet<AutomationSheetConnection> AutomationSheetConnections => Set<AutomationSheetConnection>();
    public DbSet<AutomationSheetEvent> AutomationSheetEvents => Set<AutomationSheetEvent>();
    public DbSet<AutomationFacebookConnection> AutomationFacebookConnections => Set<AutomationFacebookConnection>();
    public DbSet<AutomationFacebookConversation> AutomationFacebookConversations => Set<AutomationFacebookConversation>();
    public DbSet<AutomationFacebookMessage> AutomationFacebookMessages => Set<AutomationFacebookMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Every entity derives from AuditableEntity, so its shared columns are
        // configured once here instead of being repeated per entity.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(AuditableEntity).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property(nameof(AuditableEntity.ConcurrencyStamp))
                .HasMaxLength(40)
                .IsRequired();

            modelBuilder.Entity(entityType.ClrType)
                .Property(nameof(AuditableEntity.CreationTime))
                .IsRequired();
        }

        // Host-only aggregate.
        modelBuilder.Entity<Tenant>().HasQueryFilter(t => !t.IsDeleted);

        // Identity (TenantId is nullable because host users/roles are not tenant scoped).
        modelBuilder.Entity<AppUser>()
            .HasQueryFilter(u => (IsHostContext || u.TenantId == CurrentTenantId) && !u.IsDeleted);
        modelBuilder.Entity<AppRole>()
            .HasQueryFilter(r => (IsHostContext || r.TenantId == CurrentTenantId) && !r.IsDeleted);
        modelBuilder.Entity<UserRole>()
            .HasQueryFilter(ur => (IsHostContext || ur.TenantId == CurrentTenantId) && !ur.IsDeleted);

        // Permission + module grants.
        modelBuilder.Entity<TenantModule>()
            .HasQueryFilter(m => (IsHostContext || m.TenantId == CurrentTenantId) && !m.IsDeleted);
        modelBuilder.Entity<TenantPage>()
            .HasQueryFilter(p => (IsHostContext || p.TenantId == CurrentTenantId) && !p.IsDeleted);
        modelBuilder.Entity<RolePermission>()
            .HasQueryFilter(p => (IsHostContext || p.TenantId == CurrentTenantId) && !p.IsDeleted);
        modelBuilder.Entity<UserPermission>()
            .HasQueryFilter(p => (IsHostContext || p.TenantId == CurrentTenantId) && !p.IsDeleted);
        modelBuilder.Entity<DocumentDeliverySettings>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // CRM isolation.
        modelBuilder.Entity<CustomerTypes>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeadSources>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeadStages>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<SalesPipelines>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<CrmServices>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<CrmLeads>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // Stage history is isolated by tenant and hides soft-deleted rows.
        modelBuilder.Entity<LeadStageHistories>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        modelBuilder.Entity<MonthlyTargets>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        modelBuilder.Entity<CrmSalesDocuments>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<CrmSalesDocumentItems>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // Sales orders and invoices isolation.
        modelBuilder.Entity<SalesOrders>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<SalesOrderItems>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<SalesInvoices>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<SalesInvoiceItems>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<CustomerCollections>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<CustomerCollectionAllocations>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // HRM isolation.
        modelBuilder.Entity<Department>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Section>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Designation>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<JobGrade>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeType>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Shift>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Employee>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeEducation>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeAcademicRecord>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeEmploymentRecord>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeParent>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeJobResponsibility>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeSalaryDetail>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeChild>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeEmergencyContact>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeFile>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<CompanySetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Branch>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeTransfer>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeePromotion>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeTermination>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeNominee>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendancePolicy>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<ShiftSchedule>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeShiftAssignment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<ShiftRotation>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<ShiftRotationItem>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<WeeklyOffSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<HolidayCalendar>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<OfficeTimeSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<OvertimePolicy>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendanceDeviceSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendanceLocationSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeBiometricMapping>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendanceDeviceConnection>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendanceRecord>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendancePunch>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendanceDeviceLog>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendanceRegularization>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AttendanceImportBatch>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<OvertimeRequest>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<OvertimeEntry>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<OvertimeAdjustment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveType>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeavePolicy>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveEntitlement>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveOpeningBalance>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveApplication>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveApproval>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveAdjustment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveCarryForwardRule>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveEncashmentRule>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveYearSetting>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveDayType>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveReason>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveSupportingDocument>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveApprovalLevel>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveBalanceAdjustment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveManualCorrection>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<LeaveAdjustmentReason>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // Payroll management isolation.
        modelBuilder.Entity<SalaryComponent>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<SalaryStructure>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<SalaryStructureItem>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeSalaryAssignment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<PayrollPolicyRule>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<SalaryIncrementAdjustment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<BonusIncentiveEntry>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<PayrollDeductionAdjustment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<PayrollInput>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<PayrollRun>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<PayrollRunLine>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // Employee benefits and welfare isolation.
        modelBuilder.Entity<EmployeeBenefitAssignment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<BonusSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<FestivalBonusEntry>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<ProvidentFundSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeePfContribution>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<GratuityPolicySetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<GratuityCalculation>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<GratuitySettlement>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeLoanApplication>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeLoanRecovery>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<InsurancePolicySetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeInsuranceEnrollment>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<InsuranceClaim>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<MedicalBenefitSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<MedicalClaimEntry>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<WelfareFundSetup>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<EmployeeWelfareRequest>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // Accounts isolation.
        modelBuilder.Entity<ChartOfAccount>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Voucher>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<VoucherLine>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // Automation isolation.
        modelBuilder.Entity<AutomationSheetConnection>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AutomationSheetEvent>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AutomationFacebookConnection>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AutomationFacebookConversation>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<AutomationFacebookMessage>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        ApplyOrganizationScope(modelBuilder);
    }

    private static void ApplyOrganizationScope(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(IOrganizationScoped).IsAssignableFrom(t.ClrType))
                     .ToList())
        {
            var builder = modelBuilder.Entity(entityType.ClrType);
            ConfigureOrganizationColumn(builder, nameof(IOrganizationScoped.BranchId), typeof(Branch));
            ConfigureOrganizationColumn(builder, nameof(IOrganizationScoped.DepartmentId), typeof(Department));
            ConfigureOrganizationColumn(builder, nameof(IOrganizationScoped.SectionId), typeof(Section));
        }
    }

    private static void ConfigureOrganizationColumn(
        Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder builder,
        string columnName,
        Type relatedType)
    {
        builder.Property<Guid?>(columnName);

        var metadata = builder.Metadata;
        var hasIndex = metadata.GetIndexes().Any(i =>
            i.Properties.Count == 2 &&
            i.Properties.Any(p => p.Name == nameof(ITenantEntity.TenantId)) &&
            i.Properties.Any(p => p.Name == columnName));
        if (!hasIndex)
        {
            builder.HasIndex(nameof(ITenantEntity.TenantId), columnName);
        }

        var hasForeignKey = metadata.GetForeignKeys().Any(fk =>
            fk.Properties.Count == 1 && fk.Properties[0].Name == columnName);
        if (!hasForeignKey)
        {
            builder.HasOne(relatedType, null)
                .WithMany()
                .HasForeignKey(columnName)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }

    private readonly record struct OrganizationSnapshot(Guid? BranchId, Guid? DepartmentId, Guid? SectionId);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyOrganizationSnapshotsAsync(CancellationToken.None).GetAwaiter().GetResult();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        await ApplyOrganizationSnapshotsAsync(cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private async Task ApplyOrganizationSnapshotsAsync(CancellationToken cancellationToken)
    {
        ChangeTracker.DetectChanges();

        var scopedEntries = ChangeTracker.Entries<IOrganizationScoped>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .ToList();
        if (scopedEntries.Count == 0)
        {
            return;
        }

        // Resolve linked parent records for child entities that do not hold an EmployeeId directly.
        var parents = new Dictionary<EntityEntry<IOrganizationScoped>, object?>();
        var employeeIds = new HashSet<Guid>();
        var directEmployeeIds = new Dictionary<EntityEntry<IOrganizationScoped>, Guid>();

        foreach (var entry in scopedEntries)
        {
            if (GetGuidProperty(entry.Entity, "EmployeeId") is Guid employeeId)
            {
                directEmployeeIds[entry] = employeeId;
                employeeIds.Add(employeeId);
                continue;
            }

            var parentLink = ResolveParentLink(entry.Entity);
            if (parentLink is null)
            {
                continue;
            }

            var parent = await FindTrackedOrStoredAsync(parentLink.Value.ParentType, parentLink.Value.ParentId, cancellationToken);
            if (parent is null)
            {
                continue;
            }

            parents[entry] = parent;
            if (GetGuidProperty(parent, "EmployeeId") is Guid parentEmployeeId)
            {
                employeeIds.Add(parentEmployeeId);
            }
        }

        var employees = await LoadEmployeeSnapshotsAsync(employeeIds, cancellationToken);

        foreach (var entry in scopedEntries)
        {
            if (directEmployeeIds.TryGetValue(entry, out var employeeId) &&
                employees.TryGetValue(employeeId, out var employeeSnapshot))
            {
                ApplySnapshot(entry, employeeSnapshot);
                continue;
            }

            if (!parents.TryGetValue(entry, out var parent) || parent is null)
            {
                continue;
            }

            if (parent is IOrganizationScoped parentScoped)
            {
                var parentSnapshot = new OrganizationSnapshot(
                    parentScoped.BranchId,
                    parentScoped.DepartmentId,
                    parentScoped.SectionId);
                if (parentSnapshot.BranchId.HasValue ||
                    parentSnapshot.DepartmentId.HasValue ||
                    parentSnapshot.SectionId.HasValue)
                {
                    ApplySnapshot(entry, parentSnapshot);
                    continue;
                }
            }

            if (GetGuidProperty(parent, "EmployeeId") is Guid parentEmployeeId &&
                employees.TryGetValue(parentEmployeeId, out var parentEmployeeSnapshot))
            {
                ApplySnapshot(entry, parentEmployeeSnapshot);
            }
        }
    }

    private static void ApplySnapshot(EntityEntry<IOrganizationScoped> entry, OrganizationSnapshot snapshot)
    {
        // Leave Setup records may be explicitly saved with an "All" scope
        // (null). Do not let the employee/parent snapshot repopulate those
        // intentionally global values.
        if (entry.Entity is IAllowGlobalOrganizationScope { PreserveEmptyOrganizationScope: true })
        {
            return;
        }

        var employeeChanged = entry.State == EntityState.Modified &&
                              entry.Metadata.FindProperty("EmployeeId") is not null &&
                              entry.Property("EmployeeId").IsModified;

        ApplySnapshotValue(entry, nameof(IOrganizationScoped.BranchId), snapshot.BranchId, employeeChanged,
            (entity, value) => entity.BranchId = value);
        ApplySnapshotValue(entry, nameof(IOrganizationScoped.DepartmentId), snapshot.DepartmentId, employeeChanged,
            (entity, value) => entity.DepartmentId = value);
        ApplySnapshotValue(entry, nameof(IOrganizationScoped.SectionId), snapshot.SectionId, employeeChanged,
            (entity, value) => entity.SectionId = value);
    }

    private static void ApplySnapshotValue(
        EntityEntry<IOrganizationScoped> entry,
        string propertyName,
        Guid? snapshotValue,
        bool employeeChanged,
        Action<IOrganizationScoped, Guid?> assign)
    {
        if (entry.Metadata.FindProperty(propertyName) is null)
        {
            return;
        }

        // Explicit values supplied by the page/request always win. When the
        // linked employee changes, refresh snapshot columns that were not
        // explicitly edited in the same update.
        var explicitOnUpdate = entry.State == EntityState.Modified &&
                               entry.Property(propertyName).IsModified;
        if (employeeChanged && !explicitOnUpdate)
        {
            assign(entry.Entity, snapshotValue);
            return;
        }

        var current = entry.Property(propertyName).CurrentValue as Guid?;
        if (current is null)
        {
            assign(entry.Entity, snapshotValue);
        }
    }

    private async Task<Dictionary<Guid, OrganizationSnapshot>> LoadEmployeeSnapshotsAsync(
        HashSet<Guid> employeeIds,
        CancellationToken cancellationToken)
    {
        var snapshots = new Dictionary<Guid, OrganizationSnapshot>();
        if (employeeIds.Count == 0)
        {
            return snapshots;
        }

        foreach (var tracked in ChangeTracker.Entries<Employee>()
                     .Where(e => e.State != EntityState.Deleted))
        {
            var employee = tracked.Entity;
            if (employeeIds.Contains(employee.Id))
            {
                snapshots[employee.Id] = new OrganizationSnapshot(
                    employee.BranchId,
                    employee.DepartmentId,
                    employee.SectionId);
            }
        }

        var missingIds = employeeIds.Where(id => !snapshots.ContainsKey(id)).ToList();
        if (missingIds.Count > 0)
        {
            var rows = await Employees
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(e => missingIds.Contains(e.Id))
                .Select(e => new { e.Id, e.BranchId, e.DepartmentId, e.SectionId })
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
            {
                snapshots[row.Id] = new OrganizationSnapshot(row.BranchId, row.DepartmentId, row.SectionId);
            }
        }

        return snapshots;
    }

    private async Task<object?> FindTrackedOrStoredAsync(
        Type parentType,
        Guid parentId,
        CancellationToken cancellationToken)
    {
        foreach (var tracked in ChangeTracker.Entries())
        {
            if (tracked.State != EntityState.Deleted &&
                tracked.Metadata.ClrType == parentType &&
                GetGuidProperty(tracked.Entity, "Id") == parentId)
            {
                return tracked.Entity;
            }
        }

        return await FindAsync(parentType, [parentId], cancellationToken);
    }

    private static (Type ParentType, Guid ParentId)? ResolveParentLink(object entity) => entity switch
    {
        LeaveApproval x when x.LeaveApplicationId != Guid.Empty => (typeof(LeaveApplication), x.LeaveApplicationId),
        LeaveSupportingDocument x when x.LeaveApplicationId is Guid id && id != Guid.Empty => (typeof(LeaveApplication), id),
        SalaryStructureItem x when x.SalaryStructureId != Guid.Empty => (typeof(SalaryStructure), x.SalaryStructureId),
        ShiftRotationItem x when x.ShiftRotationId != Guid.Empty => (typeof(ShiftRotation), x.ShiftRotationId),
        AttendanceDeviceConnection x when x.DeviceId != Guid.Empty => (typeof(AttendanceDeviceSetup), x.DeviceId),
        AttendanceDeviceLog x when x.DeviceId is Guid deviceId && deviceId != Guid.Empty => (typeof(AttendanceDeviceSetup), deviceId),
        LeaveApprovalLevel x when x.LeavePolicyId != Guid.Empty => (typeof(LeavePolicy), x.LeavePolicyId),
        PayrollRunLine x when x.PayrollRunId != Guid.Empty => (typeof(PayrollRun), x.PayrollRunId),
        _ => null
    };

    private static Guid? GetGuidProperty(object entity, string propertyName)
    {
        var value = entity.GetType().GetProperty(propertyName)?.GetValue(entity);
        return value is Guid guid && guid != Guid.Empty ? guid : null;
    }
}
