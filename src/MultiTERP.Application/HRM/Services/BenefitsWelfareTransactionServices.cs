using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class FestivalBonusService : IFestivalBonusService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public FestivalBonusService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<FestivalBonusEntryDto>> GetAllAsync(
        int? bonusYear,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.FestivalBonusEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.BonusSetup)
            .AsQueryable();

        if (bonusYear.HasValue && bonusYear.Value > 0)
        {
            query = query.Where(x => x.BonusYear == bonusYear.Value);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.FestivalBonusStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderByDescending(x => x.BonusYear)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ThenBy(x => x.FestivalName)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<FestivalBonusEntryDto> CreateAsync(
        FestivalBonusEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var bonusSetupId = PayrollRequestValues.OptionalId(request.BonusSetupId);
        if (bonusSetupId.HasValue &&
            !await _db.BonusSetups.AnyAsync(x => x.Id == bonusSetupId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected bonus setup no longer exists.");
        }

        var festivalName = request.FestivalName.Trim();
        if (await _db.FestivalBonusEntries.AnyAsync(
                x => x.EmployeeId == employee.Id && x.FestivalName == festivalName && x.BonusYear == request.BonusYear,
                cancellationToken))
        {
            throw new ValidationAppException("A festival bonus entry already exists for this employee, festival and year.");
        }

        var now = _clock.UtcNow;
        var entity = new FestivalBonusEntry
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = employee.Id,
            BranchId = branchId,
            BonusSetupId = bonusSetupId,
            FestivalName = festivalName,
            BonusYear = request.BonusYear,
            BasicSalary = PayrollCalculator.Round2(request.BasicSalary),
            BonusAmount = PayrollCalculator.Round2(request.BonusAmount),
            Status = "Pending",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.FestivalBonusEntries.Add(entity);
        await SalarySync.ApplyAsync(
            _db,
            employee,
            entity.BasicSalary,
            _currentUser,
            now,
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        FestivalBonusEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.FestivalBonusEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(FestivalBonusEntry), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending festival bonus entries can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var bonusSetupId = PayrollRequestValues.OptionalId(request.BonusSetupId);
        if (bonusSetupId.HasValue &&
            !await _db.BonusSetups.AnyAsync(x => x.Id == bonusSetupId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected bonus setup no longer exists.");
        }

        var festivalName = request.FestivalName.Trim();
        if (await _db.FestivalBonusEntries.AnyAsync(
                x => x.Id != id && x.EmployeeId == employee.Id && x.FestivalName == festivalName && x.BonusYear == request.BonusYear,
                cancellationToken))
        {
            throw new ValidationAppException("A festival bonus entry already exists for this employee, festival and year.");
        }

        var previousEmployeeId = entity.EmployeeId;
        var previousBasicSalary = entity.BasicSalary;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.BonusSetupId = bonusSetupId;
        entity.FestivalName = festivalName;
        entity.BonusYear = request.BonusYear;
        entity.BasicSalary = PayrollCalculator.Round2(request.BasicSalary);
        entity.BonusAmount = PayrollCalculator.Round2(request.BonusAmount);
        entity.Remarks = PayrollText.Clean(request.Remarks);
        var now = _clock.UtcNow;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        if (previousEmployeeId != employee.Id || previousBasicSalary != entity.BasicSalary)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                entity.BasicSalary,
                _currentUser,
                now,
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.FestivalBonusEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(FestivalBonusEntry), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending festival bonus entries can be deleted.");
        }

        _db.FestivalBonusEntries.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<FestivalBonusEntryDto> ApproveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.FestivalBonusEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(FestivalBonusEntry), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending festival bonus entries can be approved.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Approved";
        entity.ApprovedAt = now;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task<FestivalBonusEntryDto> MarkPaidAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.FestivalBonusEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(FestivalBonusEntry), id);
        if (!string.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only approved festival bonus entries can be marked as paid.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Paid";
        entity.PaymentDate = now.Date;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    private Task<FestivalBonusEntry> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.FestivalBonusEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.BonusSetup)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class EmployeePfContributionService : IEmployeePfContributionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeePfContributionService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeePfContributionDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.EmployeePfContributions
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.ProvidentFundSetup)
            .AsQueryable();

        if (payYear.HasValue && payYear.Value > 0)
        {
            query = query.Where(x => x.PayYear == payYear.Value);
        }

        if (payMonth.HasValue && payMonth.Value > 0)
        {
            query = query.Where(x => x.PayMonth == payMonth.Value);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.PfContributionStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderByDescending(x => x.PayYear)
            .ThenByDescending(x => x.PayMonth)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeePfContributionDto> CreateAsync(
        EmployeePfContributionRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var setupId = PayrollRequestValues.OptionalId(request.ProvidentFundSetupId);
        ProvidentFundSetup? setup = null;
        if (setupId.HasValue)
        {
            setup = await _db.ProvidentFundSetups.FirstOrDefaultAsync(x => x.Id == setupId.Value, cancellationToken)
                ?? throw new ValidationAppException("The selected provident fund setup no longer exists.");
        }

        if (await _db.EmployeePfContributions.AnyAsync(
                x => x.EmployeeId == employee.Id && x.PayYear == request.PayYear && x.PayMonth == request.PayMonth,
                cancellationToken))
        {
            throw new ValidationAppException("A PF contribution already exists for this employee and pay period.");
        }

        var amounts = CalculateAmounts(request.BasicSalary, request.InterestAmount, setup);
        var now = _clock.UtcNow;
        var entity = new EmployeePfContribution
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = employee.Id,
            BranchId = branchId,
            ProvidentFundSetupId = setup?.Id,
            PayYear = request.PayYear,
            PayMonth = request.PayMonth,
            BasicSalary = amounts.Basic,
            EmployeeContribution = amounts.Employee,
            EmployerContribution = amounts.Employer,
            InterestAmount = amounts.Interest,
            TotalContribution = amounts.Total,
            Status = PayrollOptionValues.CanonicalOr(
                request.Status, BenefitsWelfareOptionValues.PfContributionStatuses, "Posted"),
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.EmployeePfContributions.Add(entity);
        await SalarySync.ApplyAsync(
            _db,
            employee,
            entity.BasicSalary,
            _currentUser,
            now,
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeePfContributionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeePfContributions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeePfContribution), id);
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var setupId = PayrollRequestValues.OptionalId(request.ProvidentFundSetupId);
        ProvidentFundSetup? setup = null;
        if (setupId.HasValue)
        {
            setup = await _db.ProvidentFundSetups.FirstOrDefaultAsync(x => x.Id == setupId.Value, cancellationToken)
                ?? throw new ValidationAppException("The selected provident fund setup no longer exists.");
        }

        if (await _db.EmployeePfContributions.AnyAsync(
                x => x.Id != id && x.EmployeeId == employee.Id && x.PayYear == request.PayYear && x.PayMonth == request.PayMonth,
                cancellationToken))
        {
            throw new ValidationAppException("A PF contribution already exists for this employee and pay period.");
        }

        var amounts = CalculateAmounts(request.BasicSalary, request.InterestAmount, setup);
        var previousEmployeeId = entity.EmployeeId;
        var previousBasicSalary = entity.BasicSalary;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.ProvidentFundSetupId = setup?.Id;
        entity.PayYear = request.PayYear;
        entity.PayMonth = request.PayMonth;
        entity.BasicSalary = amounts.Basic;
        entity.EmployeeContribution = amounts.Employee;
        entity.EmployerContribution = amounts.Employer;
        entity.InterestAmount = amounts.Interest;
        entity.TotalContribution = amounts.Total;
        entity.Status = PayrollOptionValues.CanonicalOr(
            request.Status, BenefitsWelfareOptionValues.PfContributionStatuses, "Posted");
        entity.Remarks = PayrollText.Clean(request.Remarks);
        var now = _clock.UtcNow;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        if (previousEmployeeId != employee.Id || previousBasicSalary != entity.BasicSalary)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                entity.BasicSalary,
                _currentUser,
                now,
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeePfContributions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeePfContribution), id);
        _db.EmployeePfContributions.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static (decimal Basic, decimal Employee, decimal Employer, decimal Interest, decimal Total) CalculateAmounts(
        decimal basicSalary,
        decimal interestAmount,
        ProvidentFundSetup? setup)
    {
        var basic = PayrollCalculator.Round2(basicSalary);
        var employeePercent = setup?.EmployeeContributionPercent ?? 12m;
        var employerPercent = setup?.EmployerContributionPercent ?? 12m;
        var employee = PayrollCalculator.Round2(basic * employeePercent / 100m);
        var employer = PayrollCalculator.Round2(basic * employerPercent / 100m);
        var interest = PayrollCalculator.Round2(interestAmount);
        var total = PayrollCalculator.Round2(employee + employer + interest);
        return (basic, employee, employer, interest, total);
    }

    private Task<EmployeePfContribution> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.EmployeePfContributions
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.ProvidentFundSetup)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class PfStatementService : IPfStatementService
{
    private readonly IApplicationDbContext _db;

    public PfStatementService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EmployeePfContributionDto>> GetAllAsync(
        int? payYear,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.EmployeePfContributions
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.ProvidentFundSetup)
            .AsQueryable();

        if (payYear.HasValue && payYear.Value > 0)
        {
            query = query.Where(x => x.PayYear == payYear.Value);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        var rows = await query
            .OrderBy(x => x.Employee!.EmployeeNo)
            .ThenByDescending(x => x.PayYear)
            .ThenByDescending(x => x.PayMonth)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);
}

