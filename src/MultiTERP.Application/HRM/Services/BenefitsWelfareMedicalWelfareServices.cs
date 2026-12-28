using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class MedicalClaimQueries
{
    public static IQueryable<MedicalClaimEntry> Claims(IApplicationDbContext db) =>
        db.MedicalClaimEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.MedicalBenefitSetup);

    public static async Task<IReadOnlyList<MedicalClaimEntryDto>> GetAllAsync(
        IApplicationDbContext db,
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken)
    {
        var query = Claims(db).AsQueryable();

        if (claimYear is > 0)
        {
            query = query.Where(x => x.ClaimDate.Year == claimYear.Value);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        if (PayrollRequestValues.OptionalId(benefitId) is Guid benefit)
        {
            query = query.Where(x => x.MedicalBenefitSetupId == benefit);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.MedicalClaimStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderByDescending(x => x.ClaimDate)
            .ThenBy(x => x.ClaimNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public static Task<MedicalClaimEntry> LoadAsync(
        IApplicationDbContext db,
        Guid id,
        CancellationToken cancellationToken) =>
        Claims(db).FirstAsync(x => x.Id == id, cancellationToken);
}

internal static class WelfareRequestQueries
{
    public static IQueryable<EmployeeWelfareRequest> Requests(IApplicationDbContext db) =>
        db.EmployeeWelfareRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.WelfareFundSetup);

    public static async Task<IReadOnlyList<EmployeeWelfareRequestDto>> GetAllAsync(
        IApplicationDbContext db,
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken)
    {
        var query = Requests(db).AsQueryable();

        if (year is > 0)
        {
            query = query.Where(x => x.RequestDate.Year == year.Value);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        if (PayrollRequestValues.OptionalId(fundId) is Guid fund)
        {
            query = query.Where(x => x.WelfareFundSetupId == fund);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.WelfareRequestStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderByDescending(x => x.RequestDate)
            .ThenBy(x => x.RequestNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public static Task<EmployeeWelfareRequest> LoadAsync(
        IApplicationDbContext db,
        Guid id,
        CancellationToken cancellationToken) =>
        Requests(db).FirstAsync(x => x.Id == id, cancellationToken);
}

// ---------- 7.1 Medical Benefit Setup ----------

public sealed class MedicalBenefitSetupService : IMedicalBenefitSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public MedicalBenefitSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<MedicalBenefitSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.MedicalBenefitSetups
            .AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<MedicalBenefitSetupDto> CreateAsync(
        MedicalBenefitSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.MedicalBenefitSetups.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A medical benefit with this name or code already exists.");
        }

        var entity = new MedicalBenefitSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            BenefitType = PayrollOptionValues.CanonicalOr(
                request.BenefitType, BenefitsWelfareOptionValues.MedicalBenefitTypes, "Outpatient"),
            AnnualLimit = PayrollCalculator.Round2(request.AnnualLimit),
            PerVisitLimit = PayrollCalculator.Round2(request.PerVisitLimit),
            CoveragePercent = PayrollCalculator.Round2(request.CoveragePercent),
            EligibilityMonths = request.EligibilityMonths,
            EffectiveFrom = request.EffectiveFrom.Date,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.MedicalBenefitSetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        MedicalBenefitSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.MedicalBenefitSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalBenefitSetup), id);
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.MedicalBenefitSetups.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code),
                cancellationToken))
        {
            throw new ValidationAppException("A medical benefit with this name or code already exists.");
        }

        entity.Name = name;
        entity.Code = code;
        entity.BenefitType = PayrollOptionValues.CanonicalOr(
            request.BenefitType, BenefitsWelfareOptionValues.MedicalBenefitTypes, "Outpatient");
        entity.AnnualLimit = PayrollCalculator.Round2(request.AnnualLimit);
        entity.PerVisitLimit = PayrollCalculator.Round2(request.PerVisitLimit);
        entity.CoveragePercent = PayrollCalculator.Round2(request.CoveragePercent);
        entity.EligibilityMonths = request.EligibilityMonths;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.MedicalBenefitSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalBenefitSetup), id);
        if (await _db.MedicalClaimEntries.AnyAsync(x => x.MedicalBenefitSetupId == id, cancellationToken))
        {
            throw new ValidationAppException("This medical benefit is used by medical claims and cannot be deleted.");
        }

        _db.MedicalBenefitSetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

