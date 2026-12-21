using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class CompanySetupMappings
{
    public static CompanySetupDto ToDto(this CompanySetup company) =>
        new(
            company.Id,
            company.CompanyName,
            company.LegalName,
            company.CompanyCode,
            company.Email,
            company.Phone,
            company.Website,
            company.AddressLine1,
            company.AddressLine2,
            company.City,
            company.State,
            company.PostalCode,
            company.Country,
            company.TaxIdentifier,
            company.CurrencyCode,
            company.IsActive,
            company.CreationTime,
            company.LastModificationTime);

    public static CompanySetupRequest ToRequest(this CompanySetup company) =>
        new()
        {
            CompanyName = company.CompanyName,
            LegalName = company.LegalName,
            CompanyCode = company.CompanyCode,
            Email = company.Email,
            Phone = company.Phone,
            Website = company.Website,
            AddressLine1 = company.AddressLine1,
            AddressLine2 = company.AddressLine2,
            City = company.City,
            State = company.State,
            PostalCode = company.PostalCode,
            Country = company.Country,
            TaxIdentifier = company.TaxIdentifier,
            CurrencyCode = company.CurrencyCode,
            IsActive = company.IsActive
        };

    public static void Apply(this CompanySetup company, CompanySetupRequest request)
    {
        company.CompanyName = request.CompanyName.Trim();
        company.LegalName = Clean(request.LegalName);
        company.CompanyCode = Clean(request.CompanyCode)?.ToUpperInvariant();
        company.Email = Clean(request.Email);
        company.Phone = Clean(request.Phone);
        company.Website = Clean(request.Website);
        company.AddressLine1 = Clean(request.AddressLine1);
        company.AddressLine2 = Clean(request.AddressLine2);
        company.City = Clean(request.City);
        company.State = Clean(request.State);
        company.PostalCode = Clean(request.PostalCode);
        company.Country = Clean(request.Country);
        company.TaxIdentifier = Clean(request.TaxIdentifier);
        company.CurrencyCode = Clean(request.CurrencyCode)?.ToUpperInvariant();
        company.IsActive = request.IsActive;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
