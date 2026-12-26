using Microsoft.EntityFrameworkCore;
using MultiTERP.Domain.Accounts.Entities;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.Automation.Entities;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Domain.HRM.Entities;
using MultiTERP.Domain.Sales.Entities;

namespace MultiTERP.Application.Common.Interfaces;

/// <summary>
/// Persistence abstraction used by the application layer. Implemented by the
/// Infrastructure <c>ApplicationDbContext</c>.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<AppUser> Users { get; }
    DbSet<AppRole> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserPermission> UserPermissions { get; }
    DbSet<TenantModule> TenantModules { get; }
    DbSet<TenantPage> TenantPages { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<DocumentDeliverySettings> DocumentDeliverySettings { get; }

    DbSet<CustomerTypes> CustomerTypes { get; }
    DbSet<LeadSources> LeadSources { get; }
    DbSet<LeadStages> LeadStages { get; }
    DbSet<SalesPipelines> SalesPipelines { get; }
    DbSet<CrmServices> Services { get; }
    DbSet<CrmLeads> CrmLeads { get; }
    DbSet<LeadStageHistories> LeadStageHistories { get; }
    DbSet<MonthlyTargets> MonthlyTargets { get; }
    DbSet<CrmSalesDocuments> CrmSalesDocuments { get; }
    DbSet<CrmSalesDocumentItems> CrmSalesDocumentItems { get; }

    DbSet<SalesOrders> SalesOrders { get; }
    DbSet<SalesOrderItems> SalesOrderItems { get; }
    DbSet<SalesInvoices> SalesInvoices { get; }
    DbSet<SalesInvoiceItems> SalesInvoiceItems { get; }
    DbSet<CustomerCollections> CustomerCollections { get; }
    DbSet<CustomerCollectionAllocations> CustomerCollectionAllocations { get; }

    DbSet<Department> Departments { get; }
    DbSet<Section> Sections { get; }
    DbSet<Designation> Designations { get; }
    DbSet<JobGrade> JobGrades { get; }
    DbSet<EmployeeType> EmployeeTypes { get; }
    DbSet<Shift> Shifts { get; }
    DbSet<Employee> Employees { get; }
    DbSet<EmployeeEducation> EmployeeEducations { get; }
    DbSet<EmployeeAcademicRecord> EmployeeAcademicRecords { get; }
    DbSet<EmployeeEmploymentRecord> EmployeeEmploymentRecords { get; }
    DbSet<EmployeeParent> EmployeeParents { get; }
    DbSet<EmployeeJobResponsibility> EmployeeJobResponsibilities { get; }
    DbSet<EmployeeSalaryDetail> EmployeeSalaryDetails { get; }
    DbSet<EmployeeChild> EmployeeChildren { get; }
    DbSet<EmployeeEmergencyContact> EmployeeEmergencyContacts { get; }
    DbSet<EmployeeFile> EmployeeFiles { get; }
    DbSet<CompanySetup> CompanySetups { get; }
    DbSet<Branch> Branches { get; }
    DbSet<EmployeeTransfer> EmployeeTransfers { get; }
    DbSet<EmployeePromotion> EmployeePromotions { get; }
    DbSet<EmployeeTermination> EmployeeTerminations { get; }
    DbSet<EmployeeNominee> EmployeeNominees { get; }
    DbSet<AttendancePolicy> AttendancePolicies { get; }
    DbSet<ShiftSchedule> ShiftSchedules { get; }
    DbSet<EmployeeShiftAssignment> EmployeeShiftAssignments { get; }
    DbSet<ShiftRotation> ShiftRotations { get; }
    DbSet<ShiftRotationItem> ShiftRotationItems { get; }
    DbSet<WeeklyOffSetup> WeeklyOffSetups { get; }
    DbSet<HolidayCalendar> HolidayCalendars { get; }
    DbSet<GraceTimeSetup> GraceTimeSetups { get; }
    DbSet<OfficeTimeSetup> OfficeTimeSetups { get; }
    DbSet<LateEarlyOutPolicy> LateEarlyOutPolicies { get; }
    DbSet<OvertimePolicy> OvertimePolicies { get; }
    DbSet<AttendanceDeviceSetup> AttendanceDevices { get; }
    DbSet<AttendanceLocationSetup> AttendanceLocations { get; }
    DbSet<AttendanceRecord> AttendanceRecords { get; }
    DbSet<AttendancePunch> AttendancePunches { get; }
    DbSet<AttendanceDeviceLog> AttendanceDeviceLogs { get; }
    DbSet<EmployeeBiometricMapping> EmployeeBiometricMappings { get; }
    DbSet<AttendanceDeviceConnection> AttendanceDeviceConnections { get; }
    DbSet<AttendanceRegularization> AttendanceRegularizations { get; }
    DbSet<AttendanceImportBatch> AttendanceImportBatches { get; }
    DbSet<OvertimeRequest> OvertimeRequests { get; }
    DbSet<OvertimeEntry> OvertimeEntries { get; }
    DbSet<OvertimeAdjustment> OvertimeAdjustments { get; }
    DbSet<LeaveType> LeaveTypes { get; }
    DbSet<LeavePolicy> LeavePolicies { get; }
    DbSet<LeaveEntitlement> LeaveEntitlements { get; }
    DbSet<LeaveOpeningBalance> LeaveOpeningBalances { get; }
    DbSet<LeaveApplication> LeaveApplications { get; }
    DbSet<LeaveApproval> LeaveApprovals { get; }
    DbSet<LeaveAdjustment> LeaveAdjustments { get; }
    DbSet<LeaveCarryForwardRule> LeaveCarryForwardRules { get; }
    DbSet<LeaveEncashmentRule> LeaveEncashmentRules { get; }
    DbSet<LeaveYearSetting> LeaveYearSettings { get; }
    DbSet<LeaveDayType> LeaveDayTypes { get; }
    DbSet<LeaveReason> LeaveReasons { get; }
    DbSet<LeaveSupportingDocument> LeaveSupportingDocuments { get; }
    DbSet<LeaveApprovalLevel> LeaveApprovalLevels { get; }
    DbSet<LeaveBalanceAdjustment> LeaveBalanceAdjustments { get; }
    DbSet<LeaveManualCorrection> LeaveManualCorrections { get; }
    DbSet<LeaveAdjustmentReason> LeaveAdjustmentReasons { get; }

    DbSet<SalaryComponent> SalaryComponents { get; }
    DbSet<SalaryStructure> SalaryStructures { get; }
    DbSet<SalaryStructureItem> SalaryStructureItems { get; }
    DbSet<EmployeeSalaryAssignment> EmployeeSalaryAssignments { get; }
    DbSet<PayrollPolicyRule> PayrollPolicyRules { get; }
    DbSet<SalaryIncrementAdjustment> SalaryIncrementAdjustments { get; }
    DbSet<BonusIncentiveEntry> BonusIncentiveEntries { get; }
    DbSet<PayrollDeductionAdjustment> PayrollDeductionAdjustments { get; }
    DbSet<PayrollInput> PayrollInputs { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<PayrollRunLine> PayrollRunLines { get; }

    DbSet<EmployeeBenefitAssignment> EmployeeBenefitAssignments { get; }
    DbSet<BonusSetup> BonusSetups { get; }
    DbSet<FestivalBonusEntry> FestivalBonusEntries { get; }
    DbSet<ProvidentFundSetup> ProvidentFundSetups { get; }
    DbSet<EmployeePfContribution> EmployeePfContributions { get; }
    DbSet<GratuityPolicySetup> GratuityPolicySetups { get; }
    DbSet<GratuityCalculation> GratuityCalculations { get; }
    DbSet<GratuitySettlement> GratuitySettlements { get; }
    DbSet<EmployeeLoanApplication> EmployeeLoanApplications { get; }
    DbSet<EmployeeLoanRecovery> EmployeeLoanRecoveries { get; }

    DbSet<InsurancePolicySetup> InsurancePolicySetups { get; }
    DbSet<EmployeeInsuranceEnrollment> EmployeeInsuranceEnrollments { get; }
    DbSet<InsuranceClaim> InsuranceClaims { get; }
    DbSet<MedicalBenefitSetup> MedicalBenefitSetups { get; }
    DbSet<MedicalClaimEntry> MedicalClaimEntries { get; }
    DbSet<WelfareFundSetup> WelfareFundSetups { get; }
    DbSet<EmployeeWelfareRequest> EmployeeWelfareRequests { get; }

    DbSet<ChartOfAccount> ChartOfAccounts { get; }
    DbSet<Voucher> Vouchers { get; }
    DbSet<VoucherLine> VoucherLines { get; }

    DbSet<AutomationSheetConnection> AutomationSheetConnections { get; }
    DbSet<AutomationSheetEvent> AutomationSheetEvents { get; }
    DbSet<AutomationFacebookConnection> AutomationFacebookConnections { get; }
    DbSet<AutomationFacebookConversation> AutomationFacebookConversations { get; }
    DbSet<AutomationFacebookMessage> AutomationFacebookMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