// ---------- 7.2 Medical Claim Entry ----------

public sealed class MedicalClaimEntryService : IMedicalClaimEntryService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public MedicalClaimEntryService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<MedicalClaimEntryDto>> GetAllAsync(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken = default) =>
        MedicalClaimQueries.GetAllAsync(_db, claimYear, branchId, employeeId, benefitId, status, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<MedicalClaimEntryDto> CreateAsync(
        MedicalClaimEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var benefit = await ResolveBenefitAsync(request.MedicalBenefitSetupId, cancellationToken);
        var claimAmount = PayrollCalculator.Round2(request.ClaimAmount);
        await EnsureWithinBenefitLimitsAsync(employee.Id, benefit, claimAmount, request.ClaimDate, null, cancellationToken);
        var claimNo = await ResolveClaimNoAsync(request.ClaimNo, null, cancellationToken);

        var entity = new MedicalClaimEntry
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            ClaimNo = claimNo,
            EmployeeId = employee.Id,
            BranchId = branchId,
            MedicalBenefitSetupId = benefit?.Id,
            ClaimDate = request.ClaimDate.Date,
            TreatmentDate = request.TreatmentDate.Date,
            ClaimType = PayrollOptionValues.CanonicalOr(
                request.ClaimType, BenefitsWelfareOptionValues.MedicalBenefitTypes, "Outpatient"),
            ProviderName = request.ProviderName.Trim(),
            Diagnosis = request.Diagnosis.Trim(),
            PatientName = PayrollText.Clean(request.PatientName, 120) ?? PayrollText.EmployeeName(employee),
            ClaimAmount = claimAmount,
            ApprovedAmount = 0m,
            Status = "Pending",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.MedicalClaimEntries.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await MedicalClaimQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        MedicalClaimEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.MedicalClaimEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalClaimEntry), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending medical claims can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var benefit = await ResolveBenefitAsync(request.MedicalBenefitSetupId, cancellationToken);
        var claimAmount = PayrollCalculator.Round2(request.ClaimAmount);
        await EnsureWithinBenefitLimitsAsync(employee.Id, benefit, claimAmount, request.ClaimDate, id, cancellationToken);
        var claimNo = await ResolveClaimNoAsync(request.ClaimNo, entity.ClaimNo, cancellationToken);

        entity.ClaimNo = claimNo;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.MedicalBenefitSetupId = benefit?.Id;
        entity.ClaimDate = request.ClaimDate.Date;
        entity.TreatmentDate = request.TreatmentDate.Date;
        entity.ClaimType = PayrollOptionValues.CanonicalOr(
            request.ClaimType, BenefitsWelfareOptionValues.MedicalBenefitTypes, "Outpatient");
        entity.ProviderName = request.ProviderName.Trim();
        entity.Diagnosis = request.Diagnosis.Trim();
        entity.PatientName = PayrollText.Clean(request.PatientName, 120) ?? PayrollText.EmployeeName(employee);
        entity.ClaimAmount = claimAmount;
        entity.Remarks = PayrollText.Clean(request.Remarks);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.MedicalClaimEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalClaimEntry), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending medical claims can be deleted.");
        }

        _db.MedicalClaimEntries.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<MedicalBenefitSetup?> ResolveBenefitAsync(
        Guid? benefitId,
        CancellationToken cancellationToken)
    {
        var id = PayrollRequestValues.OptionalId(benefitId);
        if (!id.HasValue)
        {
            return null;
        }

        return await _db.MedicalBenefitSetups.FirstOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
            ?? throw new ValidationAppException("The selected medical benefit no longer exists.");
    }

    private async Task EnsureWithinBenefitLimitsAsync(
        Guid employeeId,
        MedicalBenefitSetup? benefit,
        decimal claimAmount,
        DateTime claimDate,
        Guid? excludeClaimId,
        CancellationToken cancellationToken)
    {
        if (benefit is null)
        {
            return;
        }

        if (benefit.PerVisitLimit > 0m && claimAmount > benefit.PerVisitLimit)
        {
            throw new ValidationAppException(
                $"Claim amount cannot exceed the per-visit limit of {benefit.PerVisitLimit:0.00}.");
        }

        if (benefit.AnnualLimit > 0m)
        {
            var year = claimDate.Year;
            var existing = await _db.MedicalClaimEntries
                .Where(x => x.Id != excludeClaimId &&
                            x.EmployeeId == employeeId &&
                            x.MedicalBenefitSetupId == benefit.Id &&
                            x.Status != "Rejected" &&
                            x.ClaimDate.Year == year)
                .Select(x => x.ClaimAmount)
                .ToListAsync(cancellationToken);
            if (existing.Sum() + claimAmount > benefit.AnnualLimit)
            {
                throw new ValidationAppException(
                    $"Claim exceeds the remaining annual limit of {Math.Max(0m, benefit.AnnualLimit - existing.Sum()):0.00}.");
            }
        }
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

            if (await _db.MedicalClaimEntries.AnyAsync(x => x.ClaimNo == claimNo, cancellationToken))
            {
                throw new ValidationAppException("A medical claim with this number already exists.");
            }

            return claimNo;
        }

        if (!string.IsNullOrWhiteSpace(currentNo))
        {
            return currentNo;
        }

        var prefix = $"MCL-{_clock.UtcNow.Year}-";
        return await BenefitsWelfareNumbering.NextAsync(
            _db.MedicalClaimEntries.Select(x => x.ClaimNo),
            prefix,
            cancellationToken);
    }
}

