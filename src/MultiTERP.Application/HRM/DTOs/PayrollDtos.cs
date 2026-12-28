namespace MultiTERP.Application.HRM.DTOs;

public static class PayrollOptionValues
{
    public static readonly string[] ComponentTypes = ["Earning", "Deduction"];
    public static readonly string[] CalculationTypes = ["Fixed", "Percentage"];
    public static readonly string[] PercentageBases = ["Basic", "Gross"];
    public static readonly string[] PayFrequencies = ["Monthly", "Biweekly", "Weekly"];
    public static readonly string[] AssignmentStatuses = ["Active", "Inactive"];
    public static readonly string[] PaymentMethods = ["Bank Transfer", "Cash", "Cheque"];
    public static readonly string[] RoundOffModes = ["None", "Nearest", "Up", "Down"];
    public static readonly string[] IncrementTypes = ["Increment", "Decrement", "Adjustment"];
    public static readonly string[] IncrementStatuses = ["Recorded", "Applied"];
    public static readonly string[] BonusTypes = ["Bonus", "Incentive", "Commission", "Ex-gratia"];
    public static readonly string[] DeductionTypes = ["Loan", "Salary Advance", "Fine", "Other"];
    public static readonly string[] RecoveryModes = ["One-time", "Installment"];
    public static readonly string[] EntryStatuses = ["Pending", "Approved", "Rejected"];
    public static readonly string[] InputSources = ["Manual", "Attendance"];
    public static readonly string[] RunStatuses = ["Draft", "Processed", "Reviewed", "Approved", "Rejected", "Disbursed"];

    public static bool TryCanonicalize(string? value, IReadOnlyList<string> allowed, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = Normalize(value);
        foreach (var option in allowed)
        {
            if (Normalize(option) == key)
            {
                canonical = option;
                return true;
            }
        }

        return false;
    }

    public static string CanonicalOr(string? value, IReadOnlyList<string> allowed, string fallback) =>
        TryCanonicalize(value, allowed, out var canonical) ? canonical : fallback;

    private static string Normalize(string value) =>
        value.Trim().Replace(" ", string.Empty).Replace("-", string.Empty).Replace("_", string.Empty)
            .ToLowerInvariant();
}

public sealed record PayrollComponentOptionDto(
    Guid Id,
    string Name,
    string Code,
    string ComponentType,
    string CalculationType,
    decimal DefaultAmount,
    decimal Percentage,
    string PercentageBase,
    bool IsTaxable,
    bool IncludeInGross,
    int DisplayOrder,
    bool IsActive);

public sealed record PayrollLookupsDto(
    IReadOnlyList<EmployeeMovementEmployeeDto> Employees,
    IReadOnlyList<HrmOptionDto> Branches,
    IReadOnlyList<HrmOptionDto> Departments,
    IReadOnlyList<PayrollComponentOptionDto> Components,
    IReadOnlyList<HrmOptionDto> Structures,
    IReadOnlyList<HrmOptionDto> Policies,
    IReadOnlyList<int> Years,
    IReadOnlyList<int> Months);

