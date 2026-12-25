using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Application.Reporting;

public sealed class SalarySheetReportProvider : IReportProvider
{
    private readonly ISalarySheetService _salarySheet;

    public SalarySheetReportProvider(ISalarySheetService salarySheet)
    {
        _salarySheet = salarySheet;
    }

    public string Key => PageKeys.HrmSalarySheet;
    public string PageKey => PageKeys.HrmSalarySheet;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var payYear = query.GetInt("payYear");
        var payMonth = query.GetInt("payMonth");
        var branchId = query.GetGuid("branchId");
        var employeeId = query.GetGuid("employeeId");
        var runId = query.GetGuid("runId");
        var status = query.GetString("status");

        var rows = await _salarySheet.GetAllAsync(
            payYear, payMonth, branchId, employeeId, runId, status, cancellationToken);
        var lookups = await _salarySheet.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.75f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.35f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 0.95f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 0.95f),
            new ReportColumn("runNo", "Run", ReportColumnType.Text, 0.85f),
            new ReportColumn("payPeriod", "Pay period", ReportColumnType.Text, 0.85f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f),
            new ReportColumn("basicSalary", "Basic", ReportColumnType.Number, 0.72f),
            new ReportColumn("totalEarnings", "Earnings", ReportColumnType.Number, 0.78f),
            new ReportColumn("totalDeductions", "Deductions", ReportColumnType.Number, 0.78f),
            new ReportColumn("netPay", "Net pay", ReportColumnType.Number, 0.82f),
            new ReportColumn("workingDays", "Working", ReportColumnType.Quantity, 0.55f),
            new ReportColumn("presentDays", "Present", ReportColumnType.Quantity, 0.55f),
            new ReportColumn("absentDays", "Absent", ReportColumnType.Quantity, 0.55f),
            new ReportColumn("overtimeHours", "OT hours", ReportColumnType.Quantity, 0.58f),
            new ReportColumn("overtimeAmount", "OT amount", ReportColumnType.Number, 0.72f),
            new ReportColumn("bonusAmount", "Bonus", ReportColumnType.Number, 0.66f),
            new ReportColumn("lopAmount", "Loss of pay", ReportColumnType.Number, 0.72f),
            new ReportColumn("otherDeductionAmount", "Other ded.", ReportColumnType.Number, 0.72f),
            new ReportColumn("taxAmount", "Tax", ReportColumnType.Number, 0.66f),
            new ReportColumn("providentFundAmount", "PF employee", ReportColumnType.Number, 0.72f),
            new ReportColumn("employerPfAmount", "PF employer", ReportColumnType.Number, 0.72f),
            new ReportColumn("isVerified", "Verified", ReportColumnType.Text, 0.55f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.RunNo),
            ReportFormatting.Text(ReportFormatting.PayPeriod(row.PayMonth, row.PayYear)),
            ReportFormatting.Text(row.RunStatus),
            ReportFormatting.Amount(row.BasicSalary),
            ReportFormatting.Amount(row.TotalEarnings),
            ReportFormatting.Amount(row.TotalDeductions),
            ReportFormatting.Amount(row.NetPay),
            ReportFormatting.Quantity(row.WorkingDays),
            ReportFormatting.Quantity(row.PresentDays),
            ReportFormatting.Quantity(row.AbsentDays),
            ReportFormatting.Quantity(row.OvertimeHours),
            ReportFormatting.Amount(row.OvertimeAmount),
            ReportFormatting.Amount(row.BonusAmount),
            ReportFormatting.Amount(row.LopAmount),
            ReportFormatting.Amount(row.OtherDeductionAmount),
            ReportFormatting.Amount(row.TaxAmount),
            ReportFormatting.Amount(row.ProvidentFundAmount),
            ReportFormatting.Amount(row.EmployerPfAmount),
            ReportFormatting.Text(row.IsVerified ? "Yes" : "No")
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Pay year", payYear is > 0 ? payYear.Value.ToString() : "All years"),
            new("Pay month", payMonth is > 0 ? ReportFormatting.MonthName(payMonth.Value) : "All months"),
            new("Company / branch", BranchLabel(lookups, branchId)),
            new("Employee", EmployeeLabel(lookups, employeeId)),
            new("Run status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Salary Sheet",
            Subtitle = "Processed salary lines with earnings, deductions, attendance inputs and net pay.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }

    private static string BranchLabel(PayrollLookupsDto lookups, Guid? branchId)
    {
        if (branchId is not Guid id)
        {
            return "All companies";
        }

        var branch = lookups.Branches.FirstOrDefault(item => item.Id == id);
        return branch is null ? "Selected company" : branch.Name;
    }

    private static string EmployeeLabel(PayrollLookupsDto lookups, Guid? employeeId)
    {
        if (employeeId is not Guid id)
        {
            return "All employees";
        }

        var employee = lookups.Employees.FirstOrDefault(item => item.Id == id);
        return employee is null ? "Selected employee" : $"{employee.EmployeeNo} - {employee.Name}";
    }
}