// ---------- 7.3 Medical Claim Approval ----------

public sealed class MedicalClaimApprovalService : IMedicalClaimApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public MedicalClaimApprovalService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<MedicalClaimEntryDto>> GetAllAsync(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken = default) =>
        MedicalClaimQueries.GetAllAsync(_db, claimYear, branchId, employeeId, benefitId, status, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<MedicalClaimEntryDto> ApproveAsync(
        Guid id,
        MedicalClaimDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.MedicalClaimEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalClaimEntry), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending medical claims can be approved.");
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
        return (await MedicalClaimQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }

    public async Task<MedicalClaimEntryDto> RejectAsync(
        Guid id,
        MedicalClaimDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.MedicalClaimEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalClaimEntry), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending medical claims can be rejected.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Rejected";
        entity.ApprovedAmount = 0m;
        entity.ApprovedAt = now;
        entity.ApprovedBy = _currentUser.UserId;
        entity.ApprovalRemarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await MedicalClaimQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }

    public async Task<MedicalClaimEntryDto> MarkPaidAsync(
        Guid id,
        MedicalClaimPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.MedicalClaimEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalClaimEntry), id);
        if (!string.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only approved medical claims can be marked as paid.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Paid";
        entity.PaidAt = now;
        entity.PaymentReference = request.PaymentReference.Trim();
        if (!string.IsNullOrWhiteSpace(request.Remarks))
        {
            entity.Remarks = PayrollText.Clean(request.Remarks);
        }

        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await MedicalClaimQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }
}

// ---------- 8.1 Welfare Fund Setup ----------

