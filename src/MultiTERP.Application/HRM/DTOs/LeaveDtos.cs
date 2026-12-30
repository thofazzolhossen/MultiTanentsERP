using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.DTOs;

public static class LeaveStatusValues
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = [Pending, Approved, Rejected, Cancelled];

    public static bool TryCanonicalize(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        foreach (var status in All)
        {
            if (string.Equals(status, key, StringComparison.OrdinalIgnoreCase))
            {
                canonical = status;
                return true;
            }
        }

        return false;
    }

    public static string CanonicalOr(string? value, string fallback) =>
        TryCanonicalize(value, out var canonical) ? canonical : fallback;
}

public static class LeaveHalfDaySessionValues
{
    public const string FirstHalf = "FirstHalf";
    public const string SecondHalf = "SecondHalf";

    public static readonly string[] All = [FirstHalf, SecondHalf];

    public static bool TryCanonicalize(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        foreach (var session in All)
        {
            if (string.Equals(session, key, StringComparison.OrdinalIgnoreCase))
            {
                canonical = session;
                return true;
            }
        }

        return false;
    }

    public static string CanonicalOr(string? value, string fallback) =>
        TryCanonicalize(value, out var canonical) ? canonical : fallback;
}

public static class LeaveAdjustmentTypeValues
{
    public const string Add = "Add";
    public const string Deduct = "Deduct";
    public const string Both = "Both";

    public static readonly string[] BalanceTypes = [Add, Deduct];
    public static readonly string[] ReasonTypes = [Add, Deduct, Both];

    public static bool TryCanonicalize(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        foreach (var option in ReasonTypes)
        {
            if (string.Equals(option, key, StringComparison.OrdinalIgnoreCase))
            {
                canonical = option;
                return true;
            }
        }

        return false;
    }
}

public sealed record LeaveTypeDto(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    bool IsPaid,
    bool RequiresDocument,
    bool AllowsHalfDay,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    Guid? BranchId = null,
    Guid? DepartmentId = null,
    Guid? SectionId = null);

public sealed class LeaveTypeRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPaid { get; set; } = true;
    public bool RequiresDocument { get; set; }
    public bool AllowsHalfDay { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed record LeavePolicyDto(
    Guid Id,
    string Name,
    string Code,
    Guid LeaveTypeId,
    string LeaveTypeName,
    DateTime EffectiveFrom,
    decimal AnnualEntitlementDays,
    int MaxConsecutiveDays,
    bool AllowsHalfDay,
    bool RequiresDocument,
    int ApprovalLevels,
    bool CarryForwardEnabled,
    decimal MaxCarryForwardDays,
    int CarryForwardExpiryMonths,
    bool EncashmentEnabled,
    decimal MaxEncashmentDays,
    decimal MinimumBalanceAfterEncashment,
    bool IsDefault,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    Guid? BranchId = null,
    Guid? DepartmentId = null,
    Guid? SectionId = null);

public sealed class LeavePolicyRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public decimal AnnualEntitlementDays { get; set; } = 12m;
    public int MaxConsecutiveDays { get; set; }
    public bool AllowsHalfDay { get; set; } = true;
    public bool RequiresDocument { get; set; }
    public int ApprovalLevels { get; set; } = 1;
    public bool CarryForwardEnabled { get; set; }
    public decimal MaxCarryForwardDays { get; set; }
    public int CarryForwardExpiryMonths { get; set; }
    public bool EncashmentEnabled { get; set; }
    public decimal MaxEncashmentDays { get; set; }
    public decimal MinimumBalanceAfterEncashment { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

public sealed record LeaveOpeningBalanceDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    int LeaveYear,
    decimal OpeningDays,
    string? Remarks,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveOpeningBalanceRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public decimal OpeningDays { get; set; }
    public string? Remarks { get; set; }
}

public sealed record LeaveOpeningBalanceMatrixColumnDto(
    Guid LeaveTypeId,
    string LeaveTypeName,
    string? Code);

public sealed record LeaveOpeningBalanceMatrixCellDto(
    Guid? Id,
    Guid LeaveTypeId,
    decimal OpeningDays,
    decimal EntitledDays,
    string? Remarks);

public sealed record LeaveOpeningBalanceMatrixRowDto(
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? BranchName,
    string? DepartmentName,
    IReadOnlyList<LeaveOpeningBalanceMatrixCellDto> Cells,
    string? SectionName = null,
    string? DesignationName = null);

public sealed record LeaveOpeningBalanceMatrixDto(
    int LeaveYear,
    IReadOnlyList<LeaveOpeningBalanceMatrixColumnDto> LeaveTypes,
    IReadOnlyList<LeaveOpeningBalanceMatrixRowDto> Employees,
    string? LeaveYearName = null,
    bool IsLeaveYearClosed = false,
    int DefaultLeaveYear = 0,
    int? NextLeaveYear = null,
    string? NextLeaveYearName = null);

public sealed class LeaveOpeningBalanceMatrixSaveCell
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public decimal OpeningDays { get; set; }
    public string? Remarks { get; set; }
}

