using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeePromotionService : IEmployeePromotionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeePromotionService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeePromotionDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await QueryPromotions()
            .AsNoTracking()
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<EmployeePromotionDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await QueryPromotions().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public Task<EmployeeMovementLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        EmployeeLifecycleLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeePromotionDto> CreateAsync(
        EmployeePromotionRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);
        await EnsureReferencesAsync(request, cancellationToken);
        FillMissingFrom(request, employee);

        var now = _clock.UtcNow;
        var entity = new EmployeePromotion
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        entity.Apply(request);
        await ApplyToEmployeeAsync(employee, request, now, cancellationToken);

        _db.EmployeePromotions.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return (await GetAsync(entity.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeePromotionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeePromotions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeePromotion), id);

        var previousEmployeeId = entity.EmployeeId;
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);
        await EnsureReferencesAsync(request, cancellationToken);

        var now = _clock.UtcNow;
        if (previousEmployeeId != request.EmployeeId)
        {
            await RestoreEmployeeAsync(previousEmployeeId, entity, now, cancellationToken);
            FillMissingFrom(request, employee);
        }
        else
        {
            PreserveFrom(entity, request);
        }

        entity.Apply(request);
        entity.LastModificationTime = now;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await ApplyToEmployeeAsync(employee, request, now, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeePromotions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeePromotion), id);

        var now = _clock.UtcNow;
        await RestoreEmployeeAsync(entity.EmployeeId, entity, now, cancellationToken);
        _db.EmployeePromotions.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<EmployeePromotion> QueryPromotions() =>
        _db.EmployeePromotions
            .Include(x => x.Employee)
            .Include(x => x.FromDesignation)
            .Include(x => x.ToDesignation)
            .Include(x => x.FromJobGrade)
            .Include(x => x.ToJobGrade);

    private async Task<Employee> GetEmployeeAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
        ?? throw new ValidationAppException("Select a valid employee.");

    private async Task EnsureReferencesAsync(EmployeePromotionRequest request, CancellationToken cancellationToken)
    {
        if (request.ToDesignationId.HasValue &&
            !await _db.Designations.AnyAsync(x => x.Id == request.ToDesignationId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected designation no longer exists.");
        }

        if (request.ToJobGradeId.HasValue &&
            !await _db.JobGrades.AnyAsync(x => x.Id == request.ToJobGradeId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected job grade no longer exists.");
        }
    }

    private static void FillMissingFrom(EmployeePromotionRequest request, Employee employee)
    {
        request.FromDesignationId ??= employee.DesignationId;
        request.FromJobGradeId ??= employee.JobGradeId;
        request.PreviousSalary ??= employee.MonthlySalary;
    }

    private static void PreserveFrom(EmployeePromotion entity, EmployeePromotionRequest request)
    {
        request.FromDesignationId ??= entity.FromDesignationId;
        request.FromJobGradeId ??= entity.FromJobGradeId;
        request.PreviousSalary ??= entity.PreviousSalary;
    }

    private async Task RestoreEmployeeAsync(
        Guid employeeId,
        EmployeePromotion promotion,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);
        if (employee is null)
        {
            return;
        }

        employee.DesignationId = promotion.FromDesignationId;
        employee.Designation = promotion.FromDesignationId.HasValue
            ? await _db.Designations
                .Where(x => x.Id == promotion.FromDesignationId.Value)
                .Select(x => x.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;
        employee.JobGradeId = promotion.FromJobGradeId;
        if (promotion.PreviousSalary.HasValue)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                promotion.PreviousSalary,
                _currentUser,
                now,
                cancellationToken);
        }
        else
        {
            employee.MonthlySalary = null;
        }

        employee.LastModificationTime = now;
        employee.LastModifierId = _currentUser.UserId;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    private async Task ApplyToEmployeeAsync(
        Employee employee,
        EmployeePromotionRequest request,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (request.ToDesignationId.HasValue)
        {
            employee.DesignationId = request.ToDesignationId;
            employee.Designation = await _db.Designations
                .Where(x => x.Id == request.ToDesignationId.Value)
                .Select(x => x.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (request.ToJobGradeId.HasValue)
        {
            employee.JobGradeId = request.ToJobGradeId;
        }

        if (request.NewSalary.HasValue)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                request.NewSalary,
                _currentUser,
                now,
                cancellationToken);
        }

        employee.LastModificationTime = now;
        employee.LastModifierId = _currentUser.UserId;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }
}
