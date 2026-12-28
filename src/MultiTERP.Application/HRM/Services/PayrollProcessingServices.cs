using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.Common;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class PayrollRunQueries
{
    public static async Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        IApplicationDbContext db,
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        var query = db.PayrollRuns
            .AsNoTracking()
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

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase))
        {
            if (PayrollOptionValues.TryCanonicalize(status, PayrollOptionValues.RunStatuses, out var canonical))
            {
                query = query.Where(x => x.Status == canonical);
            }
        }

        var rows = await query
            .OrderByDescending(x => x.PayYear)
            .ThenByDescending(x => x.PayMonth)
            .ThenByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public static async Task<IReadOnlyList<PayrollRunLineDto>> GetLinesAsync(
        IApplicationDbContext db,
        Guid? runId,
        CancellationToken cancellationToken)
    {
        var query = db.PayrollRunLines
            .AsNoTracking()
            .Include(x => x.PayrollRun)
            .AsQueryable();

        if (PayrollRequestValues.OptionalId(runId) is Guid run)
        {
            query = query.Where(x => x.PayrollRunId == run);
        }

        var rows = await query
            .OrderByDescending(x => x.PayrollRun!.PayYear)
            .ThenByDescending(x => x.PayrollRun!.PayMonth)
            .ThenBy(x => x.EmployeeNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

}

public sealed class PayrollProcessingService : IPayrollProcessingService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PayrollProcessingService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default) =>
        PayrollRunQueries.GetRunsAsync(_db, status, payYear, payMonth, branchId, cancellationToken);

    public async Task<PayrollRunDto?> GetRunAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.PayrollRuns
            .AsNoTracking()
            .Include(x => x.Branch)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity?.ToDto();
    }

    public Task<IReadOnlyList<PayrollRunLineDto>> GetLinesAsync(
        Guid? runId,
        CancellationToken cancellationToken = default) =>
        PayrollRunQueries.GetLinesAsync(_db, runId, cancellationToken);

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<PayrollRunDto> CreateRunAsync(
        PayrollRunRequest request,
        CancellationToken cancellationToken = default)
    {
        var branchId = PayrollRequestValues.OptionalId(request.BranchId);
        if (branchId.HasValue &&
            !await _db.Branches.AnyAsync(x => x.Id == branchId.Value, cancellationToken))
        {
            throw new ValidationAppException("The selected company / branch no longer exists.");
        }

        var year = request.PayYear;
        var month = request.PayMonth;
        var prefix = $"PR-{year}{month:00}-";
        var sequence = await _db.PayrollRuns.CountAsync(x => x.RunNo.StartsWith(prefix), cancellationToken) + 1;
        string runNo;
        do
        {
            runNo = $"{prefix}{sequence:000}";
            sequence++;
        } while (await _db.PayrollRuns.IgnoreQueryFilters().AnyAsync(x => x.RunNo == runNo, cancellationToken));

        var now = _clock.UtcNow;
        var monthName = new DateTime(year, month, 1).ToString("MMMM yyyy");
        var entity = new PayrollRun
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            RunNo = runNo,
            Title = string.IsNullOrWhiteSpace(request.Title) ? $"Payroll - {monthName}" : request.Title.Trim(),
            PayYear = year,
            PayMonth = month,
            PayDate = request.PayDate == default ? now.Date : request.PayDate.Date,
            BranchId = branchId,
            PayFrequency = PayrollOptionValues.CanonicalOr(
                request.PayFrequency, PayrollOptionValues.PayFrequencies, "Monthly"),
            Status = "Draft",
            Notes = PayrollText.Clean(request.Notes),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.PayrollRuns.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task<PayrollRunDto> ProcessRunAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var run = await _db.PayrollRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollRun), id);
        if (!string.Equals(run.Status, "Draft", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(run.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException(
                "Only draft or rejected payroll runs can be processed.");
        }

        var year = run.PayYear;
        var month = run.PayMonth;
        var periodStart = new DateTime(year, month, 1);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);

        var assignments = await _db.EmployeeSalaryAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.DesignationRecord)
            .Include(x => x.Branch)
            .Include(x => x.SalaryStructure)
            .ThenInclude(x => x!.Items)
            .ThenInclude(x => x.SalaryComponent)
            .Where(x => x.Status == "Active" &&
                        x.EffectiveFrom <= periodEnd &&
                        (run.BranchId == null ||
                         x.BranchId == run.BranchId ||
                         x.Employee!.BranchId == run.BranchId))
            .OrderBy(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);

        var latestAssignments = assignments
            .GroupBy(x => x.EmployeeId)
            .Select(g => g.OrderByDescending(x => x.EffectiveFrom)
                .ThenByDescending(x => x.CreationTime)
                .First())
            .Where(x => x.Employee != null)
            .OrderBy(x => x.Employee!.EmployeeNo)
            .ToList();

        if (latestAssignments.Count == 0)
        {
            throw new ValidationAppException(
                "No active employee salary assignments were found for this pay period and company / branch.");
        }

        var policies = await _db.PayrollPolicyRules
            .AsNoTracking()
            .Where(x => x.IsActive &&
                        x.EffectiveFrom <= run.PayDate &&
                        (x.BranchId == null || x.BranchId == run.BranchId))
            .ToListAsync(cancellationToken);
        var policy = policies
                        .OrderByDescending(x => x.BranchId != null)
                        .ThenByDescending(x => x.IsDefault)
                        .FirstOrDefault()
                    ?? new PayrollPolicyRule
                    {
                        WorkingDaysPerMonth = 26m,
                        WorkingHoursPerDay = 8m,
                        AbsentDeductionEnabled = true,
                        OvertimeEnabled = true,
                        OvertimeRateMultiplier = 1.5m,
                        BonusIncluded = true,
                        RoundOffMode = "None"
                    };

        var employeeIds = latestAssignments.Select(x => x.EmployeeId).ToList();
        var inputs = await _db.PayrollInputs
            .AsNoTracking()
            .Where(x => x.PayYear == year && x.PayMonth == month && employeeIds.Contains(x.EmployeeId))
            .ToListAsync(cancellationToken);
        var inputsByEmployee = inputs.GroupBy(x => x.EmployeeId).ToDictionary(g => g.Key, g => g.Last());

        List<BonusIncentiveEntry> bonuses = policy.BonusIncluded
            ? await _db.BonusIncentiveEntries
                .AsNoTracking()
                .Where(x => x.PayYear == year &&
                            x.PayMonth == month &&
                            x.Status == "Approved" &&
                            employeeIds.Contains(x.EmployeeId))
                .ToListAsync(cancellationToken)
            : [];

        var deductions = await _db.PayrollDeductionAdjustments
            .AsNoTracking()
            .Where(x => x.PayYear == year &&
                        x.PayMonth == month &&
                        x.Status == "Approved" &&
                        employeeIds.Contains(x.EmployeeId))
            .ToListAsync(cancellationToken);

        var existingLines = await _db.PayrollRunLines
            .Where(x => x.PayrollRunId == run.Id)
            .ToListAsync(cancellationToken);
        _db.PayrollRunLines.RemoveRange(existingLines);

        var now = _clock.UtcNow;
        var tenantId = run.TenantId;
        var lines = new List<PayrollRunLine>();

        foreach (var assignment in latestAssignments)
        {
            var employee = assignment.Employee!;
            var basic = PayrollCalculator.Round2(assignment.BasicSalary);
            var items = assignment.SalaryStructure?.Items;
            var calculated = PayrollCalculator.CalculateItems(items, basic);

            var earnings = new List<PayrollBreakdownItemDto>
            {
                new("Basic Salary", basic)
            };
            var deductionItems = new List<PayrollBreakdownItemDto>();

            foreach (var item in calculated)
            {
                if (string.Equals(item.ComponentType, "Deduction", StringComparison.OrdinalIgnoreCase))
                {
                    deductionItems.Add(new PayrollBreakdownItemDto(item.Name, item.Amount));
                }
                else
                {
                    earnings.Add(new PayrollBreakdownItemDto(item.Name, item.Amount));
                }
            }

            var structureEarnings = calculated
                .Where(x => !string.Equals(x.ComponentType, "Deduction", StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.Amount);
            var structureGross = PayrollCalculator.Round2(basic + structureEarnings);
            var totalEarnings = structureGross;

            inputsByEmployee.TryGetValue(employee.Id, out var input);
            var workingDays = input is { WorkingDays: > 0 } ? input.WorkingDays : policy.WorkingDaysPerMonth;
            var presentDays = input?.PresentDays ?? workingDays;
            var paidLeaveDays = input?.PaidLeaveDays ?? 0m;
            var absentDays = input?.AbsentDays ?? 0m;
            var overtimeHours = input?.OvertimeHours ?? 0m;
            var lateCount = input?.LateCount ?? 0;

            var lopAmount = 0m;
            if (policy.AbsentDeductionEnabled && absentDays > 0m && workingDays > 0m)
            {
                lopAmount = PayrollCalculator.Round2(basic / workingDays * absentDays);
                if (lopAmount > 0m)
                {
                    deductionItems.Add(new PayrollBreakdownItemDto("Loss of Pay", lopAmount));
                }
            }

            var overtimeAmount = 0m;
            if (policy.OvertimeEnabled && overtimeHours > 0m && workingDays > 0m && policy.WorkingHoursPerDay > 0m)
            {
                var hourlyRate = basic / (workingDays * policy.WorkingHoursPerDay);
                overtimeAmount = PayrollCalculator.Round2(hourlyRate * policy.OvertimeRateMultiplier * overtimeHours);
                if (overtimeAmount > 0m)
                {
                    earnings.Add(new PayrollBreakdownItemDto("Overtime", overtimeAmount));
                    totalEarnings = PayrollCalculator.Round2(totalEarnings + overtimeAmount);
                }
            }

            var bonusAmount = 0m;
            foreach (var bonus in bonuses.Where(x => x.EmployeeId == employee.Id))
            {
                var amount = PayrollCalculator.Round2(bonus.Amount);
                if (amount <= 0m)
                {
                    continue;
                }

                bonusAmount += amount;
                earnings.Add(new PayrollBreakdownItemDto(
                    string.IsNullOrWhiteSpace(bonus.Title) ? bonus.EntryType : bonus.Title,
                    amount));
            }

            totalEarnings = PayrollCalculator.Round2(totalEarnings + bonusAmount);

            var otherDeductionAmount = 0m;
            foreach (var deduction in deductions.Where(x => x.EmployeeId == employee.Id))
            {
                var amount = PayrollCalculator.Round2(deduction.Amount);
                if (amount <= 0m)
                {
                    continue;
                }

                otherDeductionAmount += amount;
                deductionItems.Add(new PayrollBreakdownItemDto(
                    string.IsNullOrWhiteSpace(deduction.Description)
                        ? deduction.DeductionType
                        : deduction.Description,
                    amount));
            }

            otherDeductionAmount = PayrollCalculator.Round2(otherDeductionAmount);

            if (policy.LateDeductionEnabled &&
                policy.LateDeductionAmount > 0m &&
                lateCount > policy.AllowedLateCount)
            {
                var lateAmount = PayrollCalculator.Round2(
                    policy.LateDeductionAmount * (lateCount - policy.AllowedLateCount));
                if (lateAmount > 0m)
                {
                    deductionItems.Add(new PayrollBreakdownItemDto("Late Attendance", lateAmount));
                }
            }

            var taxAmount = 0m;
            if (policy.TaxEnabled && policy.TaxPercentage > 0m && totalEarnings > 0m)
            {
                taxAmount = PayrollCalculator.Round2(totalEarnings * policy.TaxPercentage / 100m);
                if (taxAmount > 0m)
                {
                    deductionItems.Add(new PayrollBreakdownItemDto("Income Tax", taxAmount));
                }
            }

            var pfEmployee = 0m;
            var pfEmployer = 0m;
            if (policy.ProvidentFundEnabled)
            {
                pfEmployee = PayrollCalculator.Round2(basic * policy.ProvidentFundEmployeePercent / 100m);
                pfEmployer = PayrollCalculator.Round2(basic * policy.ProvidentFundEmployerPercent / 100m);
                if (pfEmployee > 0m)
                {
                    deductionItems.Add(new PayrollBreakdownItemDto("Provident Fund (Employee)", pfEmployee));
                }
            }

            var totalDeductions = PayrollCalculator.Round2(deductionItems.Sum(x => x.Amount));
            var netPay = PayrollCalculator.ApplyRoundOff(
                totalEarnings - totalDeductions, policy.RoundOffMode);

            lines.Add(new PayrollRunLine
            {
                TenantId = tenantId,
                PayrollRunId = run.Id,
                EmployeeId = employee.Id,
                EmployeeNo = employee.EmployeeNo,
                EmployeeName = PayrollText.EmployeeName(employee),
                DepartmentName = employee.Department?.Name,
                BranchName = assignment.Branch?.Name ?? employee.Branch?.Name,
                DesignationName = employee.DesignationRecord?.Name ?? employee.Designation,
                BasicSalary = basic,
                StructureGross = structureGross,
                TotalEarnings = totalEarnings,
                TotalDeductions = totalDeductions,
                NetPay = netPay,
                WorkingDays = workingDays,
                PresentDays = presentDays,
                PaidLeaveDays = paidLeaveDays,
                AbsentDays = absentDays,
                OvertimeHours = overtimeHours,
                OvertimeAmount = overtimeAmount,
                BonusAmount = bonusAmount,
                LopAmount = lopAmount,
                OtherDeductionAmount = otherDeductionAmount,
                TaxAmount = taxAmount,
                ProvidentFundAmount = pfEmployee,
                EmployerPfAmount = pfEmployer,
                IsVerified = false,
                EarningBreakdownJson = PayrollJson.WriteBreakdown(earnings),
                DeductionBreakdownJson = PayrollJson.WriteBreakdown(deductionItems),
                CreationTime = now,
                CreatorId = _currentUser.UserId,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
        }

        _db.PayrollRunLines.AddRange(lines);

        run.EmployeeCount = lines.Count;
        run.GrossTotal = PayrollCalculator.Round2(lines.Sum(x => x.TotalEarnings));
        run.DeductionTotal = PayrollCalculator.Round2(lines.Sum(x => x.TotalDeductions));
        run.NetTotal = PayrollCalculator.Round2(lines.Sum(x => x.NetPay));
        run.EmployerCost = PayrollCalculator.Round2(
            lines.Sum(x => x.TotalEarnings + x.EmployerPfAmount));
        run.Status = "Processed";
        run.ProcessedBy = _currentUser.UserId;
        run.ProcessedAt = now;
        run.ReviewedBy = null;
        run.ReviewedAt = null;
        run.ReviewRemarks = null;
        run.ApprovedBy = null;
        run.ApprovedAt = null;
        run.ApprovalRemarks = null;
        run.PaymentMethod = null;
        run.PaymentReference = null;
        run.DisbursedBy = null;
        run.DisbursedAt = null;
        PayrollAudit.MarkUpdated(run, _currentUser, now);

        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(run.Id, cancellationToken)).ToDto();
    }

    public async Task DeleteRunAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var run = await _db.PayrollRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollRun), id);
        if (!string.Equals(run.Status, "Draft", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(run.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException(
                "Only draft or rejected payroll runs can be deleted.");
        }

        var lines = await _db.PayrollRunLines
            .Where(x => x.PayrollRunId == id)
            .ToListAsync(cancellationToken);
        _db.PayrollRunLines.RemoveRange(lines);
        _db.PayrollRuns.Remove(run);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private Task<PayrollRun> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.PayrollRuns
            .AsNoTracking()
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class PayrollReviewService : IPayrollReviewService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PayrollReviewService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default) =>
        PayrollRunQueries.GetRunsAsync(_db, status, payYear, payMonth, branchId, cancellationToken);

    public Task<IReadOnlyList<PayrollRunLineDto>> GetLinesAsync(
        Guid? runId,
        CancellationToken cancellationToken = default) =>
        PayrollRunQueries.GetLinesAsync(_db, runId, cancellationToken);

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<PayrollRunDto> VerifyAsync(
        Guid id,
        PayrollDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var run = await _db.PayrollRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollRun), id);
        if (!string.Equals(run.Status, "Processed", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException(
                "Only processed payroll runs can be reviewed and verified.");
        }

        var now = _clock.UtcNow;
        var remarks = PayrollText.Clean(request.Remarks);
        run.Status = "Reviewed";
        run.ReviewedBy = _currentUser.UserId;
        run.ReviewedAt = now;
        run.ReviewRemarks = remarks;
        PayrollAudit.MarkUpdated(run, _currentUser, now);

        var lines = await _db.PayrollRunLines
            .Where(x => x.PayrollRunId == id)
            .ToListAsync(cancellationToken);
        foreach (var line in lines)
        {
            line.IsVerified = true;
            line.VerifiedBy = _currentUser.UserId;
            line.VerifiedAt = now;
            PayrollAudit.MarkUpdated(line, _currentUser, now);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(id, cancellationToken)).ToDto();
    }

    private Task<PayrollRun> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.PayrollRuns
            .AsNoTracking()
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class PayrollApprovalService : IPayrollApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PayrollApprovalService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default) =>
        PayrollRunQueries.GetRunsAsync(_db, status, payYear, payMonth, branchId, cancellationToken);

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public Task<PayrollRunDto> ApproveAsync(
        Guid id,
        PayrollDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: true, cancellationToken);

    public Task<PayrollRunDto> RejectAsync(
        Guid id,
        PayrollDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, approve: false, cancellationToken);

    private async Task<PayrollRunDto> DecideAsync(
        Guid id,
        PayrollDecisionRequest decision,
        bool approve,
        CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollRun), id);
        if (!string.Equals(run.Status, "Reviewed", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException(
                "Only reviewed payroll runs can be approved or rejected.");
        }

        var now = _clock.UtcNow;
        run.Status = approve ? "Approved" : "Rejected";
        run.ApprovedBy = _currentUser.UserId;
        run.ApprovedAt = now;
        run.ApprovalRemarks = PayrollText.Clean(decision.Remarks);
        PayrollAudit.MarkUpdated(run, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(id, cancellationToken)).ToDto();
    }

    private Task<PayrollRun> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.PayrollRuns
            .AsNoTracking()
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class PayrollDisbursementService : IPayrollDisbursementService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public PayrollDisbursementService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default) =>
        PayrollRunQueries.GetRunsAsync(_db, status, payYear, payMonth, branchId, cancellationToken);

    public Task<IReadOnlyList<PayrollRunLineDto>> GetLinesAsync(
        Guid? runId,
        CancellationToken cancellationToken = default) =>
        PayrollRunQueries.GetLinesAsync(_db, runId, cancellationToken);

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);

    public async Task<PayrollRunDto> DisburseAsync(
        Guid id,
        PayrollDisbursementRequest request,
        CancellationToken cancellationToken = default)
    {
        var run = await _db.PayrollRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PayrollRun), id);
        if (!string.Equals(run.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException(
                "Only approved payroll runs can be marked as disbursed.");
        }

        var now = _clock.UtcNow;
        run.Status = "Disbursed";
        run.PaymentMethod = PayrollOptionValues.CanonicalOr(
            request.PaymentMethod, PayrollOptionValues.PaymentMethods, "Bank Transfer");
        run.PaymentReference = PayrollText.Clean(request.PaymentReference, 100);
        run.DisbursedBy = _currentUser.UserId;
        run.DisbursedAt = now;
        PayrollAudit.MarkUpdated(run, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);

        var entity = await _db.PayrollRuns
            .AsNoTracking()
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
        return entity.ToDto();
    }
}
