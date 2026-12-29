namespace MultiTERP.Domain.Common;

/// <summary>
/// Implemented by HRM records that keep a snapshot of the branch, department
/// and section they belong to. Snapshots are populated automatically on save
/// (from the linked employee where available) so every inserted row carries
/// organizational scope data.
/// </summary>
public interface IOrganizationScoped
{
    Guid? BranchId { get; set; }
    Guid? DepartmentId { get; set; }
    Guid? SectionId { get; set; }
}

/// <summary>
/// Marks organization-scoped records that may intentionally be stored as
/// global (all branches/departments/sections). When the request explicitly
/// clears a scope value, the DbContext must not repopulate it from the linked
/// employee or parent snapshot during save.
/// </summary>
public interface IAllowGlobalOrganizationScope : IOrganizationScoped
{
    bool PreserveEmptyOrganizationScope { get; set; }
}
