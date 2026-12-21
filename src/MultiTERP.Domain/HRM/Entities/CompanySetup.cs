using MultiTERP.Domain.Common;

namespace MultiTERP.Domain.HRM.Entities;

public sealed class CompanySetup : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string CompanyName { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? CompanyCode { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Website { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? TaxIdentifier { get; set; }
    public string? CurrencyCode { get; set; } = "USD";
    public bool IsActive { get; set; } = true;
}
