namespace MultiTERP.Application.HRM.DTOs;

public static class BenefitsWelfareOptionValues
{
    public static readonly string[] BenefitTypes =
        ["Health Insurance", "Life Insurance", "Pension", "Provident Fund", "Allowance", "Wellness", "Education", "Other"];
    public static readonly string[] BenefitStatuses = ["Active", "Inactive", "Expired"];
    public static readonly string[] BonusSetupTypes =
        ["Festival Bonus", "Performance Bonus", "Annual Bonus", "Attendance Bonus", "Profit Sharing"];
    public static readonly string[] CalculationTypes = ["Fixed", "Percentage"];
    public static readonly string[] BonusBases = ["Basic Salary", "Gross Salary"];
    public static readonly string[] FestivalBonusStatuses = ["Pending", "Approved", "Paid", "Rejected"];
    public static readonly string[] PfContributionStatuses = ["Draft", "Posted"];
    public static readonly string[] ContributionBases = ["Basic Salary", "Gross Salary"];
    public static readonly string[] GratuityCalculationBases = ["Basic Salary", "Last Drawn Salary"];
    public static readonly string[] GratuityStatuses = ["Calculated", "Approved"];
    public static readonly string[] GratuitySettlementStatuses = ["Pending", "Settled", "Cancelled"];
    public static readonly string[] LoanTypes = ["Personal", "Housing", "Vehicle", "Education", "Medical", "Emergency"];
    public static readonly string[] LoanStatuses = ["Pending", "Approved", "Rejected", "Disbursed", "Closed"];
    public static readonly string[] LoanPaymentMethods = ["Bank Transfer", "Cheque", "Cash"];
    public static readonly string[] LoanRecoveryModes = ["Salary Deduction", "Bank Transfer", "Cash", "Cheque"];

    // ---------- 6. Insurance Management ----------
    public static readonly string[] InsurancePolicyTypes =
        ["Health Insurance", "Life Insurance", "Accident Insurance", "Critical Illness", "Travel Insurance", "Group Personal Accident", "Other"];
    public static readonly string[] InsuranceEnrollmentStatuses = ["Pending", "Active", "Cancelled"];
    public static readonly string[] InsuranceClaimTypes =
        ["Hospitalization", "Surgery", "Outpatient", "Maternity", "Dental", "Vision", "Accidental", "Critical Illness", "Other"];
    public static readonly string[] InsuranceClaimStatuses = ["Pending", "Approved", "Rejected", "Settled"];

    // ---------- 7. Medical Benefits Management ----------
    public static readonly string[] MedicalBenefitTypes =
        ["Outpatient", "Hospitalization", "Dental", "Vision", "Maternity", "Diagnostic", "Pharmacy", "Wellness", "Other"];
    public static readonly string[] MedicalClaimStatuses = ["Pending", "Approved", "Rejected", "Paid"];

    // ---------- 8. Employee Welfare Management ----------
    public static readonly string[] WelfareFundTypes =
        ["General Welfare", "Medical Assistance", "Education Assistance", "Housing Assistance", "Family Support", "Emergency Relief", "Recreation", "Other"];
    public static readonly string[] WelfareAssistanceTypes =
        ["Medical Assistance", "Education Assistance", "Housing Assistance", "Marriage Assistance", "Funeral Assistance", "Disaster Relief", "Family Support", "Other"];
    public static readonly string[] WelfareRequestStatuses = ["Pending", "Approved", "Rejected", "Disbursed"];
}

public sealed record BenefitsEmployeeOptionDto(
    Guid Id,
    string EmployeeNo,
    string Name,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    decimal? MonthlySalary);

public sealed record BenefitsLoanOptionDto(
    Guid Id,
    string LoanNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? BranchName,
    string LoanType,
    decimal LoanAmount,
    decimal MonthlyInstallment,
    decimal TotalRecovered,
    decimal OutstandingAmount,
    int InstallmentCount,
    string Status);

public sealed record BenefitsEnrollmentOptionDto(
    Guid Id,
    string EnrollmentNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    Guid? InsurancePolicySetupId,
    string? PolicyName,
    decimal CoverageAmount,
    string Status);

public sealed record BenefitsWelfareLookupsDto(
    IReadOnlyList<BenefitsEmployeeOptionDto> Employees,
    IReadOnlyList<HrmOptionDto> Branches,
    IReadOnlyList<HrmOptionDto> BonusSetups,
    IReadOnlyList<HrmOptionDto> PfSetups,
    IReadOnlyList<HrmOptionDto> GratuityPolicies,
    IReadOnlyList<BenefitsLoanOptionDto> Loans,
    IReadOnlyList<int> Years,
    IReadOnlyList<int> Months,
    IReadOnlyList<HrmOptionDto>? InsurancePolicies = null,
    IReadOnlyList<HrmOptionDto>? MedicalBenefits = null,
    IReadOnlyList<HrmOptionDto>? WelfareFunds = null,
    IReadOnlyList<BenefitsEnrollmentOptionDto>? InsuranceEnrollments = null);

// ---------- 1. Employee Benefit Management ----------

public sealed record EmployeeBenefitAssignmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    string BenefitName,
    string BenefitCode,
    string BenefitType,
    DateTime EnrollmentDate,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    decimal EmployerContribution,
    decimal EmployeeContribution,
    decimal CoverageAmount,
    string Status,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeBenefitAssignmentRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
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

// ---------- 2. Bonus Management ----------

