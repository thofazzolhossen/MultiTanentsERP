using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Application.Reporting;

internal static class BenefitsReportLabels
{
    public static string Branch(BenefitsWelfareLookupsDto lookups, Guid? branchId)
    {
        if (branchId is not Guid id)
        {
            return "All companies";
        }

        var branch = lookups.Branches.FirstOrDefault(item => item.Id == id);
        return branch is null ? "Selected company" : branch.Name;
    }

    public static string Employee(BenefitsWelfareLookupsDto lookups, Guid? employeeId)
    {
        if (employeeId is not Guid id)
        {
            return "All employees";
        }

        var employee = lookups.Employees.FirstOrDefault(item => item.Id == id);
        return employee is null ? "Selected employee" : $"{employee.EmployeeNo} - {employee.Name}";
    }

    public static string Option(IReadOnlyList<HrmOptionDto>? options, Guid? id, string fallback)
    {
        if (id is not Guid value)
        {
            return fallback;
        }

        var option = options?.FirstOrDefault(item => item.Id == value);
        return option is null ? "Selected" : option.Name;
    }
}

public sealed class EmployeeBenefitSummaryReportProvider : IReportProvider
{
    private readonly IEmployeeBenefitSummaryService _summary;

    public EmployeeBenefitSummaryReportProvider(IEmployeeBenefitSummaryService summary)
    {
        _summary = summary;
    }

    public string Key => PageKeys.HrmEmployeeBenefitSummary;
    public string PageKey => PageKeys.HrmEmployeeBenefitSummary;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var branchId = query.GetGuid("branchId");
        var benefitType = query.GetString("benefitType");
        var status = query.GetString("status");
        var search = query.GetString("search");

