using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class SalaryIncrementService : ISalaryIncrementService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public SalaryIncrementService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SalaryIncrementAdjustmentDto>> GetAllAsync(
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.SalaryIncrementAdjustments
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

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        var rows = await query
            .OrderByDescending(x => x.EffectiveDate)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<SalaryIncrementAdjustmentDto> CreateAsync(
        SalaryIncrementAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        await ValidateSalaryChangeAsync(request, employee.Id, cancellationToken);
        var previous = await ResolvePreviousSalaryAsync(request, employee, cancellationToken);
        var newSalary = PayrollCalculator.Round2(request.NewBasicSalary);
        var increment = PayrollCalculator.Round2(newSalary - previous);
        var percent = previous > 0m
            ? PayrollCalculator.Round2(increment / previous * 100m)
            : 0m;

        var now = _clock.UtcNow;
        var entity = new SalaryIncrementAdjustment
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            BranchId = branchId,
            EffectiveDate = request.EffectiveDate.Date,
            AdjustmentType = PayrollOptionValues.CanonicalOr(
                request.AdjustmentType, PayrollOptionValues.IncrementTypes, "Increment"),
            PreviousBasicSalary = previous,
            NewBasicSalary = newSalary,
            IncrementAmount = increment,
            IncrementPercent = percent,
            Reason = request.Reason.Trim(),
            Status = "Recorded",
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.SalaryIncrementAdjustments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        SalaryIncrementAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalaryIncrementAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalaryIncrementAdjustment), id);
        if (string.Equals(entity.Status, "Applied", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("An applied salary adjustment can no longer be edited.");
        }

        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        await ValidateSalaryChangeAsync(request, employee.Id, cancellationToken);
        var previous = await ResolvePreviousSalaryAsync(request, employee, cancellationToken);
        var newSalary = PayrollCalculator.Round2(request.NewBasicSalary);
        var increment = PayrollCalculator.Round2(newSalary - previous);

        entity.EmployeeId = request.EmployeeId;
        entity.BranchId = branchId;
        entity.EffectiveDate = request.EffectiveDate.Date;
        entity.AdjustmentType = PayrollOptionValues.CanonicalOr(
            request.AdjustmentType, PayrollOptionValues.IncrementTypes, "Increment");
        entity.PreviousBasicSalary = previous;
        entity.NewBasicSalary = newSalary;
        entity.IncrementAmount = increment;
        entity.IncrementPercent = previous > 0m
            ? PayrollCalculator.Round2(increment / previous * 100m)
            : 0m;
        entity.Reason = request.Reason.Trim();
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<SalaryIncrementAdjustmentDto> ApplyAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalaryIncrementAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalaryIncrementAdjustment), id);
        if (string.Equals(entity.Status, "Applied", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("This salary adjustment has already been applied.");
        }

        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == entity.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The employee for this adjustment no longer exists.");

        var now = _clock.UtcNow;
        var assignment = await _db.EmployeeSalaryAssignments
            .Where(x => x.EmployeeId == entity.EmployeeId && x.Status == "Active")
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        if (assignment is not null)
        {
            assignment.BasicSalary = entity.NewBasicSalary;
            if (assignment.SalaryStructureId.HasValue)
            {
                var items = await _db.SalaryStructureItems
                    .AsNoTracking()
                    .Include(x => x.SalaryComponent)
                    .Where(x => x.SalaryStructureId == assignment.SalaryStructureId.Value)
                    .ToListAsync(cancellationToken);
                var totals = PayrollCalculator.CalculateStructure(items, entity.NewBasicSalary);
                assignment.GrossSalary = totals.GrossSalary;
                assignment.TotalDeductions = totals.TotalDeductions;
                assignment.NetSalary = totals.NetSalary;
            }
            else
            {
                assignment.GrossSalary = entity.NewBasicSalary;
                assignment.TotalDeductions = 0m;
                assignment.NetSalary = entity.NewBasicSalary;
            }

            assignment.LastModificationTime = now;
            assignment.LastModifierId = _currentUser.UserId;
            assignment.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }
        else
        {
            employee.MonthlySalary = entity.NewBasicSalary;
            employee.LastModificationTime = now;
            employee.LastModifierId = _currentUser.UserId;
            employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        entity.Status = "Applied";
        entity.AppliedAt = now;
        entity.AppliedBy = _currentUser.UserId;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalaryIncrementAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalaryIncrementAdjustment), id);
        if (string.Equals(entity.Status, "Applied", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("An applied salary adjustment cannot be deleted.");
        }

        _db.SalaryIncrementAdjustments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateSalaryChangeAsync(
        SalaryIncrementAdjustmentRequest request,
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        if (await _db.SalaryIncrementAdjustments.AnyAsync(
                x => x.EmployeeId == employeeId &&
                     x.EffectiveDate == request.EffectiveDate.Date &&
                     x.Status == "Recorded",
                cancellationToken))
        {
            throw new ValidationAppException(
                "A recorded salary adjustment already exists for this employee on the selected effective date.");
        }
    }

    private async Task<decimal> ResolvePreviousSalaryAsync(
        SalaryIncrementAdjustmentRequest request,
        Employee employee,
        CancellationToken cancellationToken)
    {
        if (request.PreviousBasicSalary > 0m)
        {
            return PayrollCalculator.Round2(request.PreviousBasicSalary);
        }

        var assignment = await _db.EmployeeSalaryAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeId == employee.Id && x.Status == "Active")
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
        return PayrollCalculator.Round2(assignment?.BasicSalary ?? employee.MonthlySalary ?? 0m);
    }

    private Task<SalaryIncrementAdjustment> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.SalaryIncrementAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class BonusIncentiveService : IBonusIncentiveService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public BonusIncentiveService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<BonusIncentiveEntryDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.BonusIncentiveEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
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
            PayrollOptionValues.TryCanonicalize(status, PayrollOptionValues.EntryStatuses, out var canonical))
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

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<BonusIncentiveEntryDto> CreateAsync(
        BonusIncentiveEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var now = _clock.UtcNow;
        var status = PayrollOptionValues.CanonicalOr(
            request.Status, PayrollOptionValues.EntryStatuses, "Pending");
        var entity = new BonusIncentiveEntry
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            BranchId = branchId,
            EntryType = PayrollOptionValues.CanonicalOr(request.EntryType, PayrollOptionValues.BonusTypes, "Bonus"),
            Title = request.Title.Trim(),
            PayYear = request.PayYear,
            PayMonth = request.PayMonth,
            Amount = PayrollCalculator.Round2(request.Amount),
            IsTaxable = request.IsTaxable,
            Status = status,
            ApprovedAt = status == "Approved" ? now : null,
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.BonusIncentiveEntries.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        BonusIncentiveEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.BonusIncentiveEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(BonusIncentiveEntry), id);
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var now = _clock.UtcNow;
        var status = PayrollOptionValues.CanonicalOr(
            request.Status, PayrollOptionValues.EntryStatuses, "Pending");
        entity.EmployeeId = request.EmployeeId;
        entity.BranchId = branchId;
        entity.EntryType = PayrollOptionValues.CanonicalOr(
            request.EntryType, PayrollOptionValues.BonusTypes, "Bonus");
        entity.Title = request.Title.Trim();
        entity.PayYear = request.PayYear;
        entity.PayMonth = request.PayMonth;
        entity.Amount = PayrollCalculator.Round2(request.Amount);
        entity.IsTaxable = request.IsTaxable;
        entity.Status = status;
        entity.ApprovedAt = status == "Approved" ? (entity.ApprovedAt ?? now) : null;
        entity.Remarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.BonusIncentiveEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(BonusIncentiveEntry), id);
        _db.BonusIncentiveEntries.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private Task<BonusIncentiveEntry> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.BonusIncentiveEntries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class PayrollDeductionService : IPayrollDeductionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PayrollDeductionService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<PayrollDeductionAdjustmentDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.PayrollDeductionAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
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
            PayrollOptionValues.TryCanonicalize(status, PayrollOptionValues.EntryStatuses, out var canonical))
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

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<PayrollDeductionAdjustmentDto> CreateAsync(
        PayrollDeductionAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var now = _clock.UtcNow;
        var status = PayrollOptionValues.CanonicalOr(
            request.Status, PayrollOptionValues.EntryStatuses, "Pending");
        var entity = new PayrollDeductionAdjustment
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            BranchId = branchId,
            DeductionType = PayrollOptionValues.CanonicalOr(
                request.DeductionType, PayrollOptionValues.DeductionTypes, "Loan"),
            Description = request.Description.Trim(),
            PayYear = request.PayYear,
            PayMonth = request.PayMonth,
            Amount = PayrollCalculator.Round2(request.Amount),
            RecoveryMode = PayrollOptionValues.CanonicalOr(
                request.RecoveryMode, PayrollOptionValues.RecoveryModes, "One-time"),
            Status = status,
            ApprovedAt = status == "Approved" ? now : null,
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.PayrollDeductionAdjustments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        PayrollDeductionAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.PayrollDeductionAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollDeductionAdjustment), id);
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var now = _clock.UtcNow;
        var status = PayrollOptionValues.CanonicalOr(
            request.Status, PayrollOptionValues.EntryStatuses, "Pending");
        entity.EmployeeId = request.EmployeeId;
        entity.BranchId = branchId;
        entity.DeductionType = PayrollOptionValues.CanonicalOr(
            request.DeductionType, PayrollOptionValues.DeductionTypes, "Loan");
        entity.Description = request.Description.Trim();
        entity.PayYear = request.PayYear;
        entity.PayMonth = request.PayMonth;
        entity.Amount = PayrollCalculator.Round2(request.Amount);
        entity.RecoveryMode = PayrollOptionValues.CanonicalOr(
            request.RecoveryMode, PayrollOptionValues.RecoveryModes, "One-time");
        entity.Status = status;
        entity.ApprovedAt = status == "Approved" ? (entity.ApprovedAt ?? now) : null;
        entity.Remarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.PayrollDeductionAdjustments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollDeductionAdjustment), id);
        _db.PayrollDeductionAdjustments.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private Task<PayrollDeductionAdjustment> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.PayrollDeductionAdjustments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class PayrollInputService : IPayrollInputService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PayrollInputService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<PayrollInputDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.PayrollInputs
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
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

        var rows = await query
            .OrderByDescending(x => x.PayYear)
            .ThenByDescending(x => x.PayMonth)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<PayrollInputDto> CreateAsync(
        PayrollInputRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        if (await _db.PayrollInputs.AnyAsync(
                x => x.EmployeeId == request.EmployeeId &&
                     x.PayYear == request.PayYear &&
                     x.PayMonth == request.PayMonth,
                cancellationToken))
        {
            throw new ValidationAppException(
                "A payroll input already exists for this employee and pay period.");
        }

        var now = _clock.UtcNow;
        var entity = new PayrollInput
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            BranchId = branchId,
            PayYear = request.PayYear,
            PayMonth = request.PayMonth,
            WorkingDays = request.WorkingDays,
            PresentDays = request.PresentDays,
            PaidLeaveDays = request.PaidLeaveDays,
            AbsentDays = request.AbsentDays,
            OvertimeHours = PayrollCalculator.Round2(request.OvertimeHours),
            LateCount = request.LateCount,
            Source = "Manual",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.PayrollInputs.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        PayrollInputRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.PayrollInputs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollInput), id);
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        if (await _db.PayrollInputs.AnyAsync(
                x => x.Id != id &&
                     x.EmployeeId == request.EmployeeId &&
                     x.PayYear == request.PayYear &&
                     x.PayMonth == request.PayMonth,
                cancellationToken))
        {
            throw new ValidationAppException(
                "A payroll input already exists for this employee and pay period.");
        }

        entity.EmployeeId = request.EmployeeId;
        entity.BranchId = branchId;
        entity.PayYear = request.PayYear;
        entity.PayMonth = request.PayMonth;
        entity.WorkingDays = request.WorkingDays;
        entity.PresentDays = request.PresentDays;
        entity.PaidLeaveDays = request.PaidLeaveDays;
        entity.AbsentDays = request.AbsentDays;
        entity.OvertimeHours = PayrollCalculator.Round2(request.OvertimeHours);
        entity.LateCount = request.LateCount;
        entity.Remarks = PayrollText.Clean(request.Remarks);
        entity.ApplyOrganizationScope(request);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.PayrollInputs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollInput), id);
        _db.PayrollInputs.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PayrollInputImportResultDto> ImportFromAttendanceAsync(
        PayrollInputImportRequest request,
        CancellationToken cancellationToken = default)
    {
        var year = request.PayYear;
        var month = request.PayMonth;
        var branchId = PayrollRequestValues.OptionalId(request.BranchId);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var policy = await _db.PayrollPolicyRules
            .AsNoTracking()
            .Where(x => x.IsActive &&
                        x.EffectiveFrom <= new DateTime(year, month, DateTime.DaysInMonth(year, month)) &&
                        (x.BranchId == null || x.BranchId == branchId))
            .OrderByDescending(x => x.IsDefault)
            .ThenByDescending(x => x.BranchId != null)
            .FirstOrDefaultAsync(cancellationToken);

        if (policy is not null && !policy.AttendanceIntegrationEnabled)
        {
            throw new ValidationAppException(
                "Attendance integration is disabled in the active payroll policy.");
        }

        var employees = await _db.Employees
            .AsNoTracking()
            .Where(x => x.IsActive && (branchId == null || x.BranchId == branchId))
            .Select(x => new { x.Id, x.BranchId, x.DepartmentId, x.SectionId })
            .ToListAsync(cancellationToken);
        if (employees.Count == 0)
        {
            throw new ValidationAppException("No active employees were found for the selected company / branch.");
        }

        var employeeIds = employees.Select(x => x.Id).ToList();
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var records = await _db.AttendanceRecords
            .AsNoTracking()
            .Where(x => employeeIds.Contains(x.EmployeeId) &&
                        x.AttendanceDate >= monthStart &&
                        x.AttendanceDate <= monthEnd)
            .ToListAsync(cancellationToken);

        var overtime = await _db.OvertimeEntries
            .AsNoTracking()
            .Where(x => employeeIds.Contains(x.EmployeeId) &&
                        x.OvertimeDate >= monthStart &&
                        x.OvertimeDate <= monthEnd)
            .GroupBy(x => x.EmployeeId)
            .Select(g => new { EmployeeId = g.Key, Minutes = g.Sum(x => x.Minutes) })
            .ToDictionaryAsync(x => x.EmployeeId, x => x.Minutes, cancellationToken);

        var leaves = await _db.LeaveApplications
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .Where(x => employeeIds.Contains(x.EmployeeId) &&
                        x.Status == "Approved" &&
                        x.FromDate <= monthEnd &&
                        x.ToDate >= monthStart)
            .ToListAsync(cancellationToken);

        var existing = await _db.PayrollInputs
            .Where(x => x.PayYear == year && x.PayMonth == month && employeeIds.Contains(x.EmployeeId))
            .ToListAsync(cancellationToken);
        var existingByEmployee = existing.ToDictionary(x => x.EmployeeId);

        var recordsByEmployee = records.GroupBy(x => x.EmployeeId).ToDictionary(g => g.Key, g => g.ToList());
        var leavesByEmployee = leaves.GroupBy(x => x.EmployeeId).ToDictionary(g => g.Key, g => g.ToList());
        var workingDays = policy?.WorkingDaysPerMonth ?? 26m;
        var now = _clock.UtcNow;
        var created = 0;
        var updated = 0;

        foreach (var employee in employees)
        {
            recordsByEmployee.TryGetValue(employee.Id, out var employeeRecords);
            employeeRecords ??= [];
            leavesByEmployee.TryGetValue(employee.Id, out var employeeLeaves);
            employeeLeaves ??= [];

            var presentDays = employeeRecords.Sum(x => x.Status switch
            {
                AttendanceStatusValues.Present => 1m,
                AttendanceStatusValues.Late => 1m,
                AttendanceStatusValues.HalfDay => 0.5m,
                _ => 0m
            });
            var absentDays = employeeRecords.Count(x => x.Status == AttendanceStatusValues.Absent);
            var lateCount = employeeRecords.Count(x =>
                x.IsLate || x.Status == AttendanceStatusValues.Late);
            var paidLeaveDays = 0m;
            foreach (var leave in employeeLeaves)
            {
                if (leave.LeaveType is { IsPaid: false })
                {
                    continue;
                }

                var from = leave.FromDate.Date < monthStart ? monthStart : leave.FromDate.Date;
                var to = leave.ToDate.Date > monthEnd ? monthEnd : leave.ToDate.Date;
                if (to < from)
                {
                    continue;
                }

                if (leave.FromDate.Date >= monthStart && leave.ToDate.Date <= monthEnd && leave.TotalDays > 0m)
                {
                    paidLeaveDays += leave.TotalDays;
                }
                else
                {
                    var overlap = (to - from).Days + 1;
                    paidLeaveDays += leave.IsHalfDay ? 0.5m * overlap : overlap;
                }
            }

            paidLeaveDays = PayrollCalculator.Round2(paidLeaveDays);
            if (presentDays > 31m)
            {
                presentDays = 31m;
            }

            overtime.TryGetValue(employee.Id, out var overtimeMinutes);
            if (overtimeMinutes <= 0)
            {
                overtimeMinutes = employeeRecords.Sum(x => x.OvertimeMinutes);
            }

            var overtimeHours = Math.Min(744m, PayrollCalculator.Round2(overtimeMinutes / 60m));

            if (existingByEmployee.TryGetValue(employee.Id, out var input))
            {
                input.BranchId = employee.BranchId;
                input.DepartmentId = employee.DepartmentId;
                input.SectionId = employee.SectionId;
                input.WorkingDays = workingDays;
                input.PresentDays = presentDays;
                input.PaidLeaveDays = Math.Min(paidLeaveDays, 31m);
                input.AbsentDays = absentDays;
                input.OvertimeHours = overtimeHours;
                input.LateCount = lateCount;
                input.Source = "Attendance";
                input.Remarks = "Imported from attendance records";
                PayrollAudit.MarkUpdated(input, _currentUser, now);
                updated++;
            }
            else
            {
                _db.PayrollInputs.Add(new PayrollInput
                {
                    TenantId = _currentUser.TenantId ?? Guid.Empty,
                    EmployeeId = employee.Id,
                    BranchId = employee.BranchId,
                    DepartmentId = employee.DepartmentId,
                    SectionId = employee.SectionId,
                    PayYear = year,
                    PayMonth = month,
                    WorkingDays = workingDays,
                    PresentDays = presentDays,
                    PaidLeaveDays = Math.Min(paidLeaveDays, 31m),
                    AbsentDays = absentDays,
                    OvertimeHours = overtimeHours,
                    LateCount = lateCount,
                    Source = "Attendance",
                    Remarks = "Imported from attendance records",
                    CreationTime = now,
                    CreatorId = _currentUser.UserId,
                    ConcurrencyStamp = Guid.NewGuid().ToString("N")
                });
                created++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new PayrollInputImportResultDto(
            employees.Count,
            created,
            updated,
            $"Attendance integration completed for {month:00}/{year}: {created} created, {updated} updated.");
    }

    private Task<PayrollInput> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.PayrollInputs
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
