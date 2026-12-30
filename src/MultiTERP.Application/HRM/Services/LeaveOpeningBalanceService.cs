using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveOpeningBalanceService : ILeaveOpeningBalanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public LeaveOpeningBalanceService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<LeaveOpeningBalanceDto>> GetAllAsync(
        int? leaveYear,
        Guid? employeeId,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveOpeningBalances
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.LeaveType)
            .AsQueryable();

        if (leaveYear.HasValue)
        {
            query = query.Where(x => x.LeaveYear == leaveYear.Value);
        }

        if (employeeId.HasValue && employeeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        if (leaveTypeId.HasValue && leaveTypeId.Value != Guid.Empty)
        {
            query = query.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        query = OrganizationScopeFilter.Apply(
            query,
            branchIds,
            departmentIds,
            sectionIds,
            OrganizationScopeFilter.Combine(employeeId, employeeIds));

        var rows = await query
            .OrderByDescending(x => x.LeaveYear)
            .ThenBy(x => x.Employee!.EmployeeNo)
            .ThenBy(x => x.LeaveType!.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<LeaveOpeningBalanceMatrixDto> GetMatrixAsync(
        int? leaveYear,
        Guid? leaveTypeId,
        Guid[]? branchIds = null,
        Guid[]? departmentIds = null,
        Guid[]? sectionIds = null,
        Guid[]? employeeIds = null,
        CancellationToken cancellationToken = default)
    {
        var yearSettings = await _db.LeaveYearSettings
            .AsNoTracking()
            .OrderByDescending(x => x.Year)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var defaultYear = yearSettings
            .Where(x => x.IsCurrent && x.IsActive)
            .OrderByDescending(x => x.Year)
            .Select(x => (int?)x.Year)
            .FirstOrDefault()
            ?? yearSettings
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.Year)
                .Select(x => (int?)x.Year)
                .FirstOrDefault()
            ?? yearSettings
                .OrderByDescending(x => x.Year)
                .Select(x => (int?)x.Year)
                .FirstOrDefault()
            ?? 0;

        LeaveYearSetting? yearSetting = null;
        if (leaveYear is >= 2000 and <= 2100)
        {
            yearSetting = yearSettings.FirstOrDefault(x => x.Year == leaveYear.Value);
        }
        else if (!leaveYear.HasValue && defaultYear > 0)
        {
            yearSetting = yearSettings.FirstOrDefault(x => x.Year == defaultYear);
        }

        if (yearSetting is null)
        {
            return new LeaveOpeningBalanceMatrixDto(
                0,
                [],
                [],
                null,
                false,
                defaultYear);
        }

        var year = yearSetting.Year;
        var nextSetting = yearSettings
            .Where(x => x.Year > year)
            .OrderBy(x => x.Year)
            .FirstOrDefault();

        var employeeQuery = _db.Employees
            .AsNoTracking()
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .Include(x => x.Section)
            .Include(x => x.DesignationRecord)
            .AsQueryable();
        employeeQuery = OrganizationScopeFilter.Apply(
            employeeQuery,
            branchIds,
            departmentIds,
            sectionIds,
            employeeIds);

        var employees = await employeeQuery
            .OrderBy(x => x.EmployeeNo)
            .ToListAsync(cancellationToken);

        var typeQuery = _db.LeaveTypes.AsNoTracking().AsQueryable();
        if (leaveTypeId.HasValue && leaveTypeId.Value != Guid.Empty)
        {
            typeQuery = typeQuery.Where(x => x.Id == leaveTypeId.Value);
        }

        var leaveTypes = await typeQuery
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var policies = await _db.LeavePolicies
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var employeeIdList = employees.Select(x => x.Id).ToList();
        var openings = employeeIdList.Count == 0
            ? []
            : await _db.LeaveOpeningBalances
                .AsNoTracking()
                .Where(x => x.LeaveYear == year && employeeIdList.Contains(x.EmployeeId))
                .ToListAsync(cancellationToken);

        var openingLookup = openings
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.LastModificationTime ?? x.CreationTime).First());

        var columns = leaveTypes
            .Select(x => new LeaveOpeningBalanceMatrixColumnDto(x.Id, x.Name, x.Code))
            .ToList();

        var rows = employees
            .Select(employee => new LeaveOpeningBalanceMatrixRowDto(
                employee.Id,
                employee.EmployeeNo,
                LeaveMappings.EmployeeName(employee),
                employee.Branch?.Name,
                employee.Department?.Name,
                leaveTypes
                    .Select(leaveType =>
                    {
                        openingLookup.TryGetValue((employee.Id, leaveType.Id), out var opening);
                        return new LeaveOpeningBalanceMatrixCellDto(
                            opening?.Id,
                            leaveType.Id,
                            opening?.OpeningDays ?? 0m,
                            LeavePolicyResolver.ResolveAnnualEntitlementForEmployee(
                                leaveType.Id,
                                year,
                                policies,
                                employee),
                            opening?.Remarks);
                    })
                    .ToList(),
                employee.Section?.Name,
                employee.DesignationRecord?.Name ?? employee.Designation))
            .ToList();

        return new LeaveOpeningBalanceMatrixDto(
            year,
            columns,
            rows,
            yearSetting.Name,
            yearSetting.IsClosed,
            defaultYear,
            nextSetting?.Year,
            nextSetting?.Name);
    }

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        LeaveLookups.BuildAsync(_db, cancellationToken, configuredYearsOnly: true);

    public async Task<LeaveOpeningBalanceDto> CreateAsync(
        LeaveOpeningBalanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var yearSetting = await EnsureValidAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new LeaveOpeningBalance
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = request.EmployeeId,
            LeaveTypeId = request.LeaveTypeId,
            LeaveYearSettingId = yearSetting.Id,
            LeaveYear = request.LeaveYear,
            OpeningDays = request.OpeningDays,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.LeaveOpeningBalances.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        LeaveOpeningBalanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveOpeningBalances.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveOpeningBalance), id);

        var yearSetting = await EnsureValidAsync(request, id, cancellationToken);

        entity.EmployeeId = request.EmployeeId;
        entity.LeaveTypeId = request.LeaveTypeId;
        entity.LeaveYearSettingId = yearSetting.Id;
        entity.LeaveYear = request.LeaveYear;
        entity.OpeningDays = request.OpeningDays;
        entity.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        entity.ApplyOrganizationScope(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LeaveOpeningBalances.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(LeaveOpeningBalance), id);

        _db.LeaveOpeningBalances.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<LeaveOpeningBalanceMatrixSaveResultDto> SaveMatrixAsync(
        LeaveOpeningBalanceMatrixSaveRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ValidationAppException("No opening balance entries were supplied.");
        }

        if (request.LeaveYear < 2000 || request.LeaveYear > 2100)
        {
            throw new ValidationAppException("Leave year must be between 2000 and 2100.");
        }

        var yearSetting = await _db.LeaveYearSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Year == request.LeaveYear, cancellationToken)
            ?? throw new ValidationAppException(
                $"Leave year {request.LeaveYear} is not configured in Leave Year Selection.");

        var cells = request.Cells ?? [];
        if (cells.Count == 0)
        {
            return new LeaveOpeningBalanceMatrixSaveResultDto(0, 0, 0);
        }

        if (cells.Any(x => x.EmployeeId == Guid.Empty || x.LeaveTypeId == Guid.Empty))
        {
            throw new ValidationAppException("Select an employee and leave type for every opening balance entry.");
        }

        var duplicate = cells
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new ValidationAppException("Duplicate opening balance entries were supplied for the same employee and leave type.");
        }

        var employeeIds = cells.Select(x => x.EmployeeId).Distinct().ToList();
        var leaveTypeIds = cells.Select(x => x.LeaveTypeId).Distinct().ToList();

        var employees = await _db.Employees
            .AsNoTracking()
            .Where(x => employeeIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var leaveTypes = await _db.LeaveTypes
            .AsNoTracking()
            .Where(x => leaveTypeIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var policies = await _db.LeavePolicies
            .AsNoTracking()
            .Where(x => leaveTypeIds.Contains(x.LeaveTypeId))
            .ToListAsync(cancellationToken);

        foreach (var cell in cells)
        {
            if (!employees.TryGetValue(cell.EmployeeId, out var employee))
            {
                throw new ValidationAppException("The selected employee no longer exists.");
            }

            if (!leaveTypes.TryGetValue(cell.LeaveTypeId, out var leaveType))
            {
                throw new ValidationAppException("The selected leave type no longer exists.");
            }

            if (cell.OpeningDays < 0m || cell.OpeningDays > 365m)
            {
                throw new ValidationAppException("Opening days must be between 0 and 365.");
            }

            var entitled = LeavePolicyResolver.ResolveAnnualEntitlementForEmployee(
                cell.LeaveTypeId,
                request.LeaveYear,
                policies,
                employee);
            if (cell.OpeningDays > entitled)
            {
                throw new ValidationAppException(
                    $"Opening days for {employee.EmployeeNo} ({leaveType.Name}) cannot exceed the applicable leave policy entitlement of {entitled.ToString("0.##", CultureInfo.InvariantCulture)} day(s).");
            }
        }

        var existingRows = await _db.LeaveOpeningBalances
            .Where(x => x.LeaveYear == request.LeaveYear &&
                        employeeIds.Contains(x.EmployeeId) &&
                        leaveTypeIds.Contains(x.LeaveTypeId))
            .ToListAsync(cancellationToken);
        var existingLookup = existingRows
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .ToDictionary(g => g.Key, g => g.First());

        var now = _clock.UtcNow;
        var created = 0;
        var updated = 0;

        foreach (var cell in cells)
        {
            var employee = employees[cell.EmployeeId];
            var remarks = cell.Remarks is null
                ? null
                : string.IsNullOrWhiteSpace(cell.Remarks) ? null : cell.Remarks.Trim();

            if (existingLookup.TryGetValue((cell.EmployeeId, cell.LeaveTypeId), out var existing))
            {
                var remarksChanged = cell.Remarks is not null && existing.Remarks != remarks;
                if (existing.OpeningDays == cell.OpeningDays && !remarksChanged)
                {
                    continue;
                }

                existing.OpeningDays = cell.OpeningDays;
                if (cell.Remarks is not null)
                {
                    existing.Remarks = remarks;
                }

                existing.LeaveYearSettingId ??= yearSetting.Id;
                existing.LastModificationTime = now;
                existing.LastModifierId = _currentUser.UserId;
                existing.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                updated++;
                continue;
            }

            if (cell.OpeningDays <= 0m)
            {
                continue;
            }

            _db.LeaveOpeningBalances.Add(new LeaveOpeningBalance
            {
                TenantId = _currentUser.TenantId ?? Guid.Empty,
                EmployeeId = cell.EmployeeId,
                LeaveTypeId = cell.LeaveTypeId,
                LeaveYearSettingId = yearSetting.Id,
                LeaveYear = request.LeaveYear,
                OpeningDays = cell.OpeningDays,
                Remarks = remarks,
                BranchId = employee.BranchId,
                DepartmentId = employee.DepartmentId,
                SectionId = employee.SectionId,
                CreationTime = now,
                CreatorId = _currentUser.UserId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
            created++;
        }

        if (created > 0 || updated > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return new LeaveOpeningBalanceMatrixSaveResultDto(created + updated, created, updated);
    }

    public async Task<LeaveOpeningBalanceCopyResultDto> CopyToNextYearAsync(
        LeaveOpeningBalanceCopyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ValidationAppException("Select a leave year to copy opening balances from.");
        }

        if (request.SourceYear < 2000 || request.SourceYear > 2100)
        {
            throw new ValidationAppException("Leave year must be between 2000 and 2100.");
        }

        var yearSettings = await _db.LeaveYearSettings
            .AsNoTracking()
            .OrderBy(x => x.Year)
            .ToListAsync(cancellationToken);

        var sourceSetting = yearSettings.FirstOrDefault(x => x.Year == request.SourceYear)
            ?? throw new ValidationAppException(
                $"Leave year {request.SourceYear} is not configured in Leave Year Selection.");

        int targetYear;
        if (request.TargetYear.HasValue)
        {
            targetYear = request.TargetYear.Value;
            if (targetYear <= request.SourceYear)
            {
                throw new ValidationAppException(
                    "Opening balances can only be copied to a later leave year configured in Leave Year Selection.");
            }
        }
        else
        {
            var nextYear = yearSettings
                .Where(x => x.Year > request.SourceYear)
                .Select(x => (int?)x.Year)
                .FirstOrDefault()
                ?? throw new ValidationAppException(
                    "No later leave year is configured in Leave Year Selection to copy opening balances to.");
            targetYear = nextYear;
        }

        var targetSetting = yearSettings.FirstOrDefault(x => x.Year == targetYear)
            ?? throw new ValidationAppException(
                $"Leave year {targetYear} is not configured in Leave Year Selection.");

        var sourceQuery = _db.LeaveOpeningBalances
            .AsNoTracking()
            .Where(x => x.LeaveYear == request.SourceYear && x.OpeningDays > 0m);

        if (request.LeaveTypeId.HasValue && request.LeaveTypeId.Value != Guid.Empty)
        {
            sourceQuery = sourceQuery.Where(x => x.LeaveTypeId == request.LeaveTypeId.Value);
        }

        sourceQuery = OrganizationScopeFilter.Apply(
            sourceQuery,
            request.BranchIds,
            request.DepartmentIds,
            request.SectionIds,
            request.EmployeeIds);

        var rawRows = await sourceQuery.ToListAsync(cancellationToken);
        var sourceRows = rawRows
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .Select(g => g.OrderByDescending(x => x.LastModificationTime ?? x.CreationTime).First())
            .OrderBy(x => x.EmployeeId)
            .ThenBy(x => x.LeaveTypeId)
            .ToList();

        if (sourceRows.Count == 0)
        {
            return new LeaveOpeningBalanceCopyResultDto(
                request.SourceYear,
                targetYear,
                0,
                0,
                0,
                0,
                0);
        }

        var employeeIds = sourceRows.Select(x => x.EmployeeId).Distinct().ToList();
        var leaveTypeIds = sourceRows.Select(x => x.LeaveTypeId).Distinct().ToList();

        var employees = await _db.Employees
            .AsNoTracking()
            .Where(x => employeeIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var leaveTypes = await _db.LeaveTypes
            .AsNoTracking()
            .Where(x => leaveTypeIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var policies = await _db.LeavePolicies
            .AsNoTracking()
            .Where(x => leaveTypeIds.Contains(x.LeaveTypeId))
            .ToListAsync(cancellationToken);

        foreach (var row in sourceRows)
        {
            if (!employees.TryGetValue(row.EmployeeId, out var employee))
            {
                throw new ValidationAppException("One of the employees in the source leave year no longer exists.");
            }

            if (!leaveTypes.TryGetValue(row.LeaveTypeId, out var leaveType))
            {
                throw new ValidationAppException("One of the leave types in the source leave year no longer exists.");
            }

            var entitled = LeavePolicyResolver.ResolveAnnualEntitlementForEmployee(
                row.LeaveTypeId,
                targetYear,
                policies,
                employee);
            if (row.OpeningDays > entitled)
            {
                throw new ValidationAppException(
                    $"Opening days for {employee.EmployeeNo} ({leaveType.Name}) in {targetYear} cannot exceed the applicable leave policy entitlement of {entitled.ToString("0.##", CultureInfo.InvariantCulture)} day(s).");
            }
        }

        var targetRows = await _db.LeaveOpeningBalances
            .Where(x => x.LeaveYear == targetYear &&
                        employeeIds.Contains(x.EmployeeId) &&
                        leaveTypeIds.Contains(x.LeaveTypeId))
            .ToListAsync(cancellationToken);
        var targetLookup = targetRows
            .GroupBy(x => (x.EmployeeId, x.LeaveTypeId))
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.LastModificationTime ?? x.CreationTime).First());

        var now = _clock.UtcNow;
        var created = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var row in sourceRows)
        {
            var employee = employees[row.EmployeeId];
            var remarks = string.IsNullOrWhiteSpace(row.Remarks) ? null : row.Remarks.Trim();

            if (targetLookup.TryGetValue((row.EmployeeId, row.LeaveTypeId), out var existing))
            {
                if (!request.OverwriteExisting)
                {
                    skipped++;
                    continue;
                }

                if (existing.OpeningDays == row.OpeningDays && existing.Remarks == remarks)
                {
                    skipped++;
                    continue;
                }

                existing.OpeningDays = row.OpeningDays;
                existing.Remarks = remarks;
                existing.LeaveYearSettingId ??= targetSetting.Id;
                existing.LastModificationTime = now;
                existing.LastModifierId = _currentUser.UserId;
                existing.ConcurrencyStamp = Guid.NewGuid().ToString("N");
                updated++;
                continue;
            }

            _db.LeaveOpeningBalances.Add(new LeaveOpeningBalance
            {
                TenantId = _currentUser.TenantId ?? Guid.Empty,
                EmployeeId = row.EmployeeId,
                LeaveTypeId = row.LeaveTypeId,
                LeaveYearSettingId = targetSetting.Id,
                LeaveYear = targetYear,
                OpeningDays = row.OpeningDays,
                Remarks = remarks,
                BranchId = row.BranchId ?? employee.BranchId,
                DepartmentId = row.DepartmentId ?? employee.DepartmentId,
                SectionId = row.SectionId ?? employee.SectionId,
                CreationTime = now,
                CreatorId = _currentUser.UserId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
            created++;
        }

        if (created > 0 || updated > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return new LeaveOpeningBalanceCopyResultDto(
            request.SourceYear,
            targetYear,
            sourceRows.Count,
            created + updated,
            created,
            updated,
            skipped);
    }

    private async Task<LeaveYearSetting> EnsureValidAsync(
        LeaveOpeningBalanceRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var yearSetting = await _db.LeaveYearSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Year == request.LeaveYear, cancellationToken)
            ?? throw new ValidationAppException(
                $"Leave year {request.LeaveYear} is not configured in Leave Year Selection.");

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new ValidationAppException("The selected employee no longer exists.");

        var leaveType = await _db.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.LeaveTypeId, cancellationToken)
            ?? throw new ValidationAppException("The selected leave type no longer exists.");

        if (await _db.LeaveOpeningBalances.AnyAsync(
                x => (excludeId == null || x.Id != excludeId.Value) &&
                     x.EmployeeId == request.EmployeeId &&
                     x.LeaveTypeId == request.LeaveTypeId &&
                     x.LeaveYear == request.LeaveYear,
                cancellationToken))
        {
            throw new ValidationAppException(
                $"An opening balance already exists for this employee, leave type and year {request.LeaveYear}.");
        }

        var policies = await _db.LeavePolicies
            .AsNoTracking()
            .Where(x => x.LeaveTypeId == request.LeaveTypeId)
            .ToListAsync(cancellationToken);
        var entitled = LeavePolicyResolver.ResolveAnnualEntitlementForEmployee(
            request.LeaveTypeId,
            request.LeaveYear,
            policies,
            employee);
        if (request.OpeningDays > entitled)
        {
            throw new ValidationAppException(
                $"Opening days for {leaveType.Name} cannot exceed the applicable leave policy entitlement of {entitled.ToString("0.##", CultureInfo.InvariantCulture)} day(s).");
        }

        return yearSetting;
    }

    private async Task<LeaveOpeningBalance> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.LeaveOpeningBalances
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.LeaveType)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