public sealed class EmployeePayslipReportProvider : IReportProvider
{
    private readonly IEmployeePayslipService _payslips;

    public EmployeePayslipReportProvider(IEmployeePayslipService payslips)
    {
        _payslips = payslips;
    }

    public string Key => PageKeys.HrmEmployeePayslip;
    public string PageKey => PageKeys.HrmEmployeePayslip;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var payYear = query.GetInt("payYear");
        var payMonth = query.GetInt("payMonth");
        var branchId = query.GetGuid("branchId");
        var employeeId = query.GetGuid("employeeId");
        var runId = query.GetGuid("runId");

        var rows = await _payslips.GetAllAsync(
            payYear, payMonth, branchId, employeeId, runId, cancellationToken);
        var lookups = await _payslips.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.8f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.35f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("runNo", "Run", ReportColumnType.Text, 0.9f),
            new ReportColumn("payPeriod", "Pay period", ReportColumnType.Text, 0.9f),
            new ReportColumn("componentType", "Type", ReportColumnType.Text, 0.7f),
            new ReportColumn("componentName", "Component", ReportColumnType.Text, 1.25f),
            new ReportColumn("amount", "Amount", ReportColumnType.Number, 0.85f),
            new ReportColumn("totalEarnings", "Total earnings", ReportColumnType.Number, 0.9f),
            new ReportColumn("totalDeductions", "Total deductions", ReportColumnType.Number, 0.9f),
            new ReportColumn("netPay", "Net pay", ReportColumnType.Number, 0.85f),
            new ReportColumn("isVerified", "Verified", ReportColumnType.Text, 0.6f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.RunNo),
            ReportFormatting.Text(ReportFormatting.PayPeriod(row.PayMonth, row.PayYear)),
            ReportFormatting.Text(row.ComponentType),
            ReportFormatting.Text(row.ComponentName),
            ReportFormatting.Amount(row.Amount),
            ReportFormatting.Amount(row.TotalEarnings),
            ReportFormatting.Amount(row.TotalDeductions),
            ReportFormatting.Amount(row.NetPay),
            ReportFormatting.Text(row.IsVerified ? "Yes" : "No")
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Pay year", payYear is > 0 ? payYear.Value.ToString() : "All years"),
            new("Pay month", payMonth is > 0 ? ReportFormatting.MonthName(payMonth.Value) : "All months"),
            new("Company / branch", BranchLabel(lookups, branchId)),
            new("Employee", EmployeeLabel(lookups, employeeId))
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Employee Payslip",
            Subtitle = "Employee-wise payslip earnings, deductions and net pay by pay period.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }

    private static string BranchLabel(PayrollLookupsDto lookups, Guid? branchId)
    {
        if (branchId is not Guid id)
        {
            return "All companies";
        }

        var branch = lookups.Branches.FirstOrDefault(item => item.Id == id);
        return branch is null ? "Selected company" : branch.Name;
    }

    private static string EmployeeLabel(PayrollLookupsDto lookups, Guid? employeeId)
    {
        if (employeeId is not Guid id)
        {
            return "All employees";
        }

        var employee = lookups.Employees.FirstOrDefault(item => item.Id == id);
        return employee is null ? "Selected employee" : $"{employee.EmployeeNo} - {employee.Name}";
    }
}

public sealed class PayrollSummaryReportProvider : IReportProvider
{
    private readonly IPayrollSummaryService _summary;

