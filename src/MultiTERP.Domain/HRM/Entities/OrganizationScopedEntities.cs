using System.ComponentModel.DataAnnotations.Schema;
using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

// ---------------------------------------------------------------------------
// Organization scope snapshots for HRM records.
//
// Every HRM record stores the branch, department and section it belongs to.
// Records that already expose one of these properties (for example the
// attendance/payroll/benefits tables that already had BranchId) only gain the
// missing properties here, so no duplicate members are declared.
// ---------------------------------------------------------------------------

public sealed partial class AttendancePolicy : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class ShiftSchedule : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeShiftAssignment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class ShiftRotation : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class ShiftRotationItem : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class WeeklyOffSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class HolidayCalendar : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class OfficeTimeSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class OvertimePolicy : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class AttendanceDeviceSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class AttendanceLocationSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeBiometricMapping : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class AttendanceDeviceConnection : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeBenefitAssignment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class BonusSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class FestivalBonusEntry : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class ProvidentFundSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeePfContribution : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class GratuityPolicySetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class GratuityCalculation : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class GratuitySettlement : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeLoanApplication : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeLoanRecovery : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class InsurancePolicySetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeInsuranceEnrollment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class InsuranceClaim : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class MedicalBenefitSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class MedicalClaimEntry : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class WelfareFundSetup : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeWelfareRequest : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class AttendanceRecord : AuditableEntity, ITenantEntity, IOrganizationScoped
{
}

public sealed partial class AttendancePunch : AuditableEntity, ITenantEntity, IOrganizationScoped
{
}

public sealed partial class AttendanceDeviceLog : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class AttendanceRegularization : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class AttendanceImportBatch : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public abstract partial class EmployeeChildEntity : IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeTransfer : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeePromotion : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeTermination : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeNominee : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveType : AuditableEntity, ITenantEntity, IAllowGlobalOrganizationScope
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
    [NotMapped] public bool PreserveEmptyOrganizationScope { get; set; }
}

public sealed partial class LeavePolicy : AuditableEntity, ITenantEntity, IAllowGlobalOrganizationScope
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
    [NotMapped] public bool PreserveEmptyOrganizationScope { get; set; }
}

public sealed partial class LeaveEntitlement : AuditableEntity, ITenantEntity, IAllowGlobalOrganizationScope
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
    [NotMapped] public bool PreserveEmptyOrganizationScope { get; set; }
}

public sealed partial class LeaveOpeningBalance : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveApplication : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveApproval : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveAdjustment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveCarryForwardRule : AuditableEntity, ITenantEntity, IAllowGlobalOrganizationScope
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
    [NotMapped] public bool PreserveEmptyOrganizationScope { get; set; }
}

public sealed partial class LeaveEncashmentRule : AuditableEntity, ITenantEntity, IAllowGlobalOrganizationScope
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
    [NotMapped] public bool PreserveEmptyOrganizationScope { get; set; }
}

public sealed partial class LeaveYearSetting : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveDayType : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveReason : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveSupportingDocument : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveApprovalLevel : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveBalanceAdjustment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveManualCorrection : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class LeaveAdjustmentReason : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class OvertimeRequest : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class OvertimeEntry : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class OvertimeAdjustment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class SalaryComponent : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class SalaryStructure : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class SalaryStructureItem : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeSalaryAssignment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class PayrollPolicyRule : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class SalaryIncrementAdjustment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class BonusIncentiveEntry : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class PayrollDeductionAdjustment : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class PayrollInput : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class PayrollRun : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class PayrollRunLine : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class Designation : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class EmployeeType : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class JobGrade : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

public sealed partial class Shift : AuditableEntity, ITenantEntity, IOrganizationScoped
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}
