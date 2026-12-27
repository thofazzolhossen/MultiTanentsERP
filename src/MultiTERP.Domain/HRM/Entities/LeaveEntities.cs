using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

/// <summary>Master definition of a leave category (casual, sick, annual, etc.).</summary>
public sealed partial class LeaveType : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal AnnualEntitlementDays { get; set; } = 12m;
    public bool IsPaid { get; set; } = true;
    public bool RequiresDocument { get; set; }
    public bool AllowsHalfDay { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

/// <summary>Policy that governs entitlement, approval levels, carry forward and encashment for a leave type.</summary>
public sealed partial class LeavePolicy : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }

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

/// <summary>Employee-wise annual leave entitlement allocated for a leave type and year.</summary>
public sealed partial class LeaveEntitlement : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public decimal EntitledDays { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Employee-wise opening leave balance carried into a leave year.</summary>
public sealed partial class LeaveOpeningBalance : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public decimal OpeningDays { get; set; }
    public string? Remarks { get; set; }
}

/// <summary>Employee leave application with optional supporting document and approval workflow state.</summary>
public sealed partial class LeaveApplication : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public Guid? LeavePolicyId { get; set; }
    public LeavePolicy? LeavePolicy { get; set; }

    public DateTime FromDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime ToDate { get; set; } = DateTime.UtcNow.Date;
    public bool IsHalfDay { get; set; }
    public string? HalfDaySession { get; set; }
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? SupportingDocumentName { get; set; }
    public string? SupportingDocumentPath { get; set; }

    public string Status { get; set; } = "Pending";
    public int CurrentApprovalLevel { get; set; }
    public int RequiredApprovalLevels { get; set; } = 1;
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApproverRemarks { get; set; }

    public ICollection<LeaveApproval> Approvals { get; set; } = new List<LeaveApproval>();
}

/// <summary>Audit trail entry for one level of leave application approval.</summary>
public sealed partial class LeaveApproval : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid LeaveApplicationId { get; set; }
    public LeaveApplication? LeaveApplication { get; set; }
    public int Level { get; set; }
    public Guid? ApproverUserId { get; set; }
    public string Decision { get; set; } = "Approved";
    public string? Remarks { get; set; }
    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Manual leave balance adjustment with auditable before/after balance.</summary>
public sealed partial class LeaveAdjustment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public decimal AdjustmentDays { get; set; }
    public decimal PreviousBalance { get; set; }
    public decimal NewBalance { get; set; }
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Standalone carry-forward rule configured for a leave type.</summary>
public sealed partial class LeaveCarryForwardRule : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public decimal MaxCarryForwardDays { get; set; }
    public int ExpiryMonths { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Standalone leave encashment rule configured for a leave type.</summary>
public sealed partial class LeaveEncashmentRule : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public decimal MaxEncashmentDays { get; set; }
    public decimal MinimumBalanceAfterEncashment { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Leave year configuration used for opening balances, applications and reporting.</summary>
public sealed partial class LeaveYearSetting : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public int Year { get; set; } = DateTime.UtcNow.Year;
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; } = new(DateTime.UtcNow.Year, 1, 1);
    public DateTime EndDate { get; set; } = new(DateTime.UtcNow.Year, 12, 31);
    public bool IsCurrent { get; set; }
    public bool IsClosed { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Half-day or full-day option available while applying for leave.</summary>
public sealed partial class LeaveDayType : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsHalfDay { get; set; }
    public string? Session { get; set; }
    public decimal DayValue { get; set; } = 1m;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Reusable leave reason master data.</summary>
public sealed partial class LeaveReason : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool RequiresDetails { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Supporting document uploaded against a leave application or kept in the document library.</summary>
public sealed partial class LeaveSupportingDocument : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid? LeaveApplicationId { get; set; }
    public LeaveApplication? LeaveApplication { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentPath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string? Notes { get; set; }
}

/// <summary>One configured approval level for a leave policy.</summary>
public sealed partial class LeaveApprovalLevel : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid LeavePolicyId { get; set; }
    public LeavePolicy? LeavePolicy { get; set; }
    public int LevelNumber { get; set; } = 1;
    public string ApproverRole { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}

/// <summary>Standalone add or deduct leave balance transaction with before/after balance.</summary>
public sealed partial class LeaveBalanceAdjustment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public string AdjustmentType { get; set; } = "Add";
    public decimal Days { get; set; }
    public decimal PreviousBalance { get; set; }
    public decimal NewBalance { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime AdjustmentDate { get; set; } = DateTime.UtcNow.Date;
}

/// <summary>Manual correction that sets an employee's leave balance to a corrected value.</summary>
public sealed partial class LeaveManualCorrection : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public int LeaveYear { get; set; } = DateTime.UtcNow.Year;
    public decimal PreviousBalance { get; set; }
    public decimal CorrectedBalance { get; set; }
    public decimal AdjustmentDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CorrectionDate { get; set; } = DateTime.UtcNow.Date;
}

/// <summary>Reusable reason master for leave balance adjustments and corrections.</summary>
public sealed partial class LeaveAdjustmentReason : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string AdjustmentType { get; set; } = "Both";
    public bool RequiresDetails { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}