public sealed class LeaveOpeningBalanceMatrixSaveRequest
{
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public List<LeaveOpeningBalanceMatrixSaveCell> Cells { get; set; } = [];
}

public sealed record LeaveOpeningBalanceMatrixSaveResultDto(
    int SavedCount,
    int CreatedCount,
    int UpdatedCount);

public sealed class LeaveOpeningBalanceCopyRequest
{
    public int SourceYear { get; set; }
    public int? TargetYear { get; set; }
    public Guid? LeaveTypeId { get; set; }
    public Guid[]? BranchIds { get; set; }
    public Guid[]? DepartmentIds { get; set; }
    public Guid[]? SectionIds { get; set; }
    public Guid[]? EmployeeIds { get; set; }
    public bool OverwriteExisting { get; set; } = true;
}

public sealed record LeaveOpeningBalanceCopyResultDto(
    int SourceYear,
    int TargetYear,
    int SourceCount,
    int CopiedCount,
    int CreatedCount,
    int UpdatedCount,
    int SkippedCount);

public sealed record LeaveApplicationBalancePreviewDto(
    int LeaveYear,
    decimal EntitlementDays,
    decimal OpeningDays,
    decimal AdjustmentDays,
    decimal AvailedDays,
    decimal RemainingDays,
    string? LeavePolicyName,
    bool IsLeaveYearClosed);

public sealed record LeaveApprovalDto(
    Guid Id,
    int Level,
    Guid? ApproverUserId,
    string Decision,
    string? Remarks,
    DateTime DecidedAt);

public sealed record LeaveApplicationDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    string? BranchName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    Guid? LeavePolicyId,
    string? LeavePolicyName,
    DateTime FromDate,
    DateTime ToDate,
    bool IsHalfDay,
    string? HalfDaySession,
    decimal TotalDays,
    string Reason,
    string? SupportingDocumentName,
    string? SupportingDocumentPath,
    string Status,
    int CurrentApprovalLevel,
    int RequiredApprovalLevels,
    Guid? ApprovedBy,
    DateTime? ApprovedAt,
    string? ApproverRemarks,
    IReadOnlyList<LeaveApprovalDto> Approvals,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveApplicationRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public Guid? LeavePolicyId { get; set; }
    public DateTime FromDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime ToDate { get; set; } = DateTime.UtcNow.Date;
    public bool IsHalfDay { get; set; }
    public string? HalfDaySession { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? SupportingDocumentName { get; set; }
    public string? SupportingDocumentPath { get; set; }
}

public sealed record LeaveAdjustmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    int LeaveYear,
    decimal AdjustmentDays,
    decimal PreviousBalance,
    decimal NewBalance,
    string Reason,
    DateTime CreationTime);