public sealed class WelfareFundSetupService : IWelfareFundSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public WelfareFundSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<WelfareFundSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.WelfareFundSetups
            .AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<WelfareFundSetupDto> CreateAsync(
        WelfareFundSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.WelfareFundSetups.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A welfare fund with this name or code already exists.");
        }

        var entity = new WelfareFundSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            FundType = PayrollOptionValues.CanonicalOr(
                request.FundType, BenefitsWelfareOptionValues.WelfareFundTypes, "General Welfare"),
            MonthlyEmployeeContribution = PayrollCalculator.Round2(request.MonthlyEmployeeContribution),
            MonthlyEmployerContribution = PayrollCalculator.Round2(request.MonthlyEmployerContribution),
            OpeningBalance = PayrollCalculator.Round2(request.OpeningBalance),
            MaximumAssistanceAmount = PayrollCalculator.Round2(request.MaximumAssistanceAmount),
            EligibilityMonths = request.EligibilityMonths,
            EffectiveFrom = request.EffectiveFrom.Date,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.WelfareFundSetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        WelfareFundSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.WelfareFundSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(WelfareFundSetup), id);
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.WelfareFundSetups.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code),
                cancellationToken))
        {
            throw new ValidationAppException("A welfare fund with this name or code already exists.");
        }

        entity.Name = name;
        entity.Code = code;
        entity.FundType = PayrollOptionValues.CanonicalOr(
            request.FundType, BenefitsWelfareOptionValues.WelfareFundTypes, "General Welfare");
        entity.MonthlyEmployeeContribution = PayrollCalculator.Round2(request.MonthlyEmployeeContribution);
        entity.MonthlyEmployerContribution = PayrollCalculator.Round2(request.MonthlyEmployerContribution);
        entity.OpeningBalance = PayrollCalculator.Round2(request.OpeningBalance);
        entity.MaximumAssistanceAmount = PayrollCalculator.Round2(request.MaximumAssistanceAmount);
        entity.EligibilityMonths = request.EligibilityMonths;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.WelfareFundSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(WelfareFundSetup), id);
        if (await _db.EmployeeWelfareRequests.AnyAsync(x => x.WelfareFundSetupId == id, cancellationToken))
        {
            throw new ValidationAppException("This welfare fund is used by welfare requests and cannot be deleted.");
        }

        _db.WelfareFundSetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

// ---------- 8.2 Employee Welfare Request ----------