        var rows = await _summary.GetAllAsync(branchId, benefitType, status, search, cancellationToken);
        var lookups = await _summary.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.4f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("benefitCount", "Benefits", ReportColumnType.Integer, 0.6f),
            new ReportColumn("activeBenefitCount", "Active", ReportColumnType.Integer, 0.55f),
            new ReportColumn("benefitTypes", "Benefit types", ReportColumnType.Text, 1.7f),
            new ReportColumn("employerContribution", "Employer contribution", ReportColumnType.Number, 0.95f),
            new ReportColumn("employeeContribution", "Employee contribution", ReportColumnType.Number, 0.95f),
            new ReportColumn("coverageAmount", "Coverage", ReportColumnType.Number, 0.9f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Integer(row.BenefitCount),
            ReportFormatting.Integer(row.ActiveBenefitCount),
            ReportFormatting.Text(row.BenefitTypes),
            ReportFormatting.Amount(row.EmployerContribution),
            ReportFormatting.Amount(row.EmployeeContribution),
            ReportFormatting.Amount(row.CoverageAmount)
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Benefit type", string.IsNullOrWhiteSpace(benefitType) ? "All types" : benefitType),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status),
            new("Search", string.IsNullOrWhiteSpace(search) ? "All employees" : search)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Employee Benefit Summary",
            Subtitle = "Employee-wise summary of benefit assignments and insurance coverage with contributions.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}

public sealed class BonusReportProvider : IReportProvider
{
    private readonly IFestivalBonusService _bonuses;

    public BonusReportProvider(IFestivalBonusService bonuses)
    {
        _bonuses = bonuses;
    }

    public string Key => PageKeys.HrmBonusReport;
    public string PageKey => PageKeys.HrmBonusReport;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var bonusYear = query.GetInt("bonusYear");
        var branchId = query.GetGuid("branchId");
        var employeeId = query.GetGuid("employeeId");
        var status = query.GetString("status");

        var rows = await _bonuses.GetAllAsync(bonusYear, branchId, employeeId, status, cancellationToken);
        var lookups = await _bonuses.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.4f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("festivalName", "Festival", ReportColumnType.Text, 1.2f),
            new ReportColumn("bonusYear", "Bonus year", ReportColumnType.Integer, 0.65f),
            new ReportColumn("bonusSetupName", "Bonus setup", ReportColumnType.Text, 1.2f),
            new ReportColumn("basicSalary", "Basic salary", ReportColumnType.Number, 0.9f),
            new ReportColumn("bonusAmount", "Bonus amount", ReportColumnType.Number, 0.9f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f),
            new ReportColumn("paymentDate", "Payment date", ReportColumnType.Text, 0.85f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.FestivalName),
            ReportFormatting.Integer(row.BonusYear),
            ReportFormatting.Text(row.BonusSetupName),
            ReportFormatting.Amount(row.BasicSalary),
            ReportFormatting.Amount(row.BonusAmount),
            ReportFormatting.Text(row.Status),
            ReportFormatting.Text(ReportFormatting.Date(row.PaymentDate))
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Bonus year", bonusYear is > 0 ? bonusYear.Value.ToString() : "All years"),
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Employee", BenefitsReportLabels.Employee(lookups, employeeId)),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Bonus Report",
            Subtitle = "Festival bonus entries with base salary, bonus amount, approval and payment status.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}

public sealed class ProvidentFundReportProvider : IReportProvider
{
    private readonly IEmployeePfContributionService _contributions;

    public ProvidentFundReportProvider(IEmployeePfContributionService contributions)
    {
        _contributions = contributions;
    }

    public string Key => PageKeys.HrmProvidentFundReport;
    public string PageKey => PageKeys.HrmProvidentFundReport;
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
        var status = query.GetString("status");

        var rows = await _contributions.GetAllAsync(
            payYear, payMonth, branchId, employeeId, status, cancellationToken);
        var lookups = await _contributions.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.4f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("pfSetup", "PF setup", ReportColumnType.Text, 1.2f),
            new ReportColumn("period", "Period", ReportColumnType.Text, 0.85f),
            new ReportColumn("basicSalary", "Basic salary", ReportColumnType.Number, 0.9f),
            new ReportColumn("employeeContribution", "Employee contribution", ReportColumnType.Number, 0.95f),
            new ReportColumn("employerContribution", "Employer contribution", ReportColumnType.Number, 0.95f),
            new ReportColumn("interestAmount", "Interest", ReportColumnType.Number, 0.8f),
            new ReportColumn("totalContribution", "Total", ReportColumnType.Number, 0.9f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.7f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.ProvidentFundSetupName),
            ReportFormatting.Text(ReportFormatting.PayPeriod(row.PayMonth, row.PayYear)),
            ReportFormatting.Amount(row.BasicSalary),
            ReportFormatting.Amount(row.EmployeeContribution),
            ReportFormatting.Amount(row.EmployerContribution),
            ReportFormatting.Amount(row.InterestAmount),
            ReportFormatting.Amount(row.TotalContribution),
            ReportFormatting.Text(row.Status)
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Pay year", payYear is > 0 ? payYear.Value.ToString() : "All years"),
            new("Pay month", payMonth is > 0 ? ReportFormatting.MonthName(payMonth.Value) : "All months"),
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Employee", BenefitsReportLabels.Employee(lookups, employeeId)),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Provident Fund Report",
            Subtitle = "Monthly employee and employer provident fund contributions with interest and totals.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}

public sealed class GratuityReportProvider : IReportProvider
{
    private readonly IGratuitySettlementService _settlements;

    public GratuityReportProvider(IGratuitySettlementService settlements)
    {
        _settlements = settlements;
    }

    public string Key => PageKeys.HrmGratuityReport;
    public string PageKey => PageKeys.HrmGratuityReport;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var status = query.GetString("status");
        var branchId = query.GetGuid("branchId");
        var employeeId = query.GetGuid("employeeId");

        var rows = await _settlements.GetAllAsync(status, branchId, employeeId, cancellationToken);
        var lookups = await _settlements.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.4f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("settlementDate", "Settlement date", ReportColumnType.Text, 0.85f),
            new ReportColumn("calculationAmount", "Calculated gratuity", ReportColumnType.Number, 0.9f),
            new ReportColumn("settledAmount", "Settled amount", ReportColumnType.Number, 0.9f),
            new ReportColumn("paymentMethod", "Payment method", ReportColumnType.Text, 0.9f),
            new ReportColumn("referenceNo", "Reference", ReportColumnType.Text, 1.0f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(ReportFormatting.Date(row.SettlementDate)),
            ReportFormatting.Amount(row.CalculationAmount ?? 0m),
            ReportFormatting.Amount(row.SettledAmount),
            ReportFormatting.Text(row.PaymentMethod),
            ReportFormatting.Text(row.ReferenceNo),
            ReportFormatting.Text(row.Status)
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Employee", BenefitsReportLabels.Employee(lookups, employeeId)),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Gratuity Report",
            Subtitle = "Employee gratuity settlements with calculated amount, payment details and status.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}

public sealed class EmployeeLoanReportProvider : IReportProvider
{
    private readonly IEmployeeLoanApplicationService _loans;

    public EmployeeLoanReportProvider(IEmployeeLoanApplicationService loans)
    {
        _loans = loans;
    }

    public string Key => PageKeys.HrmEmployeeLoanReport;
    public string PageKey => PageKeys.HrmEmployeeLoanReport;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var status = query.GetString("status");
        var branchId = query.GetGuid("branchId");
        var loanType = query.GetString("loanType");

        var rows = await _loans.GetAllAsync(status, branchId, loanType, cancellationToken);
        var lookups = await _loans.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("loanNo", "Loan No", ReportColumnType.Text, 0.9f),
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.35f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("loanType", "Loan type", ReportColumnType.Text, 0.8f),
            new ReportColumn("loanAmount", "Loan amount", ReportColumnType.Number, 0.9f),
            new ReportColumn("installmentCount", "Installments", ReportColumnType.Integer, 0.7f),
            new ReportColumn("monthlyInstallment", "Monthly installment", ReportColumnType.Number, 0.9f),
            new ReportColumn("interestRatePercent", "Interest %", ReportColumnType.Number, 0.7f),
            new ReportColumn("applicationDate", "Application date", ReportColumnType.Text, 0.85f),
            new ReportColumn("totalRecovered", "Recovered", ReportColumnType.Number, 0.85f),
            new ReportColumn("outstandingAmount", "Outstanding", ReportColumnType.Number, 0.85f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.LoanNo),
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.LoanType),
            ReportFormatting.Amount(row.LoanAmount),
            ReportFormatting.Integer(row.InstallmentCount),
            ReportFormatting.Amount(row.MonthlyInstallment),
            ReportFormatting.Amount(row.InterestRatePercent),
            ReportFormatting.Text(ReportFormatting.Date(row.ApplicationDate)),
            ReportFormatting.Amount(row.TotalRecovered),
            ReportFormatting.Amount(row.OutstandingAmount),
            ReportFormatting.Text(row.Status)
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Loan type", string.IsNullOrWhiteSpace(loanType) ? "All types" : loanType),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Employee Loan Report",
            Subtitle = "Employee loan applications with installment terms, recovery and outstanding balances.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}

public sealed class InsuranceReportProvider : IReportProvider
{
    private readonly IInsuranceReportService _report;

    public InsuranceReportProvider(IInsuranceReportService report)
    {
        _report = report;
    }

    public string Key => PageKeys.HrmInsuranceReport;
    public string PageKey => PageKeys.HrmInsuranceReport;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var branchId = query.GetGuid("branchId");
        var policyId = query.GetGuid("policyId");
        var status = query.GetString("status");
        var search = query.GetString("search");

        var rows = await _report.GetAllAsync(branchId, policyId, status, search, cancellationToken);
        var lookups = await _report.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("enrollmentNo", "Enrollment No", ReportColumnType.Text, 0.9f),
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.35f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("policyName", "Policy", ReportColumnType.Text, 1.2f),
            new ReportColumn("policyType", "Policy type", ReportColumnType.Text, 0.9f),
            new ReportColumn("providerName", "Provider", ReportColumnType.Text, 1.0f),
            new ReportColumn("enrollmentDate", "Enrollment date", ReportColumnType.Text, 0.85f),
            new ReportColumn("effectiveFrom", "Effective from", ReportColumnType.Text, 0.85f),
            new ReportColumn("effectiveTo", "Effective to", ReportColumnType.Text, 0.85f),
            new ReportColumn("coverageAmount", "Coverage", ReportColumnType.Number, 0.9f),
            new ReportColumn("employeeContribution", "Employee contribution", ReportColumnType.Number, 0.9f),
            new ReportColumn("employerContribution", "Employer contribution", ReportColumnType.Number, 0.9f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f),
            new ReportColumn("claimCount", "Claims", ReportColumnType.Integer, 0.6f),
            new ReportColumn("claimAmount", "Claim amount", ReportColumnType.Number, 0.85f),
            new ReportColumn("approvedAmount", "Approved amount", ReportColumnType.Number, 0.85f),
            new ReportColumn("settledAmount", "Settled amount", ReportColumnType.Number, 0.85f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.EnrollmentNo),
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.PolicyName),
            ReportFormatting.Text(row.PolicyType),
            ReportFormatting.Text(row.ProviderName),
            ReportFormatting.Text(ReportFormatting.Date(row.EnrollmentDate)),
            ReportFormatting.Text(ReportFormatting.Date(row.EffectiveFrom)),
            ReportFormatting.Text(ReportFormatting.Date(row.EffectiveTo)),
            ReportFormatting.Amount(row.CoverageAmount),
            ReportFormatting.Amount(row.EmployeeContribution),
            ReportFormatting.Amount(row.EmployerContribution),
            ReportFormatting.Text(row.Status),
            ReportFormatting.Integer(row.ClaimCount),
            ReportFormatting.Amount(row.ClaimAmount),
            ReportFormatting.Amount(row.ApprovedAmount),
            ReportFormatting.Amount(row.SettledAmount)
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Insurance policy", BenefitsReportLabels.Option(lookups.InsurancePolicies, policyId, "All policies")),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status),
            new("Search", string.IsNullOrWhiteSpace(search) ? "All employees" : search)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Insurance Report",
            Subtitle = "Employee insurance enrollments with policy details, contributions and claim totals.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}

public sealed class MedicalClaimReportProvider : IReportProvider
{
    private readonly IMedicalClaimReportService _report;

    public MedicalClaimReportProvider(IMedicalClaimReportService report)
    {
        _report = report;
    }

    public string Key => PageKeys.HrmMedicalClaimReport;
    public string PageKey => PageKeys.HrmMedicalClaimReport;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var claimYear = query.GetInt("claimYear");
        var branchId = query.GetGuid("branchId");
        var employeeId = query.GetGuid("employeeId");
        var benefitId = query.GetGuid("benefitId");
        var status = query.GetString("status");

        var rows = await _report.GetAllAsync(
            claimYear, branchId, employeeId, benefitId, status, cancellationToken);
        var lookups = await _report.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("claimNo", "Claim No", ReportColumnType.Text, 0.9f),
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.35f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("benefitName", "Benefit", ReportColumnType.Text, 1.1f),
            new ReportColumn("claimDate", "Claim date", ReportColumnType.Text, 0.85f),
            new ReportColumn("treatmentDate", "Treatment date", ReportColumnType.Text, 0.85f),
            new ReportColumn("claimType", "Claim type", ReportColumnType.Text, 0.85f),
            new ReportColumn("providerName", "Provider", ReportColumnType.Text, 1.0f),
            new ReportColumn("patientName", "Patient", ReportColumnType.Text, 1.0f),
            new ReportColumn("claimAmount", "Claim amount", ReportColumnType.Number, 0.9f),
            new ReportColumn("approvedAmount", "Approved amount", ReportColumnType.Number, 0.9f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f),
            new ReportColumn("paymentReference", "Payment reference", ReportColumnType.Text, 1.0f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.ClaimNo),
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.BenefitName),
            ReportFormatting.Text(ReportFormatting.Date(row.ClaimDate)),
            ReportFormatting.Text(ReportFormatting.Date(row.TreatmentDate)),
            ReportFormatting.Text(row.ClaimType),
            ReportFormatting.Text(row.ProviderName),
            ReportFormatting.Text(row.PatientName),
            ReportFormatting.Amount(row.ClaimAmount),
            ReportFormatting.Amount(row.ApprovedAmount),
            ReportFormatting.Text(row.Status),
            ReportFormatting.Text(row.PaymentReference)
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Claim year", claimYear is > 0 ? claimYear.Value.ToString() : "All years"),
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Employee", BenefitsReportLabels.Employee(lookups, employeeId)),
            new("Medical benefit", BenefitsReportLabels.Option(lookups.MedicalBenefits, benefitId, "All benefits")),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Medical Claim Report",
            Subtitle = "Employee medical claims with treatment details, approved amounts and payment status.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}

public sealed class WelfareExpenseReportProvider : IReportProvider
{
    private readonly IWelfareExpenseReportService _report;

    public WelfareExpenseReportProvider(IWelfareExpenseReportService report)
    {
        _report = report;
    }

    public string Key => PageKeys.HrmWelfareExpenseReport;
    public string PageKey => PageKeys.HrmWelfareExpenseReport;
    public string ModuleKey => ModuleKeys.Hrm;

    public async Task<ReportDocument> BuildAsync(
        ReportQuery query,
        ReportBuildContext context,
        CancellationToken cancellationToken = default)
    {
        var year = query.GetInt("year");
        var branchId = query.GetGuid("branchId");
        var employeeId = query.GetGuid("employeeId");
        var fundId = query.GetGuid("fundId");
        var status = query.GetString("status");

        var rows = await _report.GetAllAsync(year, branchId, employeeId, fundId, status, cancellationToken);
        var lookups = await _report.GetLookupsAsync(cancellationToken);

        var columns = new[]
        {
            new ReportColumn("requestNo", "Request No", ReportColumnType.Text, 0.9f),
            new ReportColumn("employeeNo", "Employee No", ReportColumnType.Text, 0.85f),
            new ReportColumn("employeeName", "Employee", ReportColumnType.Text, 1.35f),
            new ReportColumn("department", "Department", ReportColumnType.Text, 1.0f),
            new ReportColumn("branch", "Company", ReportColumnType.Text, 1.0f),
            new ReportColumn("fundName", "Fund", ReportColumnType.Text, 1.2f),
            new ReportColumn("assistanceType", "Assistance type", ReportColumnType.Text, 1.0f),
            new ReportColumn("requestDate", "Request date", ReportColumnType.Text, 0.85f),
            new ReportColumn("requestedAmount", "Requested amount", ReportColumnType.Number, 0.9f),
            new ReportColumn("approvedAmount", "Approved amount", ReportColumnType.Number, 0.9f),
            new ReportColumn("status", "Status", ReportColumnType.Text, 0.75f),
            new ReportColumn("disbursedAt", "Disbursed date", ReportColumnType.Text, 0.85f),
            new ReportColumn("paymentMethod", "Payment method", ReportColumnType.Text, 0.9f),
            new ReportColumn("paymentReference", "Payment reference", ReportColumnType.Text, 1.0f)
        };

        var reportRows = rows.Select(row => (IReadOnlyList<ReportCell>)
        [
            ReportFormatting.Text(row.RequestNo),
            ReportFormatting.Text(row.EmployeeNo),
            ReportFormatting.Text(row.EmployeeName),
            ReportFormatting.Text(row.DepartmentName),
            ReportFormatting.Text(row.BranchName),
            ReportFormatting.Text(row.FundName),
            ReportFormatting.Text(row.AssistanceType),
            ReportFormatting.Text(ReportFormatting.Date(row.RequestDate)),
            ReportFormatting.Amount(row.RequestedAmount),
            ReportFormatting.Amount(row.ApprovedAmount),
            ReportFormatting.Text(row.Status),
            ReportFormatting.Text(ReportFormatting.Date(row.DisbursedAt)),
            ReportFormatting.Text(row.PaymentMethod),
            ReportFormatting.Text(row.PaymentReference)
        ]).ToList();

        var filters = new List<ReportFilter>
        {
            new("Request year", year is > 0 ? year.Value.ToString() : "All years"),
            new("Company / branch", BenefitsReportLabels.Branch(lookups, branchId)),
            new("Employee", BenefitsReportLabels.Employee(lookups, employeeId)),
            new("Welfare fund", BenefitsReportLabels.Option(lookups.WelfareFunds, fundId, "All funds")),
            new("Status", string.IsNullOrWhiteSpace(status) ? "All statuses" : status)
        };

        return new ReportDocument
        {
            Key = Key,
            Title = "Welfare Expense Report",
            Subtitle = "Employee welfare assistance requests with approved amounts, disbursement and status.",
            TenantName = context.TenantName,
            GeneratedBy = context.UserName,
            GeneratedAt = context.GeneratedAtUtc,
            Filters = filters,
            Columns = columns,
            Rows = reportRows
        };
    }
}