public sealed record BonusSetupDto(
    Guid Id,
    string Name,
    string Code,
    string BonusType,
    string CalculationType,
    decimal Amount,
    decimal Percentage,
    string PercentageBase,
    int EligibilityMonths,
    bool IsTaxable,
    DateTime EffectiveFrom,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class BonusSetupRequest : OrganizationScopedRequest
{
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

public sealed record FestivalBonusEntryDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? BonusSetupId,
    string? BonusSetupName,
    string FestivalName,
    int BonusYear,
    decimal BasicSalary,
    decimal BonusAmount,
    string Status,
    DateTime? PaymentDate,
    DateTime? ApprovedAt,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class FestivalBonusEntryRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid? BonusSetupId { get; set; }
    public string FestivalName { get; set; } = string.Empty;
    public int BonusYear { get; set; } = DateTime.UtcNow.Year;
    public decimal BasicSalary { get; set; }
    public decimal BonusAmount { get; set; }
    public string? Remarks { get; set; }
}

// ---------- 3. Provident Fund Management ----------

public sealed record ProvidentFundSetupDto(
    Guid Id,
    string Name,
    string Code,
    decimal EmployeeContributionPercent,
    decimal EmployerContributionPercent,
    string ContributionBase,
    decimal InterestRatePercent,
    int EligibilityMonths,
    DateTime EffectiveFrom,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class ProvidentFundSetupRequest : OrganizationScopedRequest
{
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

public sealed record EmployeePfContributionDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? ProvidentFundSetupId,
    string? ProvidentFundSetupName,
    int PayYear,
    int PayMonth,
    decimal BasicSalary,
    decimal EmployeeContribution,
    decimal EmployerContribution,
    decimal InterestAmount,
    decimal TotalContribution,
    string Status,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeePfContributionRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid? ProvidentFundSetupId { get; set; }
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal BasicSalary { get; set; }
    public decimal InterestAmount { get; set; }
    public string Status { get; set; } = "Posted";
    public string? Remarks { get; set; }
}

// ---------- 4. Gratuity Management ----------

public sealed record GratuityPolicySetupDto(
    Guid Id,
    string Name,
    string Code,
    decimal GratuityDaysPerYear,
    decimal WorkingDaysPerMonth,
    decimal EligibilityYears,
    decimal MaximumAmount,
    string CalculationBase,
    DateTime EffectiveFrom,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class GratuityPolicySetupRequest : OrganizationScopedRequest
{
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

public sealed record GratuityCalculationDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? GratuityPolicySetupId,
    string? PolicyName,
    DateTime JoinDate,
    DateTime CalculationDate,
    decimal YearsOfService,
    decimal LastBasicSalary,
    decimal GratuityAmount,
    string Status,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class GratuityCalculationRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid? GratuityPolicySetupId { get; set; }
    public DateTime JoinDate { get; set; }
    public DateTime CalculationDate { get; set; } = DateTime.UtcNow.Date;
    public decimal LastBasicSalary { get; set; }
    public string? Remarks { get; set; }
}

public sealed record GratuitySettlementDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? GratuityCalculationId,
    decimal? CalculationAmount,
    DateTime SettlementDate,
    decimal SettledAmount,
    string PaymentMethod,
    string ReferenceNo,
    string Status,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class GratuitySettlementRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid? GratuityCalculationId { get; set; }
    public DateTime SettlementDate { get; set; } = DateTime.UtcNow.Date;
    public decimal SettledAmount { get; set; }
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string ReferenceNo { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

// ---------- 5. Employee Loan Management ----------

public sealed record EmployeeLoanApplicationDto(
    Guid Id,
    string LoanNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    string LoanType,
    decimal LoanAmount,
    int InstallmentCount,
    decimal MonthlyInstallment,
    decimal InterestRatePercent,
    string Purpose,
    DateTime ApplicationDate,
    string Status,
    DateTime? ApprovedAt,
    string? ApprovalRemarks,
    DateTime? DisbursedAt,
    string? PaymentMethod,
    string? DisbursementReference,
    decimal TotalRecovered,
    decimal OutstandingAmount,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeLoanApplicationRequest : OrganizationScopedRequest
{
    public string? LoanNo { get; set; }
    public Guid EmployeeId { get; set; }
    public string LoanType { get; set; } = "Personal";
    public decimal LoanAmount { get; set; }
    public int InstallmentCount { get; set; } = 12;
    public decimal InterestRatePercent { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public DateTime ApplicationDate { get; set; } = DateTime.UtcNow.Date;
    public string? Remarks { get; set; }
}

public sealed class LoanDecisionRequest : OrganizationScopedRequest
{
    public string? Remarks { get; set; }
}

public sealed class EmployeeLoanDisbursementRequest : OrganizationScopedRequest
{
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string ReferenceNo { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public sealed record EmployeeLoanRecoveryDto(
    Guid Id,
    Guid EmployeeLoanApplicationId,
    string LoanNo,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? BranchName,
    int InstallmentNo,
    DateTime RecoveryDate,
    decimal Amount,
    string Mode,
    string Status,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeLoanRecoveryRequest : OrganizationScopedRequest
{
    public Guid EmployeeLoanApplicationId { get; set; }
    public DateTime RecoveryDate { get; set; } = DateTime.UtcNow.Date;
    public decimal Amount { get; set; }
    public string Mode { get; set; } = "Salary Deduction";
    public string? Remarks { get; set; }
}
