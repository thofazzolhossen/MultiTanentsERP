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
