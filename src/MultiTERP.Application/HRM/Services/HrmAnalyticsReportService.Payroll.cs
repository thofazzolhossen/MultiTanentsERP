using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.Reporting;

namespace MultiTERP.Application.HRM.Services;

public sealed partial class HrmAnalyticsReportService
{
    private (int Year, int Month, IQueryable<BankTransferProjection> Query) BuildBankTransferQuery(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var year = filter.Year is >= 1900 and <= 2999 ? filter.Year!.Value : CurrentYear;
        var month = filter.Month is >= 1 and <= 12 ? filter.Month!.Value : CurrentMonth;

        var lines = from l in _db.PayrollRunLines.AsNoTracking()
                    join r in _db.PayrollRuns.AsNoTracking() on l.PayrollRunId equals r.Id
                    join e in _db.Employees.AsNoTracking() on l.EmployeeId equals e.Id
                    where r.PayYear == year && r.PayMonth == month
                    select new BankTransferProjection
                    {
                        RunNo = r.RunNo,
                        PayYear = r.PayYear,
                        PayMonth = r.PayMonth,
                        RunStatus = r.Status,
                        PaymentMethod = r.PaymentMethod,
                        RunBranchId = r.BranchId,
                        RunBranchName = r.Branch != null ? r.Branch.Name : null,
                        LineBranchName = l.BranchName,
                        LineDepartmentName = l.DepartmentName,
                        EmployeeId = e.Id,
                        EmployeeNo = l.EmployeeNo != "" ? l.EmployeeNo : e.EmployeeNo,
                        EmployeeName = l.EmployeeName != ""
                            ? l.EmployeeName
                            : (e.FirstName + " " + e.LastName).Trim(),
                        DepartmentId = e.DepartmentId,
                        DepartmentName = e.Department != null ? e.Department.Name : null,
                        BankName = e.BankName,
                        BankAccountTitle = e.BankAccountTitle,
                        BankAccountNumber = e.BankAccountNumber,
                        BankIban = e.BankIban,
                        TotalEarnings = l.TotalEarnings,
                        TotalDeductions = l.TotalDeductions,
                        NetPay = l.NetPay
                    };

        var branchIds = CombineIds(filter.BranchId, filter.BranchIds);
        if (branchIds.Length > 0)
        {
            lines = lines.Where(x =>
                x.RunBranchId.HasValue && branchIds.Contains(x.RunBranchId.Value));
        }

        var departmentIds = CombineIds(filter.DepartmentId, filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            lines = lines.Where(x =>
                x.DepartmentId.HasValue && departmentIds.Contains(x.DepartmentId.Value));
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            PayrollOptionValues.TryCanonicalize(filter.Status, PayrollOptionValues.RunStatuses, out var status))
        {
            lines = lines.Where(x => x.RunStatus == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            lines = lines.Where(x =>
                x.EmployeeNo.Contains(term) ||
                x.EmployeeName.Contains(term) ||
                (x.BankName != null && x.BankName.Contains(term)) ||
                (x.BankAccountTitle != null && x.BankAccountTitle.Contains(term)) ||
                (x.BankAccountNumber != null && x.BankAccountNumber.Contains(term)) ||
                (x.BankIban != null && x.BankIban.Contains(term)));
        }

        return (year, month, lines);
    }

    private sealed class BankTransferProjection
    {
        public string RunNo { get; set; } = string.Empty;
        public int PayYear { get; set; }
        public int PayMonth { get; set; }
        public string RunStatus { get; set; } = string.Empty;
        public string? PaymentMethod { get; set; }
        public Guid? RunBranchId { get; set; }
        public string? RunBranchName { get; set; }
        public string? LineBranchName { get; set; }
        public string? LineDepartmentName { get; set; }
        public Guid EmployeeId { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public Guid? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public string? BankName { get; set; }
        public string? BankAccountTitle { get; set; }
        public string? BankAccountNumber { get; set; }
        public string? BankIban { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
    }

    private async Task<HrmReportPageResult> GetBankTransferPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var (_, _, query) = BuildBankTransferQuery(filter, cancellationToken);
        var total = await query.CountAsync(cancellationToken);

        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = (filter.SortBy ?? string.Empty).Trim().ToLowerInvariant();
        query = sortBy switch
        {
            "employeename" => descending
                ? query.OrderByDescending(x => x.EmployeeName)
                : query.OrderBy(x => x.EmployeeName),
            "runno" => descending
                ? query.OrderByDescending(x => x.RunNo).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.RunNo).ThenBy(x => x.EmployeeNo),
            "netpay" => descending
                ? query.OrderByDescending(x => x.NetPay).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.NetPay).ThenBy(x => x.EmployeeNo),
            "bankname" => descending
                ? query.OrderByDescending(x => x.BankName).ThenBy(x => x.EmployeeNo)
                : query.OrderBy(x => x.BankName).ThenBy(x => x.EmployeeNo),
            _ => descending
                ? query.OrderByDescending(x => x.EmployeeNo)
                : query.OrderBy(x => x.EmployeeNo)
        };

        if (!allRows)
        {
            query = query.Skip(Skip(filter)).Take(PageSize(filter));
        }

        var items = await query.ToListAsync(cancellationToken);
        var rows = items.Select(x => Row(
                ("runNo", x.RunNo),
                ("payPeriod", $"{ReportFormatting.MonthName(x.PayMonth)} {x.PayYear}"),
                ("employeeNo", x.EmployeeNo),
                ("employeeName", x.EmployeeName),
                ("branch", x.RunBranchName ?? x.LineBranchName ?? string.Empty),
                ("department", x.DepartmentName ?? x.LineDepartmentName ?? string.Empty),
                ("bankName", x.BankName ?? string.Empty),
                ("bankAccountTitle", x.BankAccountTitle ?? string.Empty),
                ("bankAccountNumber", x.BankAccountNumber ?? string.Empty),
                ("bankIban", x.BankIban ?? string.Empty),
                ("paymentMethod", x.PaymentMethod ?? "Bank Transfer"),
                ("totalEarnings", x.TotalEarnings),
                ("totalDeductions", x.TotalDeductions),
                ("netPay", x.NetPay),
                ("status", x.RunStatus)))
            .ToList();

        return new HrmReportPageResult(rows, total);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetBankTransferSummaryAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var (_, _, query) = BuildBankTransferQuery(filter, cancellationToken);
        var aggregate = await query
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Lines = g.Count(),
                Earnings = g.Sum(x => (decimal?)x.TotalEarnings) ?? 0m,
                NetPay = g.Sum(x => (decimal?)x.NetPay) ?? 0m,
                MissingBank = g.Count(x => x.BankAccountNumber == null || x.BankAccountNumber == "")
            })
            .FirstOrDefaultAsync(cancellationToken);
        var employees = await query.Select(x => x.EmployeeId).Distinct().CountAsync(cancellationToken);

        return Metrics(
            Metric("employees", "Employees", employees, "integer", "Employees in selected payroll period"),
            Metric("lines", "Pay lines", aggregate?.Lines ?? 0, "integer", "Payroll run lines"),
            Metric("totalEarnings", "Earnings", Math.Round(aggregate?.Earnings ?? 0m, 2), "number", "Total earnings"),
            Metric("totalNetPay", "Net pay", Math.Round(aggregate?.NetPay ?? 0m, 2), "number", "Total payable to employees"),
            Metric("missingBankDetails", "Missing bank details", aggregate?.MissingBank ?? 0, "integer", "Lines without an account number"));
    }

    private sealed class PayrollCostEmployeeRow
    {
        public int PayYear { get; set; }
        public int PayMonth { get; set; }
        public Guid? BranchId { get; set; }
        public Guid EmployeeId { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
        public decimal EmployerPf { get; set; }
    }

    private async Task<List<PayrollCostEmployeeRow>> LoadPayrollCostRowsAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var year = filter.Year is >= 1900 and <= 2999 ? filter.Year!.Value : CurrentYear;
        var month = filter.Month is >= 1 and <= 12 ? filter.Month!.Value : CurrentMonth;

        var query = from l in _db.PayrollRunLines.AsNoTracking()
                    join r in _db.PayrollRuns.AsNoTracking() on l.PayrollRunId equals r.Id
                    join e in _db.Employees.AsNoTracking() on l.EmployeeId equals e.Id
                    where r.PayYear == year && r.PayMonth == month
                    select new { Run = r, Line = l, Employee = e };

        var branchIds = CombineIds(filter.BranchId, filter.BranchIds);
        if (branchIds.Length > 0)
        {
            query = query.Where(x =>
                x.Run.BranchId.HasValue && branchIds.Contains(x.Run.BranchId.Value));
        }

        var departmentIds = CombineIds(filter.DepartmentId, filter.DepartmentIds);
        if (departmentIds.Length > 0)
        {
            query = query.Where(x =>
                x.Employee.DepartmentId.HasValue &&
                departmentIds.Contains(x.Employee.DepartmentId.Value));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var searchBranchIds = await _db.Branches.AsNoTracking()
                .Where(x => x.Name.Contains(term) || x.Code.Contains(term))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            if (searchBranchIds.Count == 0)
            {
                return [];
            }

            query = query.Where(x =>
                x.Run.BranchId.HasValue && searchBranchIds.Contains(x.Run.BranchId.Value));
        }

        return await query
            .GroupBy(x => new
            {
                x.Run.PayYear,
                x.Run.PayMonth,
                x.Run.BranchId,
                x.Line.EmployeeId
            })
            .Select(g => new PayrollCostEmployeeRow
            {
                PayYear = g.Key.PayYear,
                PayMonth = g.Key.PayMonth,
                BranchId = g.Key.BranchId,
                EmployeeId = g.Key.EmployeeId,
                BasicSalary = g.Sum(x => x.Line.BasicSalary),
                TotalEarnings = g.Sum(x => x.Line.TotalEarnings),
                TotalDeductions = g.Sum(x => x.Line.TotalDeductions),
                NetPay = g.Sum(x => x.Line.NetPay),
                EmployerPf = g.Sum(x => x.Line.EmployerPfAmount)
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<HrmReportPageResult> GetPayrollCostSummaryPageAsync(
        HrmAnalyticsReportFilterInput filter,
        bool allRows,
        CancellationToken cancellationToken)
    {
        var employeeRows = await LoadPayrollCostRowsAsync(filter, cancellationToken);
        if (employeeRows.Count == 0)
        {
            return new HrmReportPageResult([], 0);
        }

        var org = await LoadOrgLookupsAsync(cancellationToken);
        var rows = employeeRows
            .GroupBy(x => new { x.PayYear, x.PayMonth, x.BranchId })
            .Select(g =>
            {
                var employerPf = g.Sum(x => x.EmployerPf);
                var earnings = g.Sum(x => x.TotalEarnings);
                return Row(
                    ("payPeriod", $"{ReportFormatting.MonthName(g.Key.PayMonth)} {g.Key.PayYear}"),
                    ("branch", LookupName(org.Branches, g.Key.BranchId) is { Length: > 0 } branch ? branch : "Unassigned"),
                    ("employees", g.Count()),
                    ("basicSalary", g.Sum(x => x.BasicSalary)),
                    ("totalEarnings", earnings),
                    ("totalDeductions", g.Sum(x => x.TotalDeductions)),
                    ("netPay", g.Sum(x => x.NetPay)),
                    ("employerPf", employerPf),
                    ("employerCost", earnings + employerPf));
            })
            .OrderByDescending(r => r["payPeriod"]?.ToString())
            .ThenBy(r => r["branch"]?.ToString())
            .ToList();

        return PageInMemory(rows, filter, allRows);
    }

    private async Task<IReadOnlyList<HrmReportSummaryMetric>> GetPayrollCostSummaryMetricsAsync(
        HrmAnalyticsReportFilterInput filter,
        CancellationToken cancellationToken)
    {
        var employeeRows = await LoadPayrollCostRowsAsync(filter, cancellationToken);
        var earnings = employeeRows.Sum(x => x.TotalEarnings);
        var deductions = employeeRows.Sum(x => x.TotalDeductions);
        var netPay = employeeRows.Sum(x => x.NetPay);
        var employerPf = employeeRows.Sum(x => x.EmployerPf);

        return Metrics(
            Metric("employees", "Employees", employeeRows.Select(x => x.EmployeeId).Distinct().Count(), "integer", "Employees paid in period"),
            Metric("totalEarnings", "Earnings", Math.Round(earnings, 2), "number", "Total gross earnings"),
            Metric("totalDeductions", "Deductions", Math.Round(deductions, 2), "number", "Total employee deductions"),
            Metric("netPay", "Net pay", Math.Round(netPay, 2), "number", "Total net salary"),
            Metric("employerPf", "Employer PF", Math.Round(employerPf, 2), "number", "Employer provident fund"),
            Metric("employerCost", "Employer cost", Math.Round(earnings + employerPf, 2), "number", "Earnings plus employer contributions"));
    }
}