public sealed class EmployeeWelfareRequestService : IEmployeeWelfareRequestService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeWelfareRequestService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<EmployeeWelfareRequestDto>> GetAllAsync(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken = default) =>
        WelfareRequestQueries.GetAllAsync(_db, year, branchId, employeeId, fundId, status, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeWelfareRequestDto> CreateAsync(
        EmployeeWelfareRequestInput input,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, input.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(input.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var fund = await ResolveFundAsync(input.WelfareFundSetupId, cancellationToken);
        var requestedAmount = PayrollCalculator.Round2(input.RequestedAmount);
        EnsureWithinFundLimit(fund, requestedAmount);
        var requestNo = await ResolveRequestNoAsync(input.RequestNo, null, cancellationToken);

        var entity = new EmployeeWelfareRequest
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            RequestNo = requestNo,
            EmployeeId = employee.Id,
            BranchId = branchId,
            WelfareFundSetupId = fund.Id,
            AssistanceType = PayrollOptionValues.CanonicalOr(
                input.AssistanceType, BenefitsWelfareOptionValues.WelfareAssistanceTypes, "Medical Assistance"),
            RequestDate = input.RequestDate.Date,
            RequiredDate = input.RequiredDate?.Date,
            RequestedAmount = requestedAmount,
            ApprovedAmount = 0m,
            Reason = input.Reason.Trim(),
            Status = "Pending",
            Remarks = PayrollText.Clean(input.Remarks),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(input);

        _db.EmployeeWelfareRequests.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await WelfareRequestQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeWelfareRequestInput input,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeWelfareRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeWelfareRequest), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending welfare requests can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, input.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(input.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var fund = await ResolveFundAsync(input.WelfareFundSetupId, cancellationToken);
        var requestedAmount = PayrollCalculator.Round2(input.RequestedAmount);
        EnsureWithinFundLimit(fund, requestedAmount);
        var requestNo = await ResolveRequestNoAsync(input.RequestNo, entity.RequestNo, cancellationToken);

        entity.RequestNo = requestNo;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.WelfareFundSetupId = fund.Id;
        entity.AssistanceType = PayrollOptionValues.CanonicalOr(
            input.AssistanceType, BenefitsWelfareOptionValues.WelfareAssistanceTypes, "Medical Assistance");
        entity.RequestDate = input.RequestDate.Date;
        entity.RequiredDate = input.RequiredDate?.Date;
        entity.RequestedAmount = requestedAmount;
        entity.Reason = input.Reason.Trim();
        entity.Remarks = PayrollText.Clean(input.Remarks);
        entity.ApplyOrganizationScope(input);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeWelfareRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeWelfareRequest), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending welfare requests can be deleted.");
        }

        _db.EmployeeWelfareRequests.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureWithinFundLimit(WelfareFundSetup fund, decimal requestedAmount)
    {
        if (fund.MaximumAssistanceAmount > 0m && requestedAmount > fund.MaximumAssistanceAmount)
        {
            throw new ValidationAppException(
                $"Requested amount cannot exceed the fund maximum assistance of {fund.MaximumAssistanceAmount:0.00}.");
        }
    }

    private async Task<WelfareFundSetup> ResolveFundAsync(Guid? fundId, CancellationToken cancellationToken)
    {
        var id = PayrollRequestValues.OptionalId(fundId)
            ?? throw new ValidationAppException("Select a welfare fund.");
        return await _db.WelfareFundSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new ValidationAppException("The selected welfare fund no longer exists.");
    }

    private async Task<string> ResolveRequestNoAsync(
        string? requestedNo,
        string? currentNo,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedNo))
        {
            var requestNo = requestedNo.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(currentNo) &&
                string.Equals(requestNo, currentNo, StringComparison.OrdinalIgnoreCase))
            {
                return currentNo;
            }

            if (await _db.EmployeeWelfareRequests.AnyAsync(x => x.RequestNo == requestNo, cancellationToken))
            {
                throw new ValidationAppException("A welfare request with this number already exists.");
            }

            return requestNo;
        }

        if (!string.IsNullOrWhiteSpace(currentNo))
        {
            return currentNo;
        }

        var prefix = $"WFR-{_clock.UtcNow.Year}-";
        return await BenefitsWelfareNumbering.NextAsync(
            _db.EmployeeWelfareRequests.Select(x => x.RequestNo),
            prefix,
            cancellationToken);
    }
}

// ---------- 8.3 Welfare Assistance Approval ----------

public sealed class WelfareAssistanceApprovalService : IWelfareAssistanceApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public WelfareAssistanceApprovalService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<EmployeeWelfareRequestDto>> GetAllAsync(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken = default) =>
        WelfareRequestQueries.GetAllAsync(_db, year, branchId, employeeId, fundId, status, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeWelfareRequestDto> ApproveAsync(
        Guid id,
        WelfareRequestDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeWelfareRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeWelfareRequest), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending welfare requests can be approved.");
        }

        var approvedAmount = PayrollCalculator.Round2(request.ApprovedAmount);
        if (approvedAmount <= 0m || approvedAmount > entity.RequestedAmount)
        {
            throw new ValidationAppException("Approved amount must be greater than zero and cannot exceed the requested amount.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Approved";
        entity.ApprovedAmount = approvedAmount;
        entity.ApprovedAt = now;
        entity.ApprovedBy = _currentUser.UserId;
        entity.ApprovalRemarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await WelfareRequestQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }

    public async Task<EmployeeWelfareRequestDto> RejectAsync(
        Guid id,
        WelfareRequestDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeWelfareRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeWelfareRequest), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending welfare requests can be rejected.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Rejected";
        entity.ApprovedAmount = 0m;
        entity.ApprovedAt = now;
        entity.ApprovedBy = _currentUser.UserId;
        entity.ApprovalRemarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await WelfareRequestQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }

    public async Task<EmployeeWelfareRequestDto> DisburseAsync(
        Guid id,
        WelfareRequestDisbursementRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeWelfareRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeWelfareRequest), id);
        if (!string.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only approved welfare requests can be disbursed.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Disbursed";
        entity.DisbursedAt = now;
        entity.DisbursedBy = _currentUser.UserId;
        entity.PaymentMethod = PayrollOptionValues.CanonicalOr(
            request.PaymentMethod, BenefitsWelfareOptionValues.LoanPaymentMethods, "Bank Transfer");
        entity.PaymentReference = request.ReferenceNo.Trim();
        if (!string.IsNullOrWhiteSpace(request.Remarks))
        {
            entity.Remarks = PayrollText.Clean(request.Remarks);
        }

        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await WelfareRequestQueries.LoadAsync(_db, entity.Id, cancellationToken)).ToDto();
    }
}