public sealed class GratuityCalculationService : IGratuityCalculationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public GratuityCalculationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<GratuityCalculationDto>> GetAllAsync(
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.GratuityCalculations
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.GratuityPolicySetup)
            .AsQueryable();

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.GratuityStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderByDescending(x => x.CalculationDate)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<GratuityCalculationDto> CreateAsync(
        GratuityCalculationRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var policy = await GetPolicyAsync(request, cancellationToken);

        var values = Calculate(request, policy);
        var now = _clock.UtcNow;
        var entity = new GratuityCalculation
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = employee.Id,
            BranchId = branchId,
            GratuityPolicySetupId = policy.Id,
            JoinDate = request.JoinDate.Date,
            CalculationDate = request.CalculationDate.Date,
            YearsOfService = values.Years,
            LastBasicSalary = PayrollCalculator.Round2(request.LastBasicSalary),
            GratuityAmount = values.Amount,
            Status = "Calculated",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.GratuityCalculations.Add(entity);
        await SalarySync.ApplyAsync(
            _db,
            employee,
            entity.LastBasicSalary,
            _currentUser,
            now,
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        GratuityCalculationRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuityCalculations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuityCalculation), id);
        if (!string.Equals(entity.Status, "Calculated", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only calculated gratuity records can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var policy = await GetPolicyAsync(request, cancellationToken);

        var values = Calculate(request, policy);
        var previousEmployeeId = entity.EmployeeId;
        var previousBasicSalary = entity.LastBasicSalary;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.GratuityPolicySetupId = policy.Id;
        entity.JoinDate = request.JoinDate.Date;
        entity.CalculationDate = request.CalculationDate.Date;
        entity.YearsOfService = values.Years;
        entity.LastBasicSalary = PayrollCalculator.Round2(request.LastBasicSalary);
        entity.GratuityAmount = values.Amount;
        entity.Remarks = PayrollText.Clean(request.Remarks);
        var now = _clock.UtcNow;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        if (previousEmployeeId != employee.Id || previousBasicSalary != entity.LastBasicSalary)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                entity.LastBasicSalary,
                _currentUser,
                now,
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuityCalculations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuityCalculation), id);
        if (!string.Equals(entity.Status, "Calculated", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only calculated gratuity records can be deleted.");
        }

        if (await _db.GratuitySettlements.AnyAsync(x => x.GratuityCalculationId == id, cancellationToken))
        {
            throw new ValidationAppException("This gratuity calculation is used by a settlement and cannot be deleted.");
        }

        _db.GratuityCalculations.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<GratuityCalculationDto> ApproveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuityCalculations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuityCalculation), id);
        if (!string.Equals(entity.Status, "Calculated", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only calculated gratuity records can be approved.");
        }

        entity.Status = "Approved";
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    private async Task<GratuityPolicySetup> GetPolicyAsync(
        GratuityCalculationRequest request,
        CancellationToken cancellationToken)
    {
        var policyId = PayrollRequestValues.OptionalId(request.GratuityPolicySetupId)
            ?? throw new ValidationAppException("Select a gratuity policy.");
        return await _db.GratuityPolicySetups.FirstOrDefaultAsync(x => x.Id == policyId, cancellationToken)
            ?? throw new ValidationAppException("The selected gratuity policy no longer exists.");
    }

    private static (decimal Years, decimal Amount) Calculate(
        GratuityCalculationRequest request,
        GratuityPolicySetup policy)
    {
        var years = BenefitsWelfareDates.YearsBetween(request.JoinDate, request.CalculationDate);
        if (years < policy.EligibilityYears)
        {
            throw new ValidationAppException(
                $"Employee has {years:0.##} years of service, below the minimum eligibility of {policy.EligibilityYears:0.##} years.");
        }

        var amount = PayrollCalculator.Round2(
            request.LastBasicSalary * policy.GratuityDaysPerYear / policy.WorkingDaysPerMonth * years);
        if (policy.MaximumAmount > 0m && amount > policy.MaximumAmount)
        {
            amount = policy.MaximumAmount;
        }

        return (years, amount);
    }

    private Task<GratuityCalculation> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.GratuityCalculations
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.GratuityPolicySetup)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class GratuitySettlementService : IGratuitySettlementService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public GratuitySettlementService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<GratuitySettlementDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.GratuitySettlements
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.GratuityCalculation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.GratuitySettlementStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        var rows = await query
            .OrderByDescending(x => x.SettlementDate)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<GratuitySettlementDto> CreateAsync(
        GratuitySettlementRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var calculation = await GetCalculationAsync(request, employee.Id, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new GratuitySettlement
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = employee.Id,
            BranchId = branchId,
            GratuityCalculationId = calculation?.Id,
            SettlementDate = request.SettlementDate.Date,
            SettledAmount = PayrollCalculator.Round2(request.SettledAmount),
            PaymentMethod = PayrollOptionValues.CanonicalOr(
                request.PaymentMethod, BenefitsWelfareOptionValues.LoanPaymentMethods, "Bank Transfer"),
            ReferenceNo = request.ReferenceNo.Trim(),
            Status = "Pending",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.GratuitySettlements.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        GratuitySettlementRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuitySettlements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuitySettlement), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending gratuity settlements can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);
        var calculation = await GetCalculationAsync(request, employee.Id, cancellationToken);

        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.GratuityCalculationId = calculation?.Id;
        entity.SettlementDate = request.SettlementDate.Date;
        entity.SettledAmount = PayrollCalculator.Round2(request.SettledAmount);
        entity.PaymentMethod = PayrollOptionValues.CanonicalOr(
            request.PaymentMethod, BenefitsWelfareOptionValues.LoanPaymentMethods, "Bank Transfer");
        entity.ReferenceNo = request.ReferenceNo.Trim();
        entity.Remarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuitySettlements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuitySettlement), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending gratuity settlements can be deleted.");
        }

        _db.GratuitySettlements.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<GratuitySettlementDto> SettleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.GratuitySettlements.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(GratuitySettlement), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending gratuity settlements can be settled.");
        }

        entity.Status = "Settled";
        if (entity.SettlementDate == default)
        {
            entity.SettlementDate = _clock.UtcNow.Date;
        }

        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    private async Task<GratuityCalculation?> GetCalculationAsync(
        GratuitySettlementRequest request,
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        var calculationId = PayrollRequestValues.OptionalId(request.GratuityCalculationId);
        if (!calculationId.HasValue)
        {
            return null;
        }

        var calculation = await _db.GratuityCalculations
            .FirstOrDefaultAsync(x => x.Id == calculationId.Value, cancellationToken)
            ?? throw new ValidationAppException("The selected gratuity calculation no longer exists.");
        if (calculation.EmployeeId != employeeId)
        {
            throw new ValidationAppException("The selected gratuity calculation does not belong to this employee.");
        }

        return calculation;
    }

    private Task<GratuitySettlement> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.GratuitySettlements
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.GratuityCalculation)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
