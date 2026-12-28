namespace MultiTERP.Application.HRM.DTOs;

/// <summary>
/// Common organization scope (branch, department, section) carried by every
/// HRM create/update request. Values are optional: when omitted the domain
/// snapshot is filled from the linked employee or parent record.
/// </summary>
public abstract class OrganizationScopedRequest
{
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
}

/// <summary>
/// Common organization scope returned on HRM DTOs so pages can display/select
/// the branch, department and section stored with each record.
/// </summary>
public abstract record OrganizationScopedDto
{
    public Guid? BranchId { get; init; }
    public Guid? DepartmentId { get; init; }
    public Guid? SectionId { get; init; }
}
