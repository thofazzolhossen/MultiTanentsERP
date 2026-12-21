namespace MultiTERP.Application.HRM.DTOs;

public sealed record CompanySetupDto(
    Guid Id,
    string CompanyName,
    string? LegalName,
    string? CompanyCode,
    string? Email,
    string? Phone,
    string? Website,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? State,
    string? PostalCode,
    string? Country,
    string? TaxIdentifier,
    string? CurrencyCode,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastModificationTime);

public sealed class CompanySetupRequest
{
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
