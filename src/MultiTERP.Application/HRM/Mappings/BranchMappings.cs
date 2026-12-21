using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class BranchMappings
{
    public static BranchDto ToDto(this Branch branch) =>
        new(
            branch.Id,
            branch.Name,
            branch.Code,
            branch.ContactPerson,
            branch.Email,
            branch.Phone,
            branch.AddressLine1,
            branch.AddressLine2,
            branch.City,
            branch.State,
            branch.PostalCode,
            branch.Country,
            branch.IsHeadOffice,
            branch.IsActive,
            branch.CreationTime,
            branch.LastModificationTime);

    public static void Apply(this Branch branch, BranchRequest request)
    {
        branch.Name = request.Name.Trim();
        branch.Code = request.Code.Trim().ToUpperInvariant();
        branch.ContactPerson = Clean(request.ContactPerson);
        branch.Email = Clean(request.Email);
        branch.Phone = Clean(request.Phone);
        branch.AddressLine1 = Clean(request.AddressLine1);
        branch.AddressLine2 = Clean(request.AddressLine2);
        branch.City = Clean(request.City);
        branch.State = Clean(request.State);
        branch.PostalCode = Clean(request.PostalCode);
        branch.Country = Clean(request.Country);
        branch.IsHeadOffice = request.IsHeadOffice;
        branch.IsActive = request.IsActive;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
