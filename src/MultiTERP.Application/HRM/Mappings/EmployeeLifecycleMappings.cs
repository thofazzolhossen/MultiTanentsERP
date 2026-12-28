using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class EmployeeLifecycleMappings
{
    public static string FullName(this Employee employee) =>
        string.Join(" ", new[] { employee.FirstName, employee.MiddleName, employee.LastName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

    public static EmployeeTransferDto ToDto(this EmployeeTransfer entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            entity.Employee?.FullName() ?? string.Empty,
            entity.TransferDate,
            entity.FromBranchId,
            entity.FromBranch?.Name,
            entity.ToBranchId,
            entity.ToBranch?.Name,
            entity.FromDepartmentId,
            entity.FromDepartment?.Name,
            entity.ToDepartmentId,
            entity.ToDepartment?.Name,
            entity.FromSectionId,
            entity.FromSection?.Name,
            entity.ToSectionId,
            entity.ToSection?.Name,
            entity.FromDesignationId,
            entity.FromDesignation?.Name,
            entity.ToDesignationId,
            entity.ToDesignation?.Name,
            entity.Reason,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this EmployeeTransfer entity, EmployeeTransferRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.TransferDate = request.TransferDate.Date;
        entity.FromBranchId = request.FromBranchId;
        entity.ToBranchId = request.ToBranchId;
        entity.FromDepartmentId = request.FromDepartmentId;
        entity.ToDepartmentId = request.ToDepartmentId;
        entity.FromSectionId = request.FromSectionId;
        entity.ToSectionId = request.ToSectionId;
        entity.FromDesignationId = request.FromDesignationId;
        entity.ToDesignationId = request.ToDesignationId;
        entity.Reason = Clean(request.Reason);
        entity.Remarks = Clean(request.Remarks);
    }

    public static EmployeePromotionDto ToDto(this EmployeePromotion entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            entity.Employee?.FullName() ?? string.Empty,
            entity.EffectiveDate,
            entity.FromDesignationId,
            entity.FromDesignation?.Name,
            entity.ToDesignationId,
            entity.ToDesignation?.Name,
            entity.FromJobGradeId,
            entity.FromJobGrade?.Name,
            entity.ToJobGradeId,
            entity.ToJobGrade?.Name,
            entity.PreviousSalary,
            entity.NewSalary,
            entity.Reason,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this EmployeePromotion entity, EmployeePromotionRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.EffectiveDate = request.EffectiveDate.Date;
        entity.FromDesignationId = request.FromDesignationId;
        entity.ToDesignationId = request.ToDesignationId;
        entity.FromJobGradeId = request.FromJobGradeId;
        entity.ToJobGradeId = request.ToJobGradeId;
        entity.PreviousSalary = request.PreviousSalary;
        entity.NewSalary = request.NewSalary;
        entity.Reason = Clean(request.Reason);
        entity.Remarks = Clean(request.Remarks);
    }

    public static EmployeeTerminationDto ToDto(this EmployeeTermination entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            entity.Employee?.FullName() ?? string.Empty,
            entity.TerminationDate,
            entity.TerminationType,
            entity.Reason,
            entity.IsEligibleForRehire,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this EmployeeTermination entity, EmployeeTerminationRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.TerminationDate = request.TerminationDate.Date;
        entity.TerminationType = request.TerminationType.Trim();
        entity.Reason = Clean(request.Reason);
        entity.IsEligibleForRehire = request.IsEligibleForRehire;
        entity.Remarks = Clean(request.Remarks);
    }

    public static EmployeeNomineeDto ToDto(this EmployeeNominee entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            entity.Employee?.FullName() ?? string.Empty,
            entity.Name,
            entity.Relationship,
            entity.DateOfBirth,
            entity.Gender,
            entity.NationalId,
            entity.Phone,
            entity.Email,
            entity.Address,
            entity.SharePercentage,
            entity.IsPrimary,
            entity.PhotoPath,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this EmployeeNominee entity, EmployeeNomineeRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.Name = request.Name.Trim();
        entity.Relationship = request.Relationship.Trim();
        entity.DateOfBirth = request.DateOfBirth?.Date;
        entity.Gender = Clean(request.Gender);
        entity.NationalId = Clean(request.NationalId);
        entity.Phone = Clean(request.Phone);
        entity.Email = Clean(request.Email);
        entity.Address = Clean(request.Address);
        entity.SharePercentage = request.SharePercentage;
        entity.IsPrimary = request.IsPrimary;
        entity.Remarks = Clean(request.Remarks);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
