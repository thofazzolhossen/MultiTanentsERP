using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class PayrollReportQueries
{
    public static async Task<List<PayrollRunLine>> GetLinesAsync(
        IApplicationDbContext db,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        Guid? runId,
        string? status,
        CancellationToken cancellationToken)
    {
        var query = db.PayrollRunLines
            .AsNoTracking()
            .Include(x => x.PayrollRun)
            .AsQueryable();

        if (payYear.HasValue && payYear.Value > 0)
        {
            query = query.Where(x => x.PayrollRun!.PayYear == payYear.Value);
        }

        if (payMonth.HasValue && payMonth.Value > 0)
        {
            query = query.Where(x => x.PayrollRun!.PayMonth == payMonth.Value);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.PayrollRun!.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        if (PayrollRequestValues.OptionalId(runId) is Guid run)
        {
            query = query.Where(x => x.PayrollRunId == run);
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase) &&
            PayrollOptionValues.TryCanonicalize(status, PayrollOptionValues.RunStatuses, out var canonical))
        {
            query = query.Where(x => x.PayrollRun!.Status == canonical);
        }

        return await query
            .OrderByDescending(x => x.PayrollRun!.PayYear)
            .ThenByDescending(x => x.PayrollRun!.PayMonth)
            .ThenBy(x => x.PayrollRun!.RunNo)
            .ThenBy(x => x.EmployeeNo)
            .ToListAsync(cancellationToken);
    }
}

public sealed class SalarySheetService : ISalarySheetService
{
    private readonly IApplicationDbContext _db;

    public SalarySheetService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PayrollRunLineDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        Guid? runId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var rows = await PayrollReportQueries.GetLinesAsync(
            _db, payYear, payMonth, branchId, employeeId, runId, status, cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);
}

public sealed class EmployeePayslipService : IEmployeePayslipService
{
    private readonly IApplicationDbContext _db;

    public EmployeePayslipService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PayslipReportRowDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        Guid? runId,
        CancellationToken cancellationToken = default)
    {
        var lines = await PayrollReportQueries.GetLinesAsync(
            _db, payYear, payMonth, branchId, employeeId, runId, null, cancellationToken);

        var rows = new List<PayslipReportRowDto>();
        foreach (var line in lines)
        {
            var run = line.PayrollRun;
            if (run is null)
            {
                continue;
            }

            var earnings = PayrollJson.ReadBreakdown(line.EarningBreakdownJson);
            if (earnings.Count == 0)
            {
                earnings = [new PayrollBreakdownItemDto("Basic Salary", line.BasicSalary)];
            }

            foreach (var item in earnings)
            {
                rows.Add(new PayslipReportRowDto(
                    run.Id,
                    run.RunNo,
                    run.Title,
                    run.PayYear,
                    run.PayMonth,
                    line.EmployeeId,
                    line.EmployeeNo,
                    line.EmployeeName,
                    line.DepartmentName,
                    line.BranchName,
                    item.Name,
                    "Earning",
                    item.Amount,
                    line.TotalEarnings,
                    line.TotalDeductions,
                    line.NetPay,
                    line.IsVerified));
            }

            var deductions = PayrollJson.ReadBreakdown(line.DeductionBreakdownJson);
            foreach (var item in deductions)
            {
                rows.Add(new PayslipReportRowDto(
                    run.Id,
                    run.RunNo,
                    run.Title,
                    run.PayYear,
                    run.PayMonth,
                    line.EmployeeId,
                    line.EmployeeNo,
                    line.EmployeeName,
                    line.DepartmentName,
                    line.BranchName,
                    item.Name,
                    "Deduction",
                    item.Amount,
                    line.TotalEarnings,
                    line.TotalDeductions,
                    line.NetPay,
                    line.IsVerified));
            }
        }

        return rows;
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);
}

public sealed class PayrollSummaryService : IPayrollSummaryService
{
    private readonly IApplicationDbContext _db;

    public PayrollSummaryService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PayrollRunDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.PayrollRuns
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
            !string.Equals(status.Trim(), "All", StringComparison.OrdinalIgnoreCase) &&
            PayrollOptionValues.TryCanonicalize(status, PayrollOptionValues.RunStatuses, out var canonical))
        {
            query = query.Where(x => x.Status == canonical);
        }

        var rows = await query
            .OrderByDescending(x => x.PayYear)
            .ThenByDescending(x => x.PayMonth)
            .ThenByDescending(x => x.PayDate)
            .ThenBy(x => x.RunNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        PayrollLookups.BuildAsync(_db, cancellationToken);
}