    public PayrollSummaryReportProvider(IPayrollSummaryService summary)
    {
        _summary = summary;
    }

    public string Key => PageKeys.HrmPayrollSummary;
    public string PageKey => PageKeys.HrmPayrollSummary;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var payYear = query.GetInt("payYear");
        var payMonth = query.GetInt("payMonth");
        var branchId = query.GetGuid("branchId");
        var status = query.GetString("status");

        var rows = await _summary.GetAllAsync(payYear, payMonth, branchId, status, cancellationToken);
        var lookups = await _summary.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("runNo", "Run", ReportColumnType.Text, 1.0f),
            new ReportColumn("title", "Title", ReportColumnType.Text, 1.2f),
            new ReportColumn("payPeriod", "Pay period", ReportColumnType.Text, 0.9f),
            new ReportColumn("payDate", "Pay date", ReportColumnType.Text, 0.85f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 0.95f),
            new ReportColumn("employeeCount", "Employees", ReportColumnType.Integer, 0.6f),
            new ReportColumn("grossTotal", "Gross", ReportColumnType.Number, 0.85f),
            new ReportColumn("deductionTotal", "Deductions", ReportColumnType.Number, 0.85f),
            new ReportColumn("netTotal", "Net", ReportColumnType.Number, 0.85f),
            new ReportColumn("employerCost", "Employer cost", ReportColumnType.Number, 0.9f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f),
            new ReportColumn("workflow", "Workflow trail", ReportColumnType.Text, 1.9f),
            new ReportColumn("payment", "Payment", ReportColumnType.Text, 1.3f)
        };

        var reportRows = rows.Select(row =>
        {
            var trail = new List<string>();
            if (row.ProcessedAt.HasValue)
            {
                trail.Add($"Processed {ReportFormatting.Date(row.ProcessedAt)}");
            }
            if (row.ReviewedAt.HasValue)
            {
                trail.Add($"Reviewed {ReportFormatting.Date(row.ReviewedAt)}");
            }
            if (row.ApprovedAt.HasValue)
            {
                trail.Add($"Approved {ReportFormatting.Date(row.ApprovedAt)}");
            }
            if (row.DisbursedAt.HasValue)
            {
                trail.Add($"Disbursed {ReportFormatting.Date(row.DisbursedAt)}");
            }

            var payment = string.Join(
                " - ",
                new[] { row.PaymentMethod, row.PaymentReference }
                    .Where(value => !string.IsNullOrWhiteSpace(value)));

            return (IReadOnlyList<ReportCell>)
            [
                ReportFormatting.Text(row.RunNo),
                ReportFormatting.Text(row.Title),
                ReportFormatting.Text(ReportFormatting.PayPeriod(row.PayMonth, row.PayYear)),
                ReportFormatting.Text(ReportFormatting.Date(row.PayDate)),
                ReportFormatting.Text(string.IsNullOrWhiteSpace(row.BranchName) ? "All companies" : row.BranchName),
                ReportFormatting.Integer(row.EmployeeCount),
                ReportFormatting.Amount(row.GrossTotal),
                ReportFormatting.Amount(row.DeductionTotal),
                ReportFormatting.Amount(row.NetTotal),
                ReportFormatting.Amount(row.EmployerCost),
                ReportFormatting.Text(row.Status),
                ReportFormatting.Text(trail.Count == 0 ? "-" : string.Join(" | ", trail)),
                ReportFormatting.Text(string.IsNullOrWhiteSpace(payment) ? "-" : payment)
            ];
        }).ToList();

        var branchLabel = "All companies";
        if (branchId is Guid branch)
        {
            branchLabel = lookups.Branches.FirstOrDefault(item => item.Id == branch)?.Name ?? "Selected company";
        }

        var filters = new List<ReportFilter>
        {
            new("Pay year", payYear is > 0 ? payYear.Value.ToString() : "All years"),
            new("Pay month", payMonth is > 0 ? ReportFormatting.MonthName(payMonth.Value) : "All months"),
            new("Company / branch", branchLabel),
            new("Run status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Payroll Summary & History",
            Subtitle = "Payroll runs with totals, approval trail and disbursement history.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}
