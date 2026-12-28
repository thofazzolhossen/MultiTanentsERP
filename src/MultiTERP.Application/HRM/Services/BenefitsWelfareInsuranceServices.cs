using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class BenefitsWelfareNumbering
{
    public static async Task<string> NextAsync(
        IQueryable<string> existingNumbers,
        string prefix,
        CancellationToken cancellationToken)
    {
        var numbers = await existingNumbers
            .Where(x => x.StartsWith(prefix))
            .ToListAsync(cancellationToken);
        var max = 0;
        foreach (var number in numbers)
        {
            if (number.Length > prefix.Length &&
                int.TryParse(number[prefix.Length..], out var parsed) &&
                parsed > max)
            {
                max = parsed;
            }
        }

        return $"{prefix}{max + 1:0000}";
    }
}

internal static class InsuranceQueries
{
    public static IQueryable<EmployeeInsuranceEnrollment> Enrollments(IApplicationDbContext db) =>
        db.EmployeeInsuranceEnrollments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.InsurancePolicySetup);

    public static IQueryable<InsuranceClaim> Claims(IApplicationDbContext db) =>
        db.InsuranceClaims
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.EmployeeInsuranceEnrollment)
            .Include(x => x.InsurancePolicySetup);
}

public sealed class InsurancePolicySetupService : IInsurancePolicySetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public InsurancePolicySetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<InsurancePolicySetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.InsurancePolicySetups
            .AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<InsurancePolicySetupDto> CreateAsync(
        InsurancePolicySetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.InsurancePolicySetups.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("An insurance policy with this name or code already exists.");
        }

        var entity = new InsurancePolicySetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            PolicyType = PayrollOptionValues.CanonicalOr(
                request.PolicyType, BenefitsWelfareOptionValues.InsurancePolicyTypes, "Health Insurance"),
            ProviderName = request.ProviderName.Trim(),
            CoverageAmount = PayrollCalculator.Round2(request.CoverageAmount),
            AnnualPremium = PayrollCalculator.Round2(request.AnnualPremium),
            EmployeeContribution = PayrollCalculator.Round2(request.EmployeeContribution),
            EmployerContribution = PayrollCalculator.Round2(request.EmployerContribution),
            ClaimLimit = PayrollCalculator.Round2(request.ClaimLimit),
            EligibilityMonths = request.EligibilityMonths,
            EffectiveFrom = request.EffectiveFrom.Date,
            EffectiveTo = request.EffectiveTo?.Date,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.InsurancePolicySetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        InsurancePolicySetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.InsurancePolicySetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(InsurancePolicySetup), id);
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.InsurancePolicySetups.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code),
                cancellationToken))
        {
            throw new ValidationAppException("An insurance policy with this name or code already exists.");
        }

        entity.Name = name;
        entity.Code = code;
        entity.PolicyType = PayrollOptionValues.CanonicalOr(
            request.PolicyType, BenefitsWelfareOptionValues.InsurancePolicyTypes, "Health Insurance");
        entity.ProviderName = request.ProviderName.Trim();
        entity.CoverageAmount = PayrollCalculator.Round2(request.CoverageAmount);
        entity.AnnualPremium = PayrollCalculator.Round2(request.AnnualPremium);
        entity.EmployeeContribution = PayrollCalculator.Round2(request.EmployeeContribution);
        entity.EmployerContribution = PayrollCalculator.Round2(request.EmployerContribution);
        entity.ClaimLimit = PayrollCalculator.Round2(request.ClaimLimit);
        entity.EligibilityMonths = request.EligibilityMonths;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.EffectiveTo = request.EffectiveTo?.Date;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.InsurancePolicySetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(InsurancePolicySetup), id);
        if (await _db.EmployeeInsuranceEnrollments.AnyAsync(x => x.InsurancePolicySetupId == id, cancellationToken) ||
            await _db.InsuranceClaims.AnyAsync(x => x.InsurancePolicySetupId == id, cancellationToken))
        {
            throw new ValidationAppException("This insurance policy is used by enrollments or claims and cannot be deleted.");
        }

        _db.InsurancePolicySetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EmployeeInsuranceEnrollmentService : IEmployeeInsuranceEnrollmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeInsuranceEnrollmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeInsuranceEnrollmentDto>> GetAllAsync(
        Guid? branchId,
        Guid? policyId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = InsuranceQueries.Enrollments(_db).AsQueryable();

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(policyId) is Guid policy)
        {
            query = query.Where(x => x.InsurancePolicySetupId == policy);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.InsuranceEnrollmentStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.EnrollmentNo.Contains(term) ||
                x.Employee!.EmployeeNo.Contains(term) ||
                x.Employee.FirstName.Contains(term) ||
                x.Employee.LastName.Contains(term) ||
                (x.InsurancePolicySetup != null && x.InsurancePolicySetup.Name.Contains(term)));
        }

        var rows = await query
            .OrderBy(x => x.EnrollmentNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeInsuranceEnrollmentDto> CreateAsync(
        EmployeeInsuranceEnrollmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var policy = await GetPolicyAsync(request.InsurancePolicySetupId, cancellationToken);

        var enrollmentNo = await ResolveEnrollmentNoAsync(request.EnrollmentNo, null, cancellationToken);
        await EnsureNoOpenEnrollmentAsync(employee.Id, policy.Id, null, cancellationToken);

        var entity = new EmployeeInsuranceEnrollment
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EnrollmentNo = enrollmentNo,
            EmployeeId = employee.Id,
            BranchId = branchId,
            InsurancePolicySetupId = policy.Id,
            EnrollmentDate = request.EnrollmentDate.Date,
            EffectiveFrom = request.EffectiveFrom.Date,
            EffectiveTo = request.EffectiveTo?.Date,
            CoverageAmount = PayrollCalculator.Round2(request.CoverageAmount),
            EmployeeContribution = PayrollCalculator.Round2(request.EmployeeContribution),
            EmployerContribution = PayrollCalculator.Round2(request.EmployerContribution),
            NomineeName = PayrollText.Clean(request.NomineeName, 120),
            NomineeRelation = PayrollText.Clean(request.NomineeRelation, 60),
            Status = "Pending",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.EmployeeInsuranceEnrollments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeInsuranceEnrollmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeInsuranceEnrollments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeInsuranceEnrollment), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending insurance enrollments can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var policy = await GetPolicyAsync(request.InsurancePolicySetupId, cancellationToken);

        var enrollmentNo = await ResolveEnrollmentNoAsync(request.EnrollmentNo, entity.EnrollmentNo, cancellationToken);
        await EnsureNoOpenEnrollmentAsync(employee.Id, policy.Id, id, cancellationToken);

        entity.EnrollmentNo = enrollmentNo;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.InsurancePolicySetupId = policy.Id;
        entity.EnrollmentDate = request.EnrollmentDate.Date;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.EffectiveTo = request.EffectiveTo?.Date;
        entity.CoverageAmount = PayrollCalculator.Round2(request.CoverageAmount);
        entity.EmployeeContribution = PayrollCalculator.Round2(request.EmployeeContribution);
        entity.EmployerContribution = PayrollCalculator.Round2(request.EmployerContribution);
        entity.NomineeName = PayrollText.Clean(request.NomineeName, 120);
        entity.NomineeRelation = PayrollText.Clean(request.NomineeRelation, 60);
        entity.Remarks = PayrollText.Clean(request.Remarks);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeInsuranceEnrollments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeInsuranceEnrollment), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending insurance enrollments can be deleted.");
        }

        _db.EmployeeInsuranceEnrollments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<EmployeeInsuranceEnrollmentDto> ApproveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeInsuranceEnrollments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeInsuranceEnrollment), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending insurance enrollments can be approved.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Active";
        entity.ApprovedAt = now;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task<EmployeeInsuranceEnrollmentDto> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeInsuranceEnrollments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeInsuranceEnrollment), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(entity.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending or active insurance enrollments can be cancelled.");
        }

        entity.Status = "Cancelled";
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    private async Task<InsurancePolicySetup> GetPolicyAsync(Guid? policyId, CancellationToken cancellationToken)
    {
        var id = PayrollRequestValues.OptionalId(policyId)
            ?? throw new ValidationAppException("Select an insurance policy.");
        return await _db.InsurancePolicySetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new ValidationAppException("The selected insurance policy no longer exists.");
    }

    private async Task<string> ResolveEnrollmentNoAsync(
        string? requestedNo,
        string? currentNo,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedNo))
        {
            var enrollmentNo = requestedNo.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(currentNo) &&
                string.Equals(enrollmentNo, currentNo, StringComparison.OrdinalIgnoreCase))
            {
                return currentNo;
            }

            if (await _db.EmployeeInsuranceEnrollments.AnyAsync(x => x.EnrollmentNo == enrollmentNo, cancellationToken))
            {
                throw new ValidationAppException("An insurance enrollment with this number already exists.");
            }

            return enrollmentNo;
        }

        if (!string.IsNullOrWhiteSpace(currentNo))
        {
            return currentNo;
        }

        var prefix = $"ENR-{_clock.UtcNow.Year}-";
        return await BenefitsWelfareNumbering.NextAsync(
            _db.EmployeeInsuranceEnrollments.Select(x => x.EnrollmentNo),
            prefix,
            cancellationToken);
    }

    private async Task EnsureNoOpenEnrollmentAsync(
        Guid employeeId,
        Guid policyId,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (await _db.EmployeeInsuranceEnrollments.AnyAsync(
                x => x.Id != excludeId &&
                     x.EmployeeId == employeeId &&
                     x.InsurancePolicySetupId == policyId &&
                     x.Status != "Cancelled",
                cancellationToken))
        {
            throw new ValidationAppException("This employee already has an open enrollment for the selected insurance policy.");
        }
    }

    private Task<EmployeeInsuranceEnrollment> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        InsuranceQueries.Enrollments(_db).FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class InsuranceClaimService : IInsuranceClaimService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public InsuranceClaimService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<InsuranceClaimDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        Guid? employeeId,
        string? claimType,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = InsuranceQueries.Claims(_db).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.InsuranceClaimStatuses, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        if (!string.IsNullOrWhiteSpace(claimType) &&
            PayrollOptionValues.TryCanonicalize(claimType, BenefitsWelfareOptionValues.InsuranceClaimTypes, out var canonicalType))
        {
            query = query.Where(x => x.ClaimType == canonicalType);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.ClaimNo.Contains(term) ||
                x.ProviderName.Contains(term) ||
                x.Diagnosis.Contains(term) ||
                x.Employee!.EmployeeNo.Contains(term) ||
                x.Employee.FirstName.Contains(term) ||
                x.Employee.LastName.Contains(term));
        }

        var rows = await query
            .OrderByDescending(x => x.ClaimDate)
            .ThenBy(x => x.ClaimNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<InsuranceClaimDto> CreateAsync(
        InsuranceClaimRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var (enrollment, policyId) = await ResolveEnrollmentAndPolicyAsync(employee.Id, request, cancellationToken);
        var claimNo = await ResolveClaimNoAsync(request.ClaimNo, null, cancellationToken);

        var entity = new InsuranceClaim
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            ClaimNo = claimNo,
            EmployeeId = employee.Id,
            BranchId = branchId,
            EmployeeInsuranceEnrollmentId = enrollment?.Id,
            InsurancePolicySetupId = policyId,
            ClaimDate = request.ClaimDate.Date,
            IncidentDate = request.IncidentDate.Date,
            ClaimType = PayrollOptionValues.CanonicalOr(
                request.ClaimType, BenefitsWelfareOptionValues.InsuranceClaimTypes, "Hospitalization"),
            ProviderName = request.ProviderName.Trim(),
            Diagnosis = request.Diagnosis.Trim(),
            ClaimAmount = PayrollCalculator.Round2(request.ClaimAmount),
            ApprovedAmount = 0m,
            Status = "Pending",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.InsuranceClaims.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        InsuranceClaimRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.InsuranceClaims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(InsuranceClaim), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending insurance claims can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var (enrollment, policyId) = await ResolveEnrollmentAndPolicyAsync(employee.Id, request, cancellationToken);
        var claimNo = await ResolveClaimNoAsync(request.ClaimNo, entity.ClaimNo, cancellationToken);

        entity.ClaimNo = claimNo;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.EmployeeInsuranceEnrollmentId = enrollment?.Id;
        entity.InsurancePolicySetupId = policyId;
        entity.ClaimDate = request.ClaimDate.Date;
        entity.IncidentDate = request.IncidentDate.Date;
        entity.ClaimType = PayrollOptionValues.CanonicalOr(
            request.ClaimType, BenefitsWelfareOptionValues.InsuranceClaimTypes, "Hospitalization");
        entity.ProviderName = request.ProviderName.Trim();
        entity.Diagnosis = request.Diagnosis.Trim();
        entity.ClaimAmount = PayrollCalculator.Round2(request.ClaimAmount);
        entity.Remarks = PayrollText.Clean(request.Remarks);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.InsuranceClaims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(InsuranceClaim), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending insurance claims can be deleted.");
        }

        _db.InsuranceClaims.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<InsuranceClaimDto> ApproveAsync(
        Guid id,
        InsuranceClaimDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.InsuranceClaims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(InsuranceClaim), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending insurance claims can be approved.");
        }

        var approvedAmount = PayrollCalculator.Round2(request.ApprovedAmount);
        if (approvedAmount <= 0m || approvedAmount > entity.ClaimAmount)
        {
            throw new ValidationAppException("Approved amount must be greater than zero and cannot exceed the claim amount.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Approved";
        entity.ApprovedAmount = approvedAmount;
        entity.ApprovedAt = now;
        entity.ApprovedBy = _currentUser.UserId;
        entity.ApprovalRemarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task<InsuranceClaimDto> RejectAsync(
        Guid id,
        InsuranceClaimDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.InsuranceClaims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(InsuranceClaim), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending insurance claims can be rejected.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Rejected";
        entity.ApprovedAmount = 0m;
        entity.ApprovedAt = now;
        entity.ApprovedBy = _currentUser.UserId;
        entity.ApprovalRemarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task<InsuranceClaimDto> SettleAsync(
        Guid id,
        InsuranceClaimSettlementRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.InsuranceClaims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(InsuranceClaim), id);
        if (!string.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only approved insurance claims can be settled.");
        }

        entity.Status = "Settled";
        entity.SettledAt = _clock.UtcNow;
        entity.SettlementReference = request.ReferenceNo.Trim();
        if (!string.IsNullOrWhiteSpace(request.Remarks))
        {
            entity.Remarks = PayrollText.Clean(request.Remarks);
        }

        entity.ApplyOrganizationScope(request);

        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    private async Task<(EmployeeInsuranceEnrollment? Enrollment, Guid? PolicyId)> ResolveEnrollmentAndPolicyAsync(
        Guid employeeId,
        InsuranceClaimRequest request,
        CancellationToken cancellationToken)
    {
        EmployeeInsuranceEnrollment? enrollment = null;
        var enrollmentId = PayrollRequestValues.OptionalId(request.EmployeeInsuranceEnrollmentId);
        if (enrollmentId.HasValue)
        {
            enrollment = await _db.EmployeeInsuranceEnrollments
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == enrollmentId.Value, cancellationToken)
                ?? throw new ValidationAppException("The selected insurance enrollment no longer exists.");
            if (enrollment.EmployeeId != employeeId)
            {
                throw new ValidationAppException("The selected insurance enrollment belongs to another employee.");
            }

            if (string.Equals(enrollment.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationAppException("Claims cannot be raised against a cancelled insurance enrollment.");
            }
        }

        var policyId = PayrollRequestValues.OptionalId(request.InsurancePolicySetupId)
            ?? enrollment?.InsurancePolicySetupId;
        if (policyId.HasValue)
        {
            if (!await _db.InsurancePolicySetups.AnyAsync(x => x.Id == policyId.Value, cancellationToken))
            {
                throw new ValidationAppException("The selected insurance policy no longer exists.");
            }
        }

        return (enrollment, policyId);
    }

    private async Task<string> ResolveClaimNoAsync(
        string? requestedNo,
        string? currentNo,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedNo))
        {
            var claimNo = requestedNo.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(currentNo) &&
                string.Equals(claimNo, currentNo, StringComparison.OrdinalIgnoreCase))
            {
                return currentNo;
            }

            if (await _db.InsuranceClaims.AnyAsync(x => x.ClaimNo == claimNo, cancellationToken))
            {
                throw new ValidationAppException("An insurance claim with this number already exists.");
            }

            return claimNo;
        }

        if (!string.IsNullOrWhiteSpace(currentNo))
        {
            return currentNo;
        }

        var prefix = $"ICL-{_clock.UtcNow.Year}-";
        return await BenefitsWelfareNumbering.NextAsync(
            _db.InsuranceClaims.Select(x => x.ClaimNo),
            prefix,
            cancellationToken);
    }

    private Task<InsuranceClaim> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        InsuranceQueries.Claims(_db).FirstAsync(x => x.Id == id, cancellationToken);
}