public sealed class LeaveAdjustmentRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public decimal AdjustmentDays { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed record LeaveBalanceDto(
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    string? BranchName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    int LeaveYear,
    decimal AllocatedDays,
    decimal AvailedDays,
    decimal AdjustmentDays,
    decimal RemainingDays);

public sealed record EmployeeLeaveBalanceDto(
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    string? BranchName,
    int LeaveYear,
    int LeaveTypeCount,
    decimal AllocatedDays,
    decimal AvailedDays,
    decimal AdjustmentDays,
    decimal RemainingDays);

public sealed record LeaveBalanceTotalsDto(
    int EmployeeCount,
    int RowCount,
    decimal AllocatedDays,
    decimal AvailedDays,
    decimal AdjustmentDays,
    decimal RemainingDays);

public sealed record CompanyDepartmentLeaveBalanceDto(
    string CompanyName,
    string? DepartmentName,
    int EmployeeCount,
    int LeaveTypeCount,
    decimal AllocatedDays,
    decimal AvailedDays,
    decimal AdjustmentDays,
    decimal RemainingDays);

public sealed record LeaveHistoryStatusSummaryDto(
    int ApprovedCount,
    int RejectedCount,
    int CancelledCount,
    decimal ApprovedDays,
    decimal RejectedDays,
    decimal CancelledDays);

public sealed record LeaveYearOptionDto(
    int Year,
    string Name,
    bool IsCurrent,
    bool IsClosed,
    bool IsActive);

public sealed record LeaveLookupsDto(
    IReadOnlyList<EmployeeMovementEmployeeDto> Employees,
    IReadOnlyList<HrmOptionDto> LeaveTypes,
    IReadOnlyList<HrmOptionDto> LeavePolicies,
    IReadOnlyList<HrmOptionDto> Departments,
    IReadOnlyList<HrmOptionDto> Branches,
    IReadOnlyList<HrmOptionDto> Sections,
    IReadOnlyList<int> Years,
    int CurrentLeaveYear = 0,
    IReadOnlyList<LeaveYearOptionDto>? LeaveYearOptions = null);

public sealed record LeaveSupportingDocumentLookupsDto(
    IReadOnlyList<HrmOptionDto> Applications);

public sealed record LeaveCarryForwardRuleDto(
    Guid Id,
    string Name,
    string Code,
    Guid LeaveTypeId,
    string LeaveTypeName,
    decimal MaxCarryForwardDays,
    int ExpiryMonths,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    Guid? BranchId = null,
    Guid? DepartmentId = null,
    Guid? SectionId = null);

public sealed class LeaveCarryForwardRuleRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public decimal MaxCarryForwardDays { get; set; } = 5m;
    public int ExpiryMonths { get; set; } = 6;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

public sealed record LeaveEncashmentRuleDto(
    Guid Id,
    string Name,
    string Code,
    Guid LeaveTypeId,
    string LeaveTypeName,
    decimal MaxEncashmentDays,
    decimal MinimumBalanceAfterEncashment,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    Guid? BranchId = null,
    Guid? DepartmentId = null,
    Guid? SectionId = null);

public sealed class LeaveEncashmentRuleRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public decimal MaxEncashmentDays { get; set; } = 5m;
    public decimal MinimumBalanceAfterEncashment { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

public sealed record LeaveYearSettingDto(
    Guid Id,
    int Year,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    bool IsCurrent,
    bool IsClosed,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime,
    Guid? BranchId = null,
    Guid? DepartmentId = null,
    Guid? SectionId = null);

public sealed class LeaveYearSettingRequest : OrganizationScopedRequest
{
    public int Year { get; set; } = DateTime.UtcNow.Year;
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; } = new(DateTime.UtcNow.Year, 1, 1);
    public DateTime EndDate { get; set; } = new(DateTime.UtcNow.Year, 12, 31);
    public bool IsCurrent { get; set; }
    public bool IsClosed { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

public sealed record LeaveDayTypeDto(
    Guid Id,
    string Name,
    string Code,
    bool IsHalfDay,
    string? Session,
    decimal DayValue,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveDayTypeRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsHalfDay { get; set; }
    public string? Session { get; set; }
    public decimal DayValue { get; set; } = 1m;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

public sealed record LeaveReasonDto(
    Guid Id,
    string Name,
    string Code,
    bool RequiresDetails,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveReasonRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool RequiresDetails { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

public sealed record LeaveSupportingDocumentDto(
    Guid Id,
    Guid? LeaveApplicationId,
    string EmployeeNo,
    string EmployeeName,
    string LeaveTypeName,
    string DocumentName,
    string DocumentPath,
    long FileSizeBytes,
    string? Notes,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveSupportingDocumentRequest : OrganizationScopedRequest
{
    public Guid? LeaveApplicationId { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentPath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string? Notes { get; set; }
}

public sealed record LeaveApprovalLevelDto(
    Guid Id,
    Guid LeavePolicyId,
    string LeavePolicyName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    int LevelNumber,
    string ApproverRole,
    bool IsMandatory,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveApprovalLevelRequest : OrganizationScopedRequest
{
    public Guid LeavePolicyId { get; set; }
    public int LevelNumber { get; set; } = 1;
    public string ApproverRole { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

public sealed class LeaveDecisionRequest : OrganizationScopedRequest
{
    public string? Remarks { get; set; }
}

public sealed record LeaveBalanceAdjustmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    int LeaveYear,
    string AdjustmentType,
    decimal Days,
    decimal PreviousBalance,
    decimal NewBalance,
    string Reason,
    DateTime AdjustmentDate,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveBalanceAdjustmentRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public string AdjustmentType { get; set; } = LeaveAdjustmentTypeValues.Add;
    public decimal Days { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime AdjustmentDate { get; set; } = DateTime.UtcNow.Date;
}

public sealed record LeaveManualCorrectionDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNo,
    string EmployeeName,
    string? DepartmentName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    int LeaveYear,
    decimal PreviousBalance,
    decimal CorrectedBalance,
    decimal AdjustmentDays,
    string Reason,
    DateTime CorrectionDate,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveManualCorrectionRequest : OrganizationScopedRequest
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public decimal CorrectedBalance { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CorrectionDate { get; set; } = DateTime.UtcNow.Date;
}

public sealed record LeaveAdjustmentReasonDto(
    Guid Id,
    string Name,
    string Code,
    string AdjustmentType,
    bool RequiresDetails,
    bool IsActive,
    string? Description,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class LeaveAdjustmentReasonRequest : OrganizationScopedRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string AdjustmentType { get; set; } = LeaveAdjustmentTypeValues.Both;
    public bool RequiresDetails { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}
