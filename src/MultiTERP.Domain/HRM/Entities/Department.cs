using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public sealed class Department : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<Section> Sections { get; set; } = new List<Section>();
}