public sealed record SalaryComponentDto(
    Guid Id,
    string Name,
    string Code,
    string ComponentType,
    string CalculationType,
    decimal DefaultAmount,
    decimal Percentage,
    string PercentageBase,
    bool IsTaxable,
    bool IsStatutory,
    bool IncludeInGross,
    int DisplayOrder,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class SalaryComponentRequest : OrganizationScopedRequest
{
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

public sealed record SalaryStructureItemDto(
    Guid Id,
    Guid SalaryComponentId,
    string ComponentName,
    string ComponentCode,
    string ComponentType,
    string CalculationType,
    decimal Amount,
    decimal Percentage,
    string PercentageBase,
    int DisplayOrder);

public sealed record SalaryStructureDto(
    Guid Id,
    string Name,
    string Code,
    Guid? BranchId,
    string? BranchName,
    DateTime EffectiveFrom,
    string PayFrequency,
    string Currency,
    bool IsDefault,
    bool IsActive,
    string? Description,
    IReadOnlyList<SalaryStructureItemDto> Items,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class SalaryStructureItemRequest : OrganizationScopedRequest
{
    public Guid SalaryComponentId { get; set; }
    public string CalculationType { get; set; } = "Fixed";
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
    public string PercentageBase { get; set; } = "Basic";
}

public sealed class SalaryStructureRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public string PayFrequency { get; set; } = "Monthly";
    public string Currency { get; set; } = "USD";
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
    public string? ItemsJson { get; set; }
}

public sealed record EmployeeSalaryAssignmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    Guid? SalaryStructureId,
    string? SalaryStructureName,
    DateTime EffectiveFrom,
    decimal BasicSalary,
    decimal GrossSalary,
    decimal TotalDeductions,
    decimal NetSalary,
    string Currency,
    string PayFrequency,
    string PaymentMethod,
    string Status,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class EmployeeSalaryAssignmentRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid? SalaryStructureId { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public decimal BasicSalary { get; set; }
    public string Currency { get; set; } = "USD";
    public string PayFrequency { get; set; } = "Monthly";
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
}

public sealed record PayrollPolicyRuleDto(
    Guid Id,
    string Name,
    string Code,
    Guid? BranchId,
    string? BranchName,
    DateTime EffectiveFrom,
    decimal WorkingDaysPerMonth,
    decimal WorkingHoursPerDay,
    bool AttendanceIntegrationEnabled,
    bool AbsentDeductionEnabled,
    decimal LateGraceMinutes,
    int AllowedLateCount,
    bool LateDeductionEnabled,
    decimal LateDeductionAmount,
    bool OvertimeEnabled,
    decimal OvertimeRateMultiplier,
    bool BonusIncluded,
    bool TaxEnabled,
    decimal TaxPercentage,
    bool ProvidentFundEnabled,
    decimal ProvidentFundEmployeePercent,
    decimal ProvidentFundEmployerPercent,
    string RoundOffMode,
    bool IsDefault,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class PayrollPolicyRuleRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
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

public sealed record SalaryIncrementAdjustmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    DateTime EffectiveDate,
    string AdjustmentType,
    decimal PreviousBasicSalary,
    decimal NewBasicSalary,
    decimal IncrementAmount,
    decimal IncrementPercent,
    string Reason,
    string Status,
    DateTime? AppliedAt,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class SalaryIncrementAdjustmentRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow.Date;
    public string AdjustmentType { get; set; } = "Increment";
    public decimal PreviousBasicSalary { get; set; }
    public decimal NewBasicSalary { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed record BonusIncentiveEntryDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    string EntryType,
    string Title,
    int PayYear,
    int PayMonth,
    decimal Amount,
    bool IsTaxable,
    string Status,
    DateTime? ApprovedAt,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class BonusIncentiveEntryRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public string EntryType { get; set; } = "Bonus";
    public string Title { get; set; } = string.Empty;
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal Amount { get; set; }
    public bool IsTaxable { get; set; } = true;
    public string Status { get; set; } = "Pending";
    public string? Remarks { get; set; }
}

public sealed record PayrollDeductionAdjustmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    string DeductionType,
    string Description,
    int PayYear,
    int PayMonth,
    decimal Amount,
    string RecoveryMode,
    string Status,
    DateTime? ApprovedAt,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class PayrollDeductionAdjustmentRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public string DeductionType { get; set; } = "Loan";
    public string Description { get; set; } = string.Empty;
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal Amount { get; set; }
    public string RecoveryMode { get; set; } = "One-time";
    public string Status { get; set; } = "Pending";
    public string? Remarks { get; set; }
}

public sealed record PayrollInputDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid? BranchId,
    string? BranchName,
    int PayYear,
    int PayMonth,
    decimal WorkingDays,
    decimal PresentDays,
    decimal PaidLeaveDays,
    decimal AbsentDays,
    decimal OvertimeHours,
    int LateCount,
    string Source,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class PayrollInputRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public decimal WorkingDays { get; set; }
    public decimal PresentDays { get; set; }
    public decimal PaidLeaveDays { get; set; }
    public decimal AbsentDays { get; set; }
    public decimal OvertimeHours { get; set; }
    public int LateCount { get; set; }
    public string? Remarks { get; set; }
}

public sealed class PayrollInputImportRequest : OrganizationScopedRequest
{
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
}

public sealed record PayrollInputImportResultDto(int Processed, int Created, int Updated, string Message);

public sealed record PayrollBreakdownItemDto(string Name, decimal Amount);

public sealed record PayrollRunDto(
    Guid Id,
    string RunNo,
    string Title,
    int PayYear,
    int PayMonth,
    DateTime PayDate,
    Guid? BranchId,
    string? BranchName,
    string PayFrequency,
    string Status,
    int EmployeeCount,
    decimal GrossTotal,
    decimal DeductionTotal,
    decimal NetTotal,
    decimal EmployerCost,
    string? Notes,
    Guid? ProcessedBy,
    DateTime? ProcessedAt,
    Guid? ReviewedBy,
    DateTime? ReviewedAt,
    string? ReviewRemarks,
    Guid? ApprovedBy,
    DateTime? ApprovedAt,
    string? ApprovalRemarks,
    string? PaymentMethod,
    string? PaymentReference,
    Guid? DisbursedBy,
    DateTime? DisbursedAt,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class PayrollRunRequest : OrganizationScopedRequest
{
    public string? Title { get; set; }
    public int PayYear { get; set; } = DateTime.UtcNow.Year;
    public int PayMonth { get; set; } = DateTime.UtcNow.Month;
    public DateTime PayDate { get; set; } = DateTime.UtcNow.Date;
    public string PayFrequency { get; set; } = "Monthly";
    public string? Notes { get; set; }
}

public sealed class PayrollDecisionRequest : OrganizationScopedRequest
{
    public string? Remarks { get; set; }
}

public sealed class PayrollDisbursementRequest : OrganizationScopedRequest
{
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string? PaymentReference { get; set; }
}

public sealed record PayrollRunLineDto(
    Guid Id,
    Guid PayrollRunId,
    string RunNo,
    string Title,
    int PayYear,
    int PayMonth,
    string RunStatus,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    string? BranchName,
    string? DesignationName,
    decimal BasicSalary,
    decimal StructureGross,
    decimal TotalEarnings,
    decimal TotalDeductions,
    decimal NetPay,
    decimal WorkingDays,
    decimal PresentDays,
    decimal PaidLeaveDays,
    decimal AbsentDays,
    decimal OvertimeHours,
    decimal OvertimeAmount,
    decimal BonusAmount,
    decimal LopAmount,
    decimal OtherDeductionAmount,
    decimal TaxAmount,
    decimal ProvidentFundAmount,
    decimal EmployerPfAmount,
    bool IsVerified,
    DateTime? VerifiedAt,
    string? Remarks,
    IReadOnlyList<PayrollBreakdownItemDto> Earnings,
    IReadOnlyList<PayrollBreakdownItemDto> Deductions);

public sealed record PayslipReportRowDto(
    Guid PayrollRunId,
    string RunNo,
    string Title,
    int PayYear,
    int PayMonth,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    string? BranchName,
    string ComponentName,
    string ComponentType,
    decimal Amount,
    decimal TotalEarnings,
    decimal TotalDeductions,
    decimal NetPay,
    bool IsVerified);
