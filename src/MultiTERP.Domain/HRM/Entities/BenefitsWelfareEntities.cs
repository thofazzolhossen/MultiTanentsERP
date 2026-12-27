using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

/// <summary>Benefit programme assigned to an employee (insurance, pension, allowance, wellness, etc.).</summary>
public sealed partial class EmployeeBenefitAssignment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    public string BenefitName { get; set; } = string.Empty;
    public string BenefitCode { get; set; } = string.Empty;
    public string BenefitType { get; set; } = "Health Insurance";
    public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public decimal EmployerContribution { get; set; }
    public decimal EmployeeContribution { get; set; }
    public decimal CoverageAmount { get; set; }
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
}

/// <summary>Reusable bonus plan/setup defining calculation method and eligibility.</summary>
public sealed partial class BonusSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string BonusType { get; set; } = "Festival Bonus";
    public string CalculationType { get; set; } = "Fixed";
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
    public string PercentageBase { get; set; } = "Basic Salary";
    public int EligibilityMonths { get; set; }
    public bool IsTaxable { get; set; } = true;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Festival bonus payable to an employee for a festival and bonus year.</summary>
public sealed partial class FestivalBonusEntry : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? BonusSetupId { get; set; }
    public BonusSetup? BonusSetup { get; set; }

    public string FestivalName { get; set; } = string.Empty;
    public int BonusYear { get; set; } = DateTime.UtcNow.Year;
    public decimal BasicSalary { get; set; }
    public decimal BonusAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? PaymentDate { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Provident fund scheme setup defining contribution rates, base and eligibility.</summary>
public sealed partial class ProvidentFundSetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public decimal EmployeeContributionPercent { get; set; } = 12m;
    public decimal EmployerContributionPercent { get; set; } = 12m;
    public string ContributionBase { get; set; } = "Basic Salary";
    public decimal InterestRatePercent { get; set; }
    public int EligibilityMonths { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Monthly provident fund contribution for an employee.</summary>
public sealed partial class EmployeePfContribution : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? ProvidentFundSetupId { get; set; }
    public ProvidentFundSetup? ProvidentFundSetup { get; set; }

    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal BasicSalary { get; set; }
    public decimal EmployeeContribution { get; set; }
    public decimal EmployerContribution { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal TotalContribution { get; set; }
    public string Status { get; set; } = "Posted";
    public string? Remarks { get; set; }
}

/// <summary>Gratuity policy defining benefit formula, eligibility and cap.</summary>
public sealed partial class GratuityPolicySetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public decimal GratuityDaysPerYear { get; set; } = 15m;
    public decimal WorkingDaysPerMonth { get; set; } = 26m;
    public decimal EligibilityYears { get; set; } = 5m;
    public decimal MaximumAmount { get; set; }
    public string CalculationBase { get; set; } = "Last Drawn Salary";
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Computed gratuity amount for an employee based on a selected policy.</summary>
public sealed partial class GratuityCalculation : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? GratuityPolicySetupId { get; set; }
    public GratuityPolicySetup? GratuityPolicySetup { get; set; }

    public DateTime JoinDate { get; set; }
    public DateTime CalculationDate { get; set; } = DateTime.UtcNow.Date;
    public decimal YearsOfService { get; set; }
    public decimal LastBasicSalary { get; set; }
    public decimal GratuityAmount { get; set; }
    public string Status { get; set; } = "Calculated";
    public string? Remarks { get; set; }
}

/// <summary>Gratuity settlement/payment record for an employee.</summary>
public sealed partial class GratuitySettlement : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? GratuityCalculationId { get; set; }
    public GratuityCalculation? GratuityCalculation { get; set; }

    public DateTime SettlementDate { get; set; } = DateTime.UtcNow.Date;
    public decimal SettledAmount { get; set; }
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string ReferenceNo { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? Remarks { get; set; }
}

/// <summary>Employee loan application flowing through approval, disbursement and recovery.</summary>
public sealed partial class EmployeeLoanApplication : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string LoanNo { get; set; } = string.Empty;
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    public string LoanType { get; set; } = "Personal";
    public decimal LoanAmount { get; set; }
    public int InstallmentCount { get; set; } = 1;
    public decimal MonthlyInstallment { get; set; }
    public decimal InterestRatePercent { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public DateTime ApplicationDate { get; set; } = DateTime.UtcNow.Date;
    public string Status { get; set; } = "Pending";
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }
    public string? ApprovalRemarks { get; set; }
    public DateTime? DisbursedAt { get; set; }
    public Guid? DisbursedBy { get; set; }
    public string? PaymentMethod { get; set; }
    public string? DisbursementReference { get; set; }
    public decimal TotalRecovered { get; set; }
    public decimal OutstandingAmount { get; set; }
    public string? Remarks { get; set; }

    public ICollection<EmployeeLoanRecovery> Recoveries { get; set; } = new List<EmployeeLoanRecovery>();
}

/// <summary>Loan installment recovered from an employee against a disbursed loan.</summary>
public sealed partial class EmployeeLoanRecovery : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeLoanApplicationId { get; set; }
    public EmployeeLoanApplication? LoanApplication { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    public int InstallmentNo { get; set; }
    public DateTime RecoveryDate { get; set; } = DateTime.UtcNow.Date;
    public decimal Amount { get; set; }
    public string Mode { get; set; } = "Salary Deduction";
    public string Status { get; set; } = "Recovered";
    public string? Remarks { get; set; }
}
