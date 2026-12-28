using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class BenefitsWelfareGuards
{
    public static async Task EnsureBranchExistsAsync(
        IApplicationDbContext db,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        if (branchId.HasValue &&
            !await db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }
    }

    public static async Task<Employee> GetEmployeeAsync(
        IApplicationDbContext db,
        Guid employeeId,
        CancellationToken cancellationToken) =>
        await db.Employees.FirstOrDefaultAsync(x => x.Id == employeeId, cancellationToken)
        ?? throw new ValidationAppException("The selected employee no longer exists.");

    public static Guid? ResolveBranchId(Guid? requestedBranchId, Employee employee) =>
        PayrollRequestValues.OptionalId(requestedBranchId, employee.BranchId ?? Guid.Empty);
}

internal static class BenefitsWelfareQueries
{
    public static async Task<IReadOnlyList<EmployeeBenefitAssignmentDto>> GetBenefitAssignmentsAsync(
        IApplicationDbContext db,
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken)
    {
        var query = db.EmployeeBenefitAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .AsQueryable();

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (!string.IsNullOrWhiteSpace(benefitType) &&
            PayrollOptionValues.TryCanonicalize(benefitType, BenefitsWelfareOptionValues.BenefitTypes, out var canonicalType))
        {
            query = query.Where(x => x.BenefitType == canonicalType);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.BenefitStatuses, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.BenefitName.Contains(term) ||
                x.BenefitCode.Contains(term) ||
                x.Employee!.EmployeeNo.Contains(term) ||
                x.Employee.FirstName.Contains(term) ||
                x.Employee.LastName.Contains(term));
        }

        var rows = await query
            .OrderBy(x => x.Employee!.EmployeeNo)
            .ThenBy(x => x.BenefitName)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }
}

public sealed class EmployeeBenefitAssignmentService : IEmployeeBenefitAssignmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeBenefitAssignmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<EmployeeBenefitAssignmentDto>> GetAllAsync(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken = default) =>
        BenefitsWelfareQueries.GetBenefitAssignmentsAsync(
            _db, branchId, benefitType, status, search, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeBenefitAssignmentDto> CreateAsync(
        EmployeeBenefitAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var benefitName = request.BenefitName.Trim();
        var benefitCode = request.BenefitCode.Trim().ToUpperInvariant();
        if (await _db.EmployeeBenefitAssignments.AnyAsync(
                x => x.EmployeeId == employee.Id && x.BenefitCode == benefitCode,
                cancellationToken))
        {
            throw new ValidationAppException("This employee already has a benefit with this code.");
        }

        var now = _clock.UtcNow;
        var entity = new EmployeeBenefitAssignment
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = employee.Id,
            BranchId = branchId,
            BenefitName = benefitName,
            BenefitCode = benefitCode,
            BenefitType = PayrollOptionValues.CanonicalOr(
                request.BenefitType, BenefitsWelfareOptionValues.BenefitTypes, "Health Insurance"),
            EnrollmentDate = request.EnrollmentDate.Date,
            EffectiveFrom = request.EffectiveFrom.Date,
            EffectiveTo = request.EffectiveTo?.Date,
            EmployerContribution = PayrollCalculator.Round2(request.EmployerContribution),
            EmployeeContribution = PayrollCalculator.Round2(request.EmployeeContribution),
            CoverageAmount = PayrollCalculator.Round2(request.CoverageAmount),
            Status = PayrollOptionValues.CanonicalOr(
                request.Status, BenefitsWelfareOptionValues.BenefitStatuses, "Active"),
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.EmployeeBenefitAssignments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeBenefitAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeBenefitAssignments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeBenefitAssignment), id);
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var benefitName = request.BenefitName.Trim();
        var benefitCode = request.BenefitCode.Trim().ToUpperInvariant();
        if (await _db.EmployeeBenefitAssignments.AnyAsync(
                x => x.Id != id && x.EmployeeId == employee.Id && x.BenefitCode == benefitCode,
                cancellationToken))
        {
            throw new ValidationAppException("This employee already has a benefit with this code.");
        }

        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.BenefitName = benefitName;
        entity.BenefitCode = benefitCode;
        entity.BenefitType = PayrollOptionValues.CanonicalOr(
            request.BenefitType, BenefitsWelfareOptionValues.BenefitTypes, "Health Insurance");
        entity.EnrollmentDate = request.EnrollmentDate.Date;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.EffectiveTo = request.EffectiveTo?.Date;
        entity.EmployerContribution = PayrollCalculator.Round2(request.EmployerContribution);
        entity.EmployeeContribution = PayrollCalculator.Round2(request.EmployeeContribution);
        entity.CoverageAmount = PayrollCalculator.Round2(request.CoverageAmount);
        entity.Status = PayrollOptionValues.CanonicalOr(
            request.Status, BenefitsWelfareOptionValues.BenefitStatuses, "Active");
        entity.Remarks = PayrollText.Clean(request.Remarks);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeBenefitAssignments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeBenefitAssignment), id);
        _db.EmployeeBenefitAssignments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private Task<EmployeeBenefitAssignment> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.EmployeeBenefitAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class EmployeeBenefitRegisterService : IEmployeeBenefitRegisterService
{
    private readonly IApplicationDbContext _db;

    public EmployeeBenefitRegisterService(IApplicationDbContext db)
    {
        _db = db;
    }

    public Task<IReadOnlyList<EmployeeBenefitAssignmentDto>> GetAllAsync(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken = default) =>
        BenefitsWelfareQueries.GetBenefitAssignmentsAsync(
            _db, branchId, benefitType, status, search, cancellationToken);

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);
}

