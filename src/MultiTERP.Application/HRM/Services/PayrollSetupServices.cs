using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class PayrollRequestValues
{
    public static Guid? OptionalId(Guid? value) =>
        value.HasValue && value.Value != Guid.Empty ? value.Value : null;

    public static Guid? OptionalId(Guid? value, Guid fallback) =>
        OptionalId(value) ?? (fallback != Guid.Empty ? fallback : (Guid?)null);
}

public sealed class SalaryComponentService : ISalaryComponentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public SalaryComponentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SalaryComponentDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.SalaryComponents
            .AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<SalaryComponentDto> CreateAsync(
        SalaryComponentRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.SalaryComponents.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A salary component with this name or code already exists.");
        }

        var now = _clock.UtcNow;
        var entity = new SalaryComponent
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            ComponentType = PayrollOptionValues.CanonicalOr(
                request.ComponentType, PayrollOptionValues.ComponentTypes, "Earning"),
            CalculationType = PayrollOptionValues.CanonicalOr(
                request.CalculationType, PayrollOptionValues.CalculationTypes, "Fixed"),
            DefaultAmount = PayrollCalculator.Round2(request.DefaultAmount),
            Percentage = PayrollCalculator.Round2(request.Percentage),
            PercentageBase = PayrollOptionValues.CanonicalOr(
                request.PercentageBase, PayrollOptionValues.PercentageBases, "Basic"),
            IsTaxable = request.IsTaxable,
            IsStatutory = request.IsStatutory,
            IncludeInGross = request.IncludeInGross,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.SalaryComponents.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        SalaryComponentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalaryComponents.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalaryComponent), id);

        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.SalaryComponents.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code), cancellationToken))
        {
            throw new ValidationAppException("A salary component with this name or code already exists.");
        }

        entity.Name = name;
        entity.Code = code;
        entity.ComponentType = PayrollOptionValues.CanonicalOr(
            request.ComponentType, PayrollOptionValues.ComponentTypes, "Earning");
        entity.CalculationType = PayrollOptionValues.CanonicalOr(
            request.CalculationType, PayrollOptionValues.CalculationTypes, "Fixed");
        entity.DefaultAmount = PayrollCalculator.Round2(request.DefaultAmount);
        entity.Percentage = PayrollCalculator.Round2(request.Percentage);
        entity.PercentageBase = PayrollOptionValues.CanonicalOr(
            request.PercentageBase, PayrollOptionValues.PercentageBases, "Basic");
        entity.IsTaxable = request.IsTaxable;
        entity.IsStatutory = request.IsStatutory;
        entity.IncludeInGross = request.IncludeInGross;
        entity.DisplayOrder = request.DisplayOrder;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalaryComponents.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalaryComponent), id);

        if (await _db.SalaryStructureItems.AnyAsync(x => x.SalaryComponentId == id, cancellationToken))
        {
            throw new ValidationAppException(
                "This salary component is used in a salary structure and cannot be deleted.");
        }

        _db.SalaryComponents.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class SalaryStructureService : ISalaryStructureService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public SalaryStructureService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SalaryStructureDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.SalaryStructures
            .AsNoTracking()
            .Include(x => x.Branch)
            .Include(x => x.Items)
            .ThenInclude(x => x.SalaryComponent)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<SalaryStructureDto> CreateAsync(
        SalaryStructureRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.SalaryStructures.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A salary structure with this name or code already exists.");
        }

        var branchId = PayrollRequestValues.OptionalId(request.BranchId);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var items = await ValidateItemsAsync(request.ItemsJson, cancellationToken);
        var now = _clock.UtcNow;
        var tenantId = _currentUser.TenantId ?? Guid.Empty;
        var entity = new SalaryStructure
        {
            TenantId = tenantId,
            Name = name,
            Code = code,
            BranchId = branchId,
            EffectiveFrom = request.EffectiveFrom.Date,
            PayFrequency = PayrollOptionValues.CanonicalOr(
                request.PayFrequency, PayrollOptionValues.PayFrequencies, "Monthly"),
            Currency = request.Currency.Trim().ToUpperInvariant(),
            IsDefault = request.IsDefault,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        foreach (var item in items)
        {
            entity.Items.Add(CreateItem(tenantId, entity.Id, item, _currentUser, now));
        }

        if (request.IsDefault)
        {
            await ClearDefaultStructuresAsync(null, cancellationToken);
        }

        _db.SalaryStructures.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        SalaryStructureRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalaryStructures.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalaryStructure), id);

        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.SalaryStructures.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code), cancellationToken))
        {
            throw new ValidationAppException("A salary structure with this name or code already exists.");
        }

        var branchId = PayrollRequestValues.OptionalId(request.BranchId);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var items = await ValidateItemsAsync(request.ItemsJson, cancellationToken);
        var now = _clock.UtcNow;
        var existingItems = await _db.SalaryStructureItems
            .Where(x => x.SalaryStructureId == id)
            .ToListAsync(cancellationToken);
        _db.SalaryStructureItems.RemoveRange(existingItems);

        entity.Name = name;
        entity.Code = code;
        entity.BranchId = branchId;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.PayFrequency = PayrollOptionValues.CanonicalOr(
            request.PayFrequency, PayrollOptionValues.PayFrequencies, "Monthly");
        entity.Currency = request.Currency.Trim().ToUpperInvariant();
        entity.IsDefault = request.IsDefault;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);

        foreach (var item in items)
        {
            _db.SalaryStructureItems.Add(CreateItem(entity.TenantId, entity.Id, item, _currentUser, now));
        }

        if (request.IsDefault)
        {
            await ClearDefaultStructuresAsync(id, cancellationToken);
        }

        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SalaryStructures.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(SalaryStructure), id);

        if (await _db.EmployeeSalaryAssignments.AnyAsync(x => x.SalaryStructureId == id, cancellationToken))
        {
            throw new ValidationAppException(
                "This salary structure is assigned to employees and cannot be deleted.");
        }

        var items = await _db.SalaryStructureItems
            .Where(x => x.SalaryStructureId == id)
            .ToListAsync(cancellationToken);
        _db.SalaryStructureItems.RemoveRange(items);
        _db.SalaryStructures.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<SalaryStructureItemRequest>> ValidateItemsAsync(
        string? itemsJson,
        CancellationToken cancellationToken)
    {
        var items = PayrollJson.ReadItems(itemsJson);
        if (items.Count == 0)
        {
            throw new ValidationAppException("Add at least one salary component to the structure.");
        }

        var componentIds = items.Select(x => x.SalaryComponentId).Where(x => x != Guid.Empty).ToList();
        if (componentIds.Count != items.Count || componentIds.Distinct().Count() != componentIds.Count)
        {
            throw new ValidationAppException("Each structure line must use a unique salary component.");
        }

        var existingIds = await _db.SalaryComponents
            .Where(x => componentIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        if (existingIds.Count != componentIds.Count)
        {
            throw new ValidationAppException("One or more selected salary components no longer exist.");
        }

        foreach (var item in items)
        {
            if (!PayrollOptionValues.TryCanonicalize(
                    item.CalculationType, PayrollOptionValues.CalculationTypes, out _))
            {
                throw new ValidationAppException("Select a valid calculation type for every structure line.");
            }

            if (!PayrollOptionValues.TryCanonicalize(
                    item.PercentageBase, PayrollOptionValues.PercentageBases, out _))
            {
                throw new ValidationAppException("Select a valid percentage base for every structure line.");
            }

            if (item.Amount < 0m || item.Percentage < 0m || item.Percentage > 100m)
            {
                throw new ValidationAppException("Structure line amounts and percentages must be within valid ranges.");
            }
        }

        return items;
    }

    private static SalaryStructureItem CreateItem(
        Guid tenantId,
        Guid structureId,
        SalaryStructureItemRequest item,
        ICurrentUserService user,
        DateTime now) =>
        new()
        {
            TenantId = tenantId,
            SalaryStructureId = structureId,
            SalaryComponentId = item.SalaryComponentId,
            CalculationType = PayrollOptionValues.CanonicalOr(
                item.CalculationType, PayrollOptionValues.CalculationTypes, "Fixed"),
            Amount = PayrollCalculator.Round2(item.Amount),
            Percentage = PayrollCalculator.Round2(item.Percentage),
            PercentageBase = PayrollOptionValues.CanonicalOr(
                item.PercentageBase, PayrollOptionValues.PercentageBases, "Basic"),
            CreationTime = now,
            CreatorId = user.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

    private async Task ClearDefaultStructuresAsync(Guid? excludeId, CancellationToken cancellationToken)
    {
        var others = await _db.SalaryStructures
            .Where(x => x.IsDefault && (excludeId == null || x.Id != excludeId.Value))
            .ToListAsync(cancellationToken);
        foreach (var other in others)
        {
            other.IsDefault = false;
        }
    }

    private Task<SalaryStructure> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.SalaryStructures
            .AsNoTracking()
            .Include(x => x.Branch)
            .Include(x => x.Items)
            .ThenInclude(x => x.SalaryComponent)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class EmployeeSalaryAssignmentService : IEmployeeSalaryAssignmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeSalaryAssignmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeSalaryAssignmentDto>> GetAllAsync(
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.EmployeeSalaryAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.SalaryStructure)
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
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeSalaryAssignmentDto> CreateAsync(
        EmployeeSalaryAssignmentRequest request,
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

        var totals = await CalculateTotalsAsync(request.SalaryStructureId, request.BasicSalary, cancellationToken);
        var now = _clock.UtcNow;
        var tenantId = _currentUser.TenantId ?? Guid.Empty;
        var entity = new EmployeeSalaryAssignment
        {
            TenantId = tenantId,
            EmployeeId = request.EmployeeId,
            SalaryStructureId = PayrollRequestValues.OptionalId(request.SalaryStructureId),
            BranchId = branchId,
            EffectiveFrom = request.EffectiveFrom.Date,
            BasicSalary = PayrollCalculator.Round2(request.BasicSalary),
            GrossSalary = totals.GrossSalary,
            TotalDeductions = totals.TotalDeductions,
            NetSalary = totals.NetSalary,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            PayFrequency = PayrollOptionValues.CanonicalOr(
                request.PayFrequency, PayrollOptionValues.PayFrequencies, "Monthly"),
            PaymentMethod = PayrollOptionValues.CanonicalOr(
                request.PaymentMethod, PayrollOptionValues.PaymentMethods, "Bank Transfer"),
            Status = PayrollOptionValues.CanonicalOr(
                request.Status, PayrollOptionValues.AssignmentStatuses, "Active"),
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.EmployeeSalaryAssignments.Add(entity);
        if (string.Equals(entity.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                entity.BasicSalary,
                _currentUser,
                now,
                cancellationToken,
                new SalarySyncOptions
                {
                    Assignment = entity
                });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeSalaryAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeSalaryAssignments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeSalaryAssignment), id);
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");
        var branchId = PayrollRequestValues.OptionalId(request.BranchId, employee.BranchId ?? Guid.Empty);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var totals = await CalculateTotalsAsync(request.SalaryStructureId, request.BasicSalary, cancellationToken);
        var previousEmployeeId = entity.EmployeeId;
        var previousStatus = entity.Status;
        entity.EmployeeId = request.EmployeeId;
        entity.SalaryStructureId = PayrollRequestValues.OptionalId(request.SalaryStructureId);
        entity.BranchId = branchId;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.BasicSalary = PayrollCalculator.Round2(request.BasicSalary);
        entity.GrossSalary = totals.GrossSalary;
        entity.TotalDeductions = totals.TotalDeductions;
        entity.NetSalary = totals.NetSalary;
        entity.Currency = request.Currency.Trim().ToUpperInvariant();
        entity.PayFrequency = PayrollOptionValues.CanonicalOr(
            request.PayFrequency, PayrollOptionValues.PayFrequencies, "Monthly");
        entity.PaymentMethod = PayrollOptionValues.CanonicalOr(
            request.PaymentMethod, PayrollOptionValues.PaymentMethods, "Bank Transfer");
        entity.Status = PayrollOptionValues.CanonicalOr(
            request.Status, PayrollOptionValues.AssignmentStatuses, "Active");
        entity.Remarks = PayrollText.Clean(request.Remarks);
        var now = _clock.UtcNow;
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);

        var wasActive = string.Equals(previousStatus, "Active", StringComparison.OrdinalIgnoreCase);
        var isActive = string.Equals(entity.Status, "Active", StringComparison.OrdinalIgnoreCase);
        if (previousEmployeeId != employee.Id)
        {
            if (wasActive)
            {
                await SyncEmployeeFromLatestAssignmentAsync(
                    previousEmployeeId, null, now, cancellationToken);
            }

            if (isActive)
            {
                await SalarySync.ApplyAsync(
                    _db,
                    employee,
                    entity.BasicSalary,
                    _currentUser,
                    now,
                    cancellationToken,
                    new SalarySyncOptions
                    {
                        Assignment = entity
                    });
            }
        }
        else if (isActive)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                entity.BasicSalary,
                _currentUser,
                now,
                cancellationToken,
                new SalarySyncOptions
                {
                    Assignment = entity
                });
        }
        else if (wasActive)
        {
            await SyncEmployeeFromLatestAssignmentAsync(
                employee.Id, entity.Id, now, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeSalaryAssignments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeSalaryAssignment), id);
        var isActive = string.Equals(entity.Status, "Active", StringComparison.OrdinalIgnoreCase);
        Employee? employee = null;
        EmployeeSalaryAssignment? remaining = null;
        if (isActive)
        {
            employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == entity.EmployeeId, cancellationToken);
            remaining = await _db.EmployeeSalaryAssignments
                .Where(x => x.EmployeeId == entity.EmployeeId && x.Status == "Active" && x.Id != entity.Id)
                .OrderByDescending(x => x.EffectiveFrom)
                .ThenByDescending(x => x.CreationTime)
                .FirstOrDefaultAsync(cancellationToken);
        }

        _db.EmployeeSalaryAssignments.Remove(entity);
        if (employee is not null && remaining is not null)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                remaining.BasicSalary,
                _currentUser,
                _clock.UtcNow,
                cancellationToken,
                new SalarySyncOptions
                {
                    Assignment = remaining
                });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SyncEmployeeFromLatestAssignmentAsync(
        Guid employeeId,
        Guid? excludeAssignmentId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == employeeId, cancellationToken);
        if (employee is null)
        {
            return;
        }

        var assignment = await _db.EmployeeSalaryAssignments
            .Where(x => x.EmployeeId == employeeId &&
                        x.Status == "Active" &&
                        (!excludeAssignmentId.HasValue || x.Id != excludeAssignmentId.Value))
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenByDescending(x => x.CreationTime)
            .FirstOrDefaultAsync(cancellationToken);
        if (assignment is null)
        {
            return;
        }

        await SalarySync.ApplyAsync(
            _db,
            employee,
            assignment.BasicSalary,
            _currentUser,
            now,
            cancellationToken,
            new SalarySyncOptions
            {
                Assignment = assignment
            });
    }

    private async Task<PayrollStructureTotals> CalculateTotalsAsync(
        Guid? structureId,
        decimal basicSalary,
        CancellationToken cancellationToken)
    {
        var normalized = PayrollRequestValues.OptionalId(structureId);
        if (!normalized.HasValue)
        {
            var basic = PayrollCalculator.Round2(basicSalary);
            return new PayrollStructureTotals(basic, 0m, basic);
        }

        if (!await _db.SalaryStructures.AnyAsync(x => x.Id == normalized.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected salary structure no longer exists.");
        }

        var items = await _db.SalaryStructureItems
            .AsNoTracking()
            .Include(x => x.SalaryComponent)
            .Where(x => x.SalaryStructureId == normalized.Value)
            .ToListAsync(cancellationToken);
        return PayrollCalculator.CalculateStructure(items, basicSalary);
    }

    private Task<EmployeeSalaryAssignment> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.EmployeeSalaryAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .Include(x => x.SalaryStructure)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class PayrollPolicyRuleService : IPayrollPolicyRuleService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PayrollPolicyRuleService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<PayrollPolicyRuleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.PayrollPolicyRules
            .AsNoTracking()
            .Include(x => x.Branch)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<PayrollPolicyRuleDto> CreateAsync(
        PayrollPolicyRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.PayrollPolicyRules.AnyAsync(x => x.Name == name || x.Code == code, cancellationToken))
        {
            throw new ValidationAppException("A payroll policy with this name or code already exists.");
        }

        var branchId = PayrollRequestValues.OptionalId(request.BranchId);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        if (request.IsDefault)
        {
            await ClearDefaultsAsync(null, cancellationToken);
        }

        var now = _clock.UtcNow;
        var entity = new PayrollPolicyRule
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            Name = name,
            Code = code,
            BranchId = branchId,
            EffectiveFrom = request.EffectiveFrom.Date,
            WorkingDaysPerMonth = request.WorkingDaysPerMonth,
            WorkingHoursPerDay = request.WorkingHoursPerDay,
            AttendanceIntegrationEnabled = request.AttendanceIntegrationEnabled,
            AbsentDeductionEnabled = request.AbsentDeductionEnabled,
            LateGraceMinutes = request.LateGraceMinutes,
            AllowedLateCount = request.AllowedLateCount,
            LateDeductionEnabled = request.LateDeductionEnabled,
            LateDeductionAmount = PayrollCalculator.Round2(request.LateDeductionAmount),
            OvertimeEnabled = request.OvertimeEnabled,
            OvertimeRateMultiplier = request.OvertimeRateMultiplier,
            BonusIncluded = request.BonusIncluded,
            TaxEnabled = request.TaxEnabled,
            TaxPercentage = request.TaxPercentage,
            ProvidentFundEnabled = request.ProvidentFundEnabled,
            ProvidentFundEmployeePercent = request.ProvidentFundEmployeePercent,
            ProvidentFundEmployerPercent = request.ProvidentFundEmployerPercent,
            RoundOffMode = PayrollOptionValues.CanonicalOr(
                request.RoundOffMode, PayrollOptionValues.RoundOffModes, "None"),
            IsDefault = request.IsDefault,
            IsActive = request.IsActive,
            Description = PayrollText.Clean(request.Description),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.PayrollPolicyRules.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        PayrollPolicyRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.PayrollPolicyRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollPolicyRule), id);

        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.PayrollPolicyRules.AnyAsync(
                x => x.Id != id && (x.Name == name || x.Code == code), cancellationToken))
        {
            throw new ValidationAppException("A payroll policy with this name or code already exists.");
        }

        var branchId = PayrollRequestValues.OptionalId(request.BranchId);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        if (request.IsDefault)
        {
            await ClearDefaultsAsync(id, cancellationToken);
        }

        entity.Name = name;
        entity.Code = code;
        entity.BranchId = branchId;
        entity.EffectiveFrom = request.EffectiveFrom.Date;
        entity.WorkingDaysPerMonth = request.WorkingDaysPerMonth;
        entity.WorkingHoursPerDay = request.WorkingHoursPerDay;
        entity.AttendanceIntegrationEnabled = request.AttendanceIntegrationEnabled;
        entity.AbsentDeductionEnabled = request.AbsentDeductionEnabled;
        entity.LateGraceMinutes = request.LateGraceMinutes;
        entity.AllowedLateCount = request.AllowedLateCount;
        entity.LateDeductionEnabled = request.LateDeductionEnabled;
        entity.LateDeductionAmount = PayrollCalculator.Round2(request.LateDeductionAmount);
        entity.OvertimeEnabled = request.OvertimeEnabled;
        entity.OvertimeRateMultiplier = request.OvertimeRateMultiplier;
        entity.BonusIncluded = request.BonusIncluded;
        entity.TaxEnabled = request.TaxEnabled;
        entity.TaxPercentage = request.TaxPercentage;
        entity.ProvidentFundEnabled = request.ProvidentFundEnabled;
        entity.ProvidentFundEmployeePercent = request.ProvidentFundEmployeePercent;
        entity.ProvidentFundEmployerPercent = request.ProvidentFundEmployerPercent;
        entity.RoundOffMode = PayrollOptionValues.CanonicalOr(
            request.RoundOffMode, PayrollOptionValues.RoundOffModes, "None");
        entity.IsDefault = request.IsDefault;
        entity.IsActive = request.IsActive;
        entity.Description = PayrollText.Clean(request.Description);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.PayrollPolicyRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollPolicyRule), id);
        _db.PayrollPolicyRules.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ClearDefaultsAsync(Guid? excludeId, CancellationToken cancellationToken)
    {
        var others = await _db.PayrollPolicyRules
            .Where(x => x.IsDefault && (excludeId == null || x.Id != excludeId.Value))
            .ToListAsync(cancellationToken);
        foreach (var other in others)
        {
            other.IsDefault = false;
        }
    }

    private Task<PayrollPolicyRule> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.PayrollPolicyRules
            .AsNoTracking()
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
