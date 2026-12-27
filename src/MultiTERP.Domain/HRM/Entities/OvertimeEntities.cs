using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

/// <summary>Employee request for overtime on a specific date.</summary>
public sealed partial class OvertimeRequest : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime OvertimeDate { get; set; } = DateTime.UtcNow.Date;
    public string OvertimeType { get; set; } = "Weekday";
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int RequestedMinutes { get; set; } = 60;
    public string Reason { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApproverRemarks { get; set; }
}

/// <summary>Recorded overtime for one employee on one date, manual or approved from a request.</summary>
public sealed partial class OvertimeEntry : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime OvertimeDate { get; set; } = DateTime.UtcNow.Date;
    public string OvertimeType { get; set; } = "Weekday";
    public int Minutes { get; set; }
    public string Source { get; set; } = "Manual";
    public Guid? RequestId { get; set; }
    public string? Remarks { get; set; }

    public Guid? PolicyId { get; set; }
    public OvertimePolicy? Policy { get; set; }
    public bool IsCalculated { get; set; }
    public int PayableMinutes { get; set; }
    public decimal RateMultiplier { get; set; } = 1m;
    public DateTime? CalculatedAt { get; set; }
}

/// <summary>Auditable adjustment applied to an overtime entry.</summary>
public sealed partial class OvertimeAdjustment : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid OvertimeEntryId { get; set; }
    public OvertimeEntry? OvertimeEntry { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime OvertimeDate { get; set; } = DateTime.UtcNow.Date;
    public int AdjustmentMinutes { get; set; }
    public int PreviousMinutes { get; set; }
    public int NewMinutes { get; set; }
    public string Reason { get; set; } = string.Empty;
}