// ---------- 9.1 / 9.6 / 9.7 / 9.8 Report services ----------

public sealed class EmployeeBenefitSummaryService : IEmployeeBenefitSummaryService
{
    private readonly IApplicationDbContext _db;

    public EmployeeBenefitSummaryService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EmployeeBenefitSummaryDto>> GetAllAsync(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var assignments = await _db.EmployeeBenefitAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .ToListAsync(cancellationToken);

        var enrollments = await _db.EmployeeInsuranceEnrollments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .ToListAsync(cancellationToken);

        var typeFilter = string.IsNullOrWhiteSpace(benefitType) ? null : benefitType.Trim();
        var statusFilter = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        static bool Matches(string type, string itemStatus, string? typeFilter, string? statusFilter) =>
            (typeFilter is null ||
             string.Equals(type, typeFilter, StringComparison.OrdinalIgnoreCase) ||
             (string.Equals(typeFilter, "Other", StringComparison.OrdinalIgnoreCase) && type == "Insurance")) &&
            (statusFilter is null || string.Equals(itemStatus, statusFilter, StringComparison.OrdinalIgnoreCase));

        var items = new List<(
            Employee Employee,
            Guid? BranchId,
            string? BranchName,
            string Type,
            bool Active,
            decimal EmployerContribution,
            decimal EmployeeContribution,
            decimal CoverageAmount)>();

        foreach (var row in assignments)
        {
            var active = string.Equals(row.Status, "Active", StringComparison.OrdinalIgnoreCase);
            var itemStatus = active ? "Active" : "Inactive";
            if (!Matches(row.BenefitType, itemStatus, typeFilter, statusFilter))
            {
                continue;
            }

            items.Add((
                row.Employee!,
                row.BranchId ?? row.Employee?.BranchId,
                row.Branch?.Name ?? row.Employee?.Branch?.Name,
                row.BenefitType,
                active,
                row.EmployerContribution,
                row.EmployeeContribution,
                row.CoverageAmount));
        }

        foreach (var row in enrollments)
        {
            var active = string.Equals(row.Status, "Active", StringComparison.OrdinalIgnoreCase);
            var itemStatus = active ? "Active" : "Inactive";
            if (!Matches("Insurance", itemStatus, typeFilter, statusFilter))
            {
                continue;
            }

            items.Add((
                row.Employee!,
                row.BranchId ?? row.Employee?.BranchId,
                row.Branch?.Name ?? row.Employee?.Branch?.Name,
                "Insurance",
                active,
                row.EmployerContribution,
                row.EmployeeContribution,
                row.CoverageAmount));
        }

        var grouped = items
            .Where(x => x.Employee is not null)
            .Where(x => !PayrollRequestValues.OptionalId(branchId, Guid.Empty).HasValue ||
                        x.BranchId == PayrollRequestValues.OptionalId(branchId, Guid.Empty))
            .Where(x => term is null ||
                        x.Employee.EmployeeNo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        PayrollText.EmployeeName(x.Employee).Contains(term, StringComparison.OrdinalIgnoreCase))
            .GroupBy(x => x.Employee.Id)
            .Select(g =>
            {
                var first = g.First();
                return new EmployeeBenefitSummaryDto(
                    first.Employee.Id,
                    first.Employee.EmployeeNo,
                    PayrollText.EmployeeName(first.Employee),
                    first.Employee.Department?.Name,
                    first.BranchId ?? first.Employee.BranchId,
                    first.BranchName ?? first.Employee.Branch?.Name,
                    g.Count(),
                    g.Count(x => x.Active),
                    string.Join(", ", g.Select(x => x.Type).Distinct().OrderBy(x => x)),
                    g.Sum(x => x.EmployerContribution),
                    g.Sum(x => x.EmployeeContribution),
                    g.Sum(x => x.CoverageAmount));
            })
            .OrderBy(x => x.EmployeeNo)
            .ToList();

        return grouped;
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);
}

