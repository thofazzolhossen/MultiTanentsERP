using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

/// <summary>Master salary component (earning or deduction) used inside salary structures.</summary>
public sealed partial class SalaryComponent : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string ComponentType { get; set; } = "Earning";
    public string CalculationType { get; set; } = "Fixed";
    public decimal DefaultAmount { get; set; }
    public decimal Percentage { get; set; }
    public string PercentageBase { get; set; } = "Basic";
    public bool IsTaxable { get; set; }
    public bool IsStatutory { get; set; }
    public bool IncludeInGross { get; set; } = true;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Reusable salary structure (template) that groups salary components.</summary>
public sealed partial class SalaryStructure : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public string PayFrequency { get; set; } = "Monthly";
    public string Currency { get; set; } = "USD";
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }

    public ICollection<SalaryStructureItem> Items { get; set; } = new List<SalaryStructureItem>();
}

/// <summary>Component line inside a salary structure with its fixed or percentage rule.</summary>
public sealed partial class SalaryStructureItem : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid SalaryStructureId { get; set; }
    public SalaryStructure? SalaryStructure { get; set; }
    public Guid SalaryComponentId { get; set; }
    public SalaryComponent? SalaryComponent { get; set; }

    public string CalculationType { get; set; } = "Fixed";
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
    public string PercentageBase { get; set; } = "Basic";
    public int DisplayOrder { get; set; }
}

/// <summary>Employee-level salary assignment referencing a structure and basic salary.</summary>
public sealed partial class EmployeeSalaryAssignment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? SalaryStructureId { get; set; }
    public SalaryStructure? SalaryStructure { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public decimal BasicSalary { get; set; }
    public decimal GrossSalary { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetSalary { get; set; }
    public string Currency { get; set; } = "USD";
    public string PayFrequency { get; set; } = "Monthly";
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
}

/// <summary>Company payroll policy and calculation rules applied while processing payroll.</summary>
public sealed partial class PayrollPolicyRule : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;

    public decimal WorkingDaysPerMonth { get; set; } = 26m;
    public decimal WorkingHoursPerDay { get; set; } = 8m;
    public bool AttendanceIntegrationEnabled { get; set; } = true;
    public bool AbsentDeductionEnabled { get; set; } = true;
    public decimal LateGraceMinutes { get; set; } = 10m;
    public int AllowedLateCount { get; set; } = 3;
    public bool LateDeductionEnabled { get; set; }
    public decimal LateDeductionAmount { get; set; }
    public bool OvertimeEnabled { get; set; } = true;
    public decimal OvertimeRateMultiplier { get; set; } = 1.5m;
    public bool BonusIncluded { get; set; } = true;
    public bool TaxEnabled { get; set; }
    public decimal TaxPercentage { get; set; }
    public bool ProvidentFundEnabled { get; set; }
    public decimal ProvidentFundEmployeePercent { get; set; }
    public decimal ProvidentFundEmployerPercent { get; set; }
    public string RoundOffMode { get; set; } = "None";
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Recorded salary increment or basic salary adjustment for an employee.</summary>
public sealed partial class SalaryIncrementAdjustment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow.Date;
    public string AdjustmentType { get; set; } = "Increment";
    public decimal PreviousBasicSalary { get; set; }
    public decimal NewBasicSalary { get; set; }
    public decimal IncrementAmount { get; set; }
    public decimal IncrementPercent { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Recorded";
    public DateTime? AppliedAt { get; set; }
    public Guid? AppliedBy { get; set; }
}

/// <summary>Bonus, incentive, commission or ex-gratia entry paid in a payroll period.</summary>
public sealed partial class BonusIncentiveEntry : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string EntryType { get; set; } = "Bonus";
    public string Title { get; set; } = string.Empty;
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal Amount { get; set; }
    public bool IsTaxable { get; set; } = true;
    public string Status { get; set; } = "Pending";
    public DateTime? ApprovedAt { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Deduction or other adjustment (loan, advance, fine) recovered in a payroll period.</summary>
public sealed partial class PayrollDeductionAdjustment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string DeductionType { get; set; } = "Loan";
    public string Description { get; set; } = string.Empty;
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal Amount { get; set; }
    public string RecoveryMode { get; set; } = "One-time";
    public string Status { get; set; } = "Pending";
    public DateTime? ApprovedAt { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Monthly payroll input for one employee, manual or imported from attendance.</summary>
public sealed partial class PayrollInput : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal WorkingDays { get; set; }
    public decimal PresentDays { get; set; }
    public decimal PaidLeaveDays { get; set; }
    public decimal AbsentDays { get; set; }
    public decimal OvertimeHours { get; set; }
    public int LateCount { get; set; }
    public string Source { get; set; } = "Manual";
    public string? Remarks { get; set; }
}

/// <summary>Payroll run (batch) for a company/branch and pay period with approval workflow state.</summary>
public sealed partial class PayrollRun : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string RunNo { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public DateTime PayDate { get; set; } = DateTime.UtcNow.Date;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string PayFrequency { get; set; } = "Monthly";
    public string Status { get; set; } = "Draft";
    public int EmployeeCount { get; set; }
    public decimal GrossTotal { get; set; }
    public decimal DeductionTotal { get; set; }
    public decimal NetTotal { get; set; }
    public decimal EmployerCost { get; set; }
    public string? Notes { get; set; }

    public Guid? ProcessedBy { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewRemarks { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovalRemarks { get; set; }
    public string? PaymentMethod { get; set; }
    public string? PaymentReference { get; set; }
    public Guid? DisbursedBy { get; set; }
    public DateTime? DisbursedAt { get; set; }

    public ICollection<PayrollRunLine> Lines { get; set; } = new List<PayrollRunLine>();
}

/// <summary>Employee salary line produced by processing a payroll run.</summary>
public sealed partial class PayrollRunLine : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid PayrollRunId { get; set; }
    public PayrollRun? PayrollRun { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string EmployeeNo { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string? BranchName { get; set; }
    public string? DesignationName { get; set; }

    public decimal BasicSalary { get; set; }
    public decimal StructureGross { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public decimal WorkingDays { get; set; }
    public decimal PresentDays { get; set; }
    public decimal PaidLeaveDays { get; set; }
    public decimal AbsentDays { get; set; }
    public decimal OvertimeHours { get; set; }
    public decimal OvertimeAmount { get; set; }
    public decimal BonusAmount { get; set; }
    public decimal LopAmount { get; set; }
    public decimal OtherDeductionAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ProvidentFundAmount { get; set; }
    public decimal EmployerPfAmount { get; set; }
    public bool IsVerified { get; set; }
    public Guid? VerifiedBy { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? Remarks { get; set; }
    public string EarningBreakdownJson { get; set; } = "[]";
    public string DeductionBreakdownJson { get; set; } = "[]";
}
