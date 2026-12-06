using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.CRM.Entities;

public sealed class Contact : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? JobTitle { get; set; }
}