public sealed class InsuranceReportService : IInsuranceReportService
{
    private readonly IApplicationDbContext _db;

    public InsuranceReportService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<InsuranceReportRowDto>> GetAllAsync(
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

        var enrollments = await query
            .OrderBy(x => x.EnrollmentNo)
            .ToListAsync(cancellationToken);

        var claims = await _db.InsuranceClaims
            .AsNoTracking()
            .Select(x => new
            {
                x.EmployeeInsuranceEnrollmentId,
                x.ClaimAmount,
                x.ApprovedAmount,
                x.Status
            })
            .ToListAsync(cancellationToken);
        var claimsByEnrollment = claims
            .Where(x => x.EmployeeInsuranceEnrollmentId.HasValue)
            .GroupBy(x => x.EmployeeInsuranceEnrollmentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        return enrollments.Select(x =>
        {
            var enrollmentClaims = claimsByEnrollment.TryGetValue(x.Id, out var list) ? list : [];
            return new InsuranceReportRowDto(
                x.Id,
                x.EnrollmentNo,
                x.EmployeeId,
                x.Employee?.EmployeeNo ?? string.Empty,
                PayrollText.EmployeeName(x.Employee),
                x.Employee?.Department?.Name,
                x.BranchId ?? x.Employee?.BranchId,
                x.Branch?.Name ?? x.Employee?.Branch?.Name,
                x.InsurancePolicySetupId,
                x.InsurancePolicySetup?.Name,
                x.InsurancePolicySetup?.Code,
                x.InsurancePolicySetup?.PolicyType,
                x.InsurancePolicySetup?.ProviderName,
                x.EnrollmentDate,
                x.EffectiveFrom,
                x.EffectiveTo,
                x.CoverageAmount,
                x.EmployeeContribution,
                x.EmployerContribution,
                x.Status,
                enrollmentClaims.Count,
                enrollmentClaims.Sum(c => c.ClaimAmount),
                enrollmentClaims.Sum(c => c.ApprovedAmount),
                enrollmentClaims.Where(c => c.Status == "Settled").Sum(c => c.ApprovedAmount));
        }).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);
}

public sealed class MedicalClaimReportService : IMedicalClaimReportService
{
    private readonly IApplicationDbContext _db;

    public MedicalClaimReportService(IApplicationDbContext db)
    {
        _db = db;
    }

    public Task<IReadOnlyList<MedicalClaimEntryDto>> GetAllAsync(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken = default) =>
        MedicalClaimQueries.GetAllAsync(_db, claimYear, branchId, employeeId, benefitId, status, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);
}

public sealed class WelfareExpenseReportService : IWelfareExpenseReportService
{
    private readonly IApplicationDbContext _db;

    public WelfareExpenseReportService(IApplicationDbContext db)
    {
        _db = db;
    }

    public Task<IReadOnlyList<EmployeeWelfareRequestDto>> GetAllAsync(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken = default) =>
        WelfareRequestQueries.GetAllAsync(_db, year, branchId, employeeId, fundId, status, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);
}