public sealed class BonusSetupService : IBonusSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public BonusSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<BonusSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.BonusSetups
            .AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<BonusSetupDto> CreateAsync(
        BonusSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.BonusSetups.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A bonus setup with this name or code already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new BonusSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            BonusType = PayrollOptionValues.CanonicalOr(
                request.BonusType, BenefitsWelfareOptionValues.BonusSetupTypes, "Festival Bonus"),
            CalculationType = PayrollOptionValues.CanonicalOr(
                request.CalculationType, BenefitsWelfareOptionValues.CalculationTypes, "Fixed"),
            Amount = PayrollCalculator.Round2(request.Amount),
            Percentage = PayrollCalculator.Round2(request.Percentage),
            PercentageBase = PayrollOptionValues.CanonicalOr(
                request.PercentageBase, BenefitsWelfareOptionValues.BonusBases, "Basic Salary"),
            EligibilityMonths = request.EligibilityMonths,
            IsTaxable = request.IsTaxable,
            EffectiveFrom = request.EffectiveFrom.Date,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.BonusSetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        BonusSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.BonusSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(BonusSetup), id);
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.BonusSetups.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code),
                cancellationToken))
        {
            throw new ValidationAppException("A bonus setup with this name or code already exists.");
        }

        entity.Name = name;
        entity.Code = code;
        entity.BonusType = PayrollOptionValues.CanonicalOr(
            request.BonusType, BenefitsWelfareOptionValues.BonusSetupTypes, "Festival Bonus");
        entity.CalculationType = PayrollOptionValues.CanonicalOr(
            request.CalculationType, BenefitsWelfareOptionValues.CalculationTypes, "Fixed");
        entity.Amount = PayrollCalculator.Round2(request.Amount);
        entity.Percentage = PayrollCalculator.Round2(request.Percentage);
        entity.PercentageBase = PayrollOptionValues.CanonicalOr(
            request.PercentageBase, BenefitsWelfareOptionValues.BonusBases, "Basic Salary");
        entity.EligibilityMonths = request.EligibilityMonths;
        entity.IsTaxable = request.IsTaxable;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.BonusSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(BonusSetup), id);
        if (await _db.FestivalBonusEntries.AnyAsync(x => x.BonusSetupId == id, cancellationToken))
        {
            throw new ValidationAppException("This bonus setup is used by festival bonus entries and cannot be deleted.");
        }

        _db.BonusSetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class ProvidentFundSetupService : IProvidentFundSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ProvidentFundSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProvidentFundSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.ProvidentFundSetups
            .AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<ProvidentFundSetupDto> CreateAsync(
        ProvidentFundSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.ProvidentFundSetups.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A provident fund setup with this name or code already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new ProvidentFundSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            EmployeeContributionPercent = PayrollCalculator.Round2(request.EmployeeContributionPercent),
            EmployerContributionPercent = PayrollCalculator.Round2(request.EmployerContributionPercent),
            ContributionBase = PayrollOptionValues.CanonicalOr(
                request.ContributionBase, BenefitsWelfareOptionValues.ContributionBases, "Basic Salary"),
            InterestRatePercent = PayrollCalculator.Round2(request.InterestRatePercent),
            EligibilityMonths = request.EligibilityMonths,
            EffectiveFrom = request.EffectiveFrom.Date,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.ProvidentFundSetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        ProvidentFundSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.ProvidentFundSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(ProvidentFundSetup), id);
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.ProvidentFundSetups.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code),
                cancellationToken))
        {
            throw new ValidationAppException("A provident fund setup with this name or code already exists.");
        }

        entity.Name = name;
        entity.Code = code;
        entity.EmployeeContributionPercent = PayrollCalculator.Round2(request.EmployeeContributionPercent);
        entity.EmployerContributionPercent = PayrollCalculator.Round2(request.EmployerContributionPercent);
        entity.ContributionBase = PayrollOptionValues.CanonicalOr(
            request.ContributionBase, BenefitsWelfareOptionValues.ContributionBases, "Basic Salary");
        entity.InterestRatePercent = PayrollCalculator.Round2(request.InterestRatePercent);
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
        var entity = await _db.ProvidentFundSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(ProvidentFundSetup), id);
        if (await _db.EmployeePfContributions.AnyAsync(x => x.ProvidentFundSetupId == id, cancellationToken))
        {
            throw new ValidationAppException("This provident fund setup is used by employee contributions and cannot be deleted.");
        }

        _db.ProvidentFundSetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class GratuityPolicySetupService : IGratuityPolicySetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public GratuityPolicySetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<GratuityPolicySetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.GratuityPolicySetups
            .AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<GratuityPolicySetupDto> CreateAsync(
        GratuityPolicySetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.GratuityPolicySetups.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A gratuity policy with this name or code already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new GratuityPolicySetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            GratuityDaysPerYear = PayrollCalculator.Round2(request.GratuityDaysPerYear),
            WorkingDaysPerMonth = PayrollCalculator.Round2(request.WorkingDaysPerMonth),
            EligibilityYears = PayrollCalculator.Round2(request.EligibilityYears),
            MaximumAmount = PayrollCalculator.Round2(request.MaximumAmount),
            CalculationBase = PayrollOptionValues.CanonicalOr(
                request.CalculationBase, BenefitsWelfareOptionValues.GratuityCalculationBases, "Last Drawn Salary"),
            EffectiveFrom = request.EffectiveFrom.Date,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.GratuityPolicySetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        GratuityPolicySetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuityPolicySetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuityPolicySetup), id);
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.GratuityPolicySetups.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code),
                cancellationToken))
        {
            throw new ValidationAppException("A gratuity policy with this name or code already exists.");
        }

        entity.Name = name;
        entity.Code = code;
        entity.GratuityDaysPerYear = PayrollCalculator.Round2(request.GratuityDaysPerYear);
        entity.WorkingDaysPerMonth = PayrollCalculator.Round2(request.WorkingDaysPerMonth);
        entity.EligibilityYears = PayrollCalculator.Round2(request.EligibilityYears);
        entity.MaximumAmount = PayrollCalculator.Round2(request.MaximumAmount);
        entity.CalculationBase = PayrollOptionValues.CanonicalOr(
            request.CalculationBase, BenefitsWelfareOptionValues.GratuityCalculationBases, "Last Drawn Salary");
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuityPolicySetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuityPolicySetup), id);
        if (await _db.GratuityCalculations.AnyAsync(x => x.GratuityPolicySetupId == id, cancellationToken))
        {
            throw new ValidationAppException("This gratuity policy is used by gratuity calculations and cannot be deleted.");
        }

        _db.GratuityPolicySetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
