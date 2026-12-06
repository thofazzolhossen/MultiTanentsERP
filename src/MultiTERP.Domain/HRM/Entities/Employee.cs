using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public sealed class Employee : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string EmployeeNo { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Designation { get; set; }

    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public DateTime JoinedOn { get; set; } = DateTime.UtcNow.Date;
    public decimal? MonthlySalary { get; set; }
    public bool IsActive { get; set; } = true;
}
