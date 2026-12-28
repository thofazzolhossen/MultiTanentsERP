using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Shared.Modules;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Metadata for the metadata-driven HRM analytics report pages. The shared Razor
/// view and JavaScript controller render their filters and columns from these
/// definitions, while the service and export providers use the same metadata.
/// </summary>
public static class HrmAnalyticsReportCatalog
{
    private static readonly IReadOnlyList<HrmReportOption> MonthOptions =
    [
        new("1", "January"), new("2", "February"), new("3", "March"), new("4", "April"),
        new("5", "May"), new("6", "June"), new("7", "July"), new("8", "August"),
        new("9", "September"), new("10", "October"), new("11", "November"), new("12", "December")
    ];

    private static readonly IReadOnlyList<HrmReportOption> MovementTypeOptions =
    [
        new("Transfer", "Transfer"), new("Promotion", "Promotion")
    ];

    private static readonly IReadOnlyList<HrmReportOption> TerminationTypeOptions =
    [
        new("Resignation", "Resignation"),
        new("Termination", "Termination"),
        new("Retirement", "Retirement"),
        new("Dismissal", "Dismissal"),
        new("Layoff", "Layoff"),
        new("End of Contract", "End of Contract")
    ];

    private static readonly IReadOnlyList<HrmReportOption> EmploymentStatusOptions =
    [
        new("Active", "Active"),
        new("Probation", "Probation"),
        new("Contract", "Contract"),
        new("On Leave", "On Leave"),
        new("Resigned", "Resigned"),
        new("Terminated", "Terminated"),
        new("Retired", "Retired")
    ];

    private static readonly IReadOnlyList<HrmReportOption> OvertimeTypeOptions =
    [
        new("Weekday", "Weekday"),
        new("Weekend", "Weekend"),
        new("Holiday", "Holiday")
    ];

    private static readonly IReadOnlyList<HrmReportOption> AdjustmentTypeOptions =
    [
        new("Add", "Add"),
        new("Deduct", "Deduct"),
        new("Correction", "Correction")
    ];

    private static readonly IReadOnlyList<HrmReportOption> AttendanceStatusOptions =
        AttendanceStatusValues.All.Select(status => new HrmReportOption(status, SplitLabel(status))).ToList();

    private static readonly IReadOnlyList<HrmReportOption> LeaveStatusOptions =
        LeaveStatusValues.All.Select(status => new HrmReportOption(status, status)).ToList();

    private static readonly IReadOnlyList<HrmReportOption> PayrollStatusOptions =
        PayrollOptionValues.RunStatuses.Select(status => new HrmReportOption(status, status)).ToList();

    private static readonly IReadOnlyDictionary<string, string> EmploymentStatusTones =
        new Dictionary<string, string>
        {
            ["Active"] = "success",
            ["Probation"] = "warning",
            ["Contract"] = "info",
            ["On Leave"] = "warning",
            ["Resigned"] = "muted",
            ["Terminated"] = "danger",
            ["Retired"] = "muted"
        };

    private static readonly IReadOnlyDictionary<string, string> MovementTypeTones =
        new Dictionary<string, string>
        {
            ["Transfer"] = "info",
            ["Promotion"] = "success"
        };

    private static readonly IReadOnlyDictionary<string, string> TerminationTypeTones =
        new Dictionary<string, string>
        {
            ["Resignation"] = "warning",
            ["Termination"] = "danger",
            ["Retirement"] = "muted",
            ["Dismissal"] = "danger",
            ["Layoff"] = "warning",
            ["End of Contract"] = "muted"
        };

    private static readonly IReadOnlyDictionary<string, string> YesNoTones =
        new Dictionary<string, string> { ["Yes"] = "success", ["No"] = "muted" };

    private static readonly IReadOnlyDictionary<string, string> WarningYesNoTones =
        new Dictionary<string, string> { ["Yes"] = "warning", ["No"] = "muted" };

    private static readonly IReadOnlyDictionary<string, string> AttendanceStatusTones =
        new Dictionary<string, string>
        {
            [AttendanceStatusValues.Present] = "success",
            [AttendanceStatusValues.Late] = "warning",
            [AttendanceStatusValues.HalfDay] = "warning",
            [AttendanceStatusValues.Absent] = "danger",
            [AttendanceStatusValues.Leave] = "info",
            [AttendanceStatusValues.OutOfOffice] = "info",
            [AttendanceStatusValues.Holiday] = "muted",
            [AttendanceStatusValues.WeeklyOff] = "muted",
            [AttendanceStatusValues.MissingCheckIn] = "warning",
            [AttendanceStatusValues.MissingCheckOut] = "warning"
        };

    private static readonly IReadOnlyDictionary<string, string> LeaveStatusTones =
        new Dictionary<string, string>
        {
            [LeaveStatusValues.Approved] = "success",
            [LeaveStatusValues.Pending] = "warning",
            [LeaveStatusValues.Rejected] = "danger",
            [LeaveStatusValues.Cancelled] = "muted"
        };

    private static readonly IReadOnlyDictionary<string, string> PayrollStatusTones =
        new Dictionary<string, string>
        {
            ["Draft"] = "muted",
            ["Processed"] = "info",
            ["Reviewed"] = "warning",
            ["Approved"] = "success",
            ["Rejected"] = "danger",
            ["Disbursed"] = "success"
        };

    private static readonly IReadOnlyDictionary<string, string> AdjustmentTypeTones =
        new Dictionary<string, string>
        {
            ["Add"] = "success",
            ["Deduct"] = "danger",
            ["Correction"] = "info"
        };

    private static readonly IReadOnlyList<HrmAnalyticsReportDefinition> Definitions =
    [
        new(
            PageKeys.HrmOrganizationStructureReport,
            PageKeys.HrmOrganizationStructureReport,
            "Organization Structure Report",
            "Company, department and section structure with workforce counts and monthly payroll cost.",
            [
                BranchFilter(),
                DepartmentFilter(),
                new("search", "Search", "text", Placeholder: "Branch, department or section")
            ],
            [
                new("branch", "Company / branch", "text", 1.2f),
                new("branchCode", "Branch code", "text", 0.7f),
                new("department", "Department", "text", 1.1f),
                new("departmentCode", "Dept code", "text", 0.7f),
                new("section", "Section", "text", 1.1f),
                new("sectionCode", "Section code", "text", 0.7f),
                new("employees", "Employees", "integer", 0.65f),
                new("activeEmployees", "Active", "integer", 0.6f),
                new("inactiveEmployees", "Inactive", "integer", 0.6f),
                new("averageSalary", "Avg salary", "number", 0.85f),
                new("payrollCost", "Monthly payroll cost", "number", 1.0f)
            ]),

        new(
            PageKeys.HrmEmployeeMasterReport,
            PageKeys.HrmEmployeeMasterReport,
            "Employee Master Report",
            "Complete employee master with organisation, designation, contact and salary details.",
            [
                BranchFilter(),
                DepartmentFilter(),
                EmployeeFilter(),
                new("employmentStatus", "Employment status", "select", Options: EmploymentStatusOptions, Placeholder: "All statuses"),
                SearchFilter("Employee no, name, email or designation")
            ],
            [
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.3f),
                new("email", "Email", "text", 1.25f),
                new("phoneNumber", "Phone", "text", 0.85f),
                new("branch", "Company / branch", "text", 1.0f),
                new("department", "Department", "text", 0.9f),
                new("section", "Section", "text", 0.85f),
                new("designation", "Designation", "text", 0.95f),
                new("jobGrade", "Job grade", "text", 0.7f),
                new("employeeType", "Employee type", "text", 0.75f),
                new("joinedOn", "Joined on", "date", 0.8f),
                new("employmentStatus", "Status", "badge", 0.75f, EmploymentStatusTones),
                new("monthlySalary", "Monthly salary", "number", 0.85f)
            ]),

        new(
            PageKeys.HrmEmployeeHeadcountReport,
            PageKeys.HrmEmployeeHeadcountReport,
            "Employee Headcount Report",
            "Headcount by company, department and employment status as of a selected date.",
            [
                BranchFilter(),
                DepartmentFilter(),
                new("toDate", "As of date", "date", Default: "today"),
                new("employmentStatus", "Employment status", "select", Options: EmploymentStatusOptions, Placeholder: "All statuses"),
                SearchFilter("Branch or department")
            ],
            [
                new("branch", "Company / branch", "text", 1.2f),
                new("department", "Department", "text", 1.1f),
                new("employmentStatus", "Employment status", "badge", 0.85f, EmploymentStatusTones),
                new("headcount", "Headcount", "integer", 0.65f),
                new("averageSalary", "Avg salary", "number", 0.85f),
                new("payrollCost", "Monthly payroll cost", "number", 1.0f)
            ]),

        new(
            PageKeys.HrmEmployeeMovementReport,
            PageKeys.HrmEmployeeMovementReport,
            "Employee Movement Report",
            "Employee transfers and promotions with effective dates, movement details and salary impact.",
            [
                BranchFilter(),
                DepartmentFilter(),
                EmployeeFilter(),
                new("movementType", "Movement type", "select", Options: MovementTypeOptions, Placeholder: "All movements"),
                new("fromDate", "From date", "date"),
                new("toDate", "To date", "date"),
                SearchFilter("Employee no, name, designation or reason")
            ],
            [
                new("movementDate", "Movement date", "date", 0.8f),
                new("movementType", "Type", "badge", 0.75f, MovementTypeTones),
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.95f),
                new("department", "Department", "text", 0.85f),
                new("fromValue", "From", "text", 1.2f),
                new("toValue", "To", "text", 1.2f),
                new("previousSalary", "Previous salary", "number", 0.85f),
                new("newSalary", "New salary", "number", 0.85f),
                new("salaryChange", "Salary change", "number", 0.85f),
                new("reason", "Reason", "text", 1.2f)
            ]),

        new(
            PageKeys.HrmEmployeeAttritionReport,
            PageKeys.HrmEmployeeAttritionReport,
            "Employee Attrition & Termination Report",
            "Employee terminations, resignation types, service tenure and rehire eligibility.",
            [
                BranchFilter(),
                DepartmentFilter(),
                EmployeeFilter(),
                new("terminationType", "Termination type", "select", Options: TerminationTypeOptions, Placeholder: "All types"),
                new("fromDate", "From date", "date"),
                new("toDate", "To date", "date"),
                SearchFilter("Employee no, name or reason")
            ],
            [
                new("terminationDate", "Termination date", "date", 0.8f),
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.95f),
                new("department", "Department", "text", 0.85f),
                new("designation", "Designation", "text", 0.85f),
                new("terminationType", "Type", "badge", 0.85f, TerminationTypeTones),
                new("tenureDays", "Tenure (days)", "integer", 0.7f),
                new("rehireEligible", "Rehire eligible", "badge", 0.75f, YesNoTones),
                new("reason", "Reason", "text", 1.2f),
                new("remarks", "Remarks", "text", 1.0f)
            ]),

        new(
            PageKeys.HrmDailyAttendanceRegisterReport,
            PageKeys.HrmDailyAttendanceRegisterReport,
            "Daily Attendance Register",
            "Day-wise attendance records with status, check-in/out timings, worked hours and overtime.",
            [
                BranchFilter(),
                DepartmentFilter(),
                EmployeeFilter(),
                new("fromDate", "From date", "date", Default: "startOfMonth"),
                new("toDate", "To date", "date", Default: "today"),
                new("status", "Attendance status", "select", Options: AttendanceStatusOptions, Placeholder: "All statuses"),
                SearchFilter("Employee no, name or remarks")
            ],
            [
                new("attendanceDate", "Date", "date", 0.8f),
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.9f),
                new("department", "Department", "text", 0.85f),
                new("status", "Status", "badge", 0.75f, AttendanceStatusTones),
                new("checkIn", "Check in", "text", 0.65f),
                new("checkOut", "Check out", "text", 0.65f),
                new("workHours", "Work hours", "quantity", 0.65f),
                new("overtimeHours", "OT hours", "quantity", 0.6f),
                new("isLate", "Late", "badge", 0.55f, WarningYesNoTones),
                new("isEarlyOut", "Early out", "badge", 0.6f, WarningYesNoTones),
                new("source", "Source", "text", 0.65f)
            ]),

        new(
            PageKeys.HrmMonthlyAttendanceSummaryReport,
            PageKeys.HrmMonthlyAttendanceSummaryReport,
            "Monthly Attendance Summary",
            "Employee-wise monthly attendance, working hours, overtime, late and absent days.",
            [
                BranchFilter(),
                DepartmentFilter(),
                EmployeeFilter(),
                YearFilter("Year"),
                MonthFilter("Month"),
                SearchFilter("Employee no or name")
            ],
            [
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.9f),
                new("department", "Department", "text", 0.85f),
                new("totalDays", "Recorded days", "integer", 0.65f),
                new("presentDays", "Present", "quantity", 0.65f),
                new("absentDays", "Absent", "quantity", 0.65f),
                new("leaveDays", "Leave", "quantity", 0.65f),
                new("halfDays", "Half days", "quantity", 0.6f),
                new("lateCount", "Late", "integer", 0.55f),
                new("earlyOutCount", "Early out", "integer", 0.6f),
                new("workHours", "Work hours", "quantity", 0.65f),
                new("overtimeHours", "OT hours", "quantity", 0.6f)
            ]),

        new(
            PageKeys.HrmAbsenteeismReport,
            PageKeys.HrmAbsenteeismReport,
            "Absenteeism Report",
            "Employee absenteeism, late arrivals, early outs and attendance rate for a selected period.",
            [
                BranchFilter(),
                DepartmentFilter(),
                EmployeeFilter(),
                new("fromDate", "From date", "date", Default: "startOfMonth"),
                new("toDate", "To date", "date", Default: "today"),
                SearchFilter("Employee no or name")
            ],
            [
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.95f),
                new("department", "Department", "text", 0.85f),
                new("totalDays", "Recorded days", "integer", 0.65f),
                new("presentDays", "Present", "quantity", 0.65f),
                new("absentDays", "Absent", "quantity", 0.65f),
                new("leaveDays", "Leave", "quantity", 0.65f),
                new("lateCount", "Late", "integer", 0.55f),
                new("earlyOutCount", "Early out", "integer", 0.6f),
                new("attendanceRate", "Attendance rate", "percent", 0.7f)
            ]),

        new(
            PageKeys.HrmOvertimeReport,
            PageKeys.HrmOvertimeReport,
            "Overtime Report",
            "Employee-wise overtime entries, payable hours and adjustments for a selected period.",
            [
                BranchFilter(),
                DepartmentFilter(),
                EmployeeFilter(),
                new("fromDate", "From date", "date", Default: "startOfMonth"),
                new("toDate", "To date", "date", Default: "today"),
                new("overtimeType", "Overtime type", "select", Options: OvertimeTypeOptions, Placeholder: "All types"),
                SearchFilter("Employee no or name")
            ],
            [
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.95f),
                new("department", "Department", "text", 0.85f),
                new("entries", "Entries", "integer", 0.6f),
                new("totalHours", "Total hours", "quantity", 0.65f),
                new("payableHours", "Payable hours", "quantity", 0.65f),
                new("adjustmentHours", "Adjustment hours", "quantity", 0.7f),
                new("lastOvertimeDate", "Last overtime", "date", 0.85f)
            ]),

        new(
            PageKeys.HrmLeaveUtilizationReport,
            PageKeys.HrmLeaveUtilizationReport,
            "Leave Utilization Report",
            "Allocated, availed, adjusted and remaining leave days by employee and leave type.",
            [
                BranchFilter(),
                DepartmentFilter(),
                SectionFilter(),
                EmployeeFilter(),
                LeaveTypeFilter(),
                LeaveYearFilter(),
                SearchFilter("Employee no or name")
            ],
            [
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.9f),
                new("department", "Department", "text", 0.85f),
                new("leaveType", "Leave type", "text", 0.9f),
                new("leaveYear", "Year", "integer", 0.5f),
                new("entitlementDays", "Entitlement", "quantity", 0.65f),
                new("openingDays", "Opening", "quantity", 0.65f),
                new("allocatedDays", "Allocated", "quantity", 0.65f),
                new("availedDays", "Availed", "quantity", 0.65f),
                new("adjustmentDays", "Adjustment", "quantity", 0.65f),
                new("remainingDays", "Remaining", "quantity", 0.65f),
                new("utilizationPercent", "Utilization", "percent", 0.7f)
            ]),

        new(
            PageKeys.HrmLeaveLiabilityReport,
            PageKeys.HrmLeaveLiabilityReport,
            "Leave Liability Report",
            "Outstanding leave liability from remaining leave balances and employee salaries.",
            [
                BranchFilter(),
                DepartmentFilter(),
                SectionFilter(),
                EmployeeFilter(),
                LeaveTypeFilter(),
                LeaveYearFilter(),
                SearchFilter("Employee no or name")
            ],
            [
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.9f),
                new("department", "Department", "text", 0.85f),
                new("leaveType", "Leave type", "text", 0.9f),
                new("leaveYear", "Year", "integer", 0.5f),
                new("remainingDays", "Remaining days", "quantity", 0.65f),
                new("monthlySalary", "Monthly salary", "number", 0.85f),
                new("dailyRate", "Daily rate", "number", 0.85f),
                new("liabilityAmount", "Liability amount", "number", 0.9f)
            ]),

        new(
            PageKeys.HrmMonthlyLeaveReport,
            PageKeys.HrmMonthlyLeaveReport,
            "Monthly Leave Report",
            "Monthly leave applications and status-wise days by employee and leave type.",
            [
                BranchFilter(),
                DepartmentFilter(),
                SectionFilter(),
                EmployeeFilter(),
                LeaveTypeFilter(),
                YearFilter("Year"),
                MonthFilter("Month"),
                new("status", "Leave status", "select", Options: LeaveStatusOptions, Placeholder: "All statuses"),
                SearchFilter("Employee no or name")
            ],
            [
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.9f),
                new("department", "Department", "text", 0.85f),
                new("leaveType", "Leave type", "text", 0.9f),
                new("applications", "Applications", "integer", 0.6f),
                new("totalDays", "Total days", "quantity", 0.65f),
                new("approvedDays", "Approved", "quantity", 0.65f),
                new("pendingDays", "Pending", "quantity", 0.65f),
                new("rejectedDays", "Rejected", "quantity", 0.65f),
                new("cancelledDays", "Cancelled", "quantity", 0.65f)
            ]),

        new(
            PageKeys.HrmLeaveAdjustmentReport,
            PageKeys.HrmLeaveAdjustmentReport,
            "Leave Adjustment Report",
            "Leave balance adjustments, manual corrections and their balance impact.",
            [
                BranchFilter(),
                DepartmentFilter(),
                SectionFilter(),
                EmployeeFilter(),
                LeaveTypeFilter(),
                LeaveYearFilter(),
                new("adjustmentType", "Adjustment type", "select", Options: AdjustmentTypeOptions, Placeholder: "All types"),
                new("fromDate", "From date", "date"),
                new("toDate", "To date", "date"),
                SearchFilter("Employee no, name or reason")
            ],
            [
                new("adjustmentDate", "Date", "date", 0.8f),
                new("adjustmentType", "Type", "badge", 0.75f, AdjustmentTypeTones),
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.15f),
                new("branch", "Company / branch", "text", 0.9f),
                new("department", "Department", "text", 0.85f),
                new("leaveType", "Leave type", "text", 0.9f),
                new("leaveYear", "Year", "integer", 0.5f),
                new("days", "Days", "quantity", 0.65f),
                new("previousBalance", "Previous balance", "quantity", 0.7f),
                new("newBalance", "New balance", "quantity", 0.7f),
                new("reason", "Reason", "text", 1.2f)
            ]),

        new(
            PageKeys.HrmBankTransferReport,
            PageKeys.HrmBankTransferReport,
            "Bank Transfer Report",
            "Employee net pay with bank account details for salary disbursement.",
            [
                BranchFilter(),
                DepartmentFilter(),
                YearFilter("Pay year"),
                MonthFilter("Pay month"),
                new("status", "Run status", "select", Options: PayrollStatusOptions, Placeholder: "All statuses"),
                SearchFilter("Employee no, name, bank or account")
            ],
            [
                new("runNo", "Run", "text", 0.7f),
                new("payPeriod", "Pay period", "text", 0.75f),
                new("employeeNo", "Employee No", "text", 0.7f),
                new("employeeName", "Employee", "text", 1.2f),
                new("branch", "Company / branch", "text", 0.9f),
                new("department", "Department", "text", 0.85f),
                new("bankName", "Bank", "text", 0.9f),
                new("bankAccountTitle", "Account title", "text", 1.0f),
                new("bankAccountNumber", "Account number", "text", 0.95f),
                new("bankIban", "IBAN", "text", 0.95f),
                new("paymentMethod", "Payment method", "text", 0.7f),
                new("totalEarnings", "Earnings", "number", 0.8f),
                new("totalDeductions", "Deductions", "number", 0.8f),
                new("netPay", "Net pay", "number", 0.85f),
                new("status", "Status", "badge", 0.7f, PayrollStatusTones)
            ]),

        new(
            PageKeys.HrmPayrollCostSummaryReport,
            PageKeys.HrmPayrollCostSummaryReport,
            "Payroll Cost Summary",
            "Payroll cost by company and pay period including earnings, deductions, net pay and employer cost.",
            [
                BranchFilter(),
                DepartmentFilter(),
                YearFilter("Pay year"),
                MonthFilter("Pay month"),
                SearchFilter("Company / branch")
            ],
            [
                new("payPeriod", "Pay period", "text", 0.8f),
                new("branch", "Company / branch", "text", 1.15f),
                new("employees", "Employees", "integer", 0.6f),
                new("basicSalary", "Basic", "number", 0.85f),
                new("totalEarnings", "Earnings", "number", 0.85f),
                new("totalDeductions", "Deductions", "number", 0.85f),
                new("netPay", "Net pay", "number", 0.85f),
                new("employerPf", "Employer PF", "number", 0.8f),
                new("employerCost", "Employer cost", "number", 0.9f)
            ])
    ];

    private static readonly Dictionary<string, HrmAnalyticsReportDefinition> ByKey =
        Definitions.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<HrmAnalyticsReportDefinition> All => Definitions;

    public static HrmAnalyticsReportDefinition? Find(string? key) =>
        !string.IsNullOrWhiteSpace(key) && ByKey.TryGetValue(key.Trim(), out var definition)
            ? definition
            : null;

    private static string SplitLabel(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var builder = new System.Text.StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (index > 0 && char.IsUpper(character) && !char.IsUpper(value[index - 1]))
            {
                builder.Append(' ');
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    private static HrmReportFilterDefinition BranchFilter() =>
        new("branchIds", "Company / branch", "select", Lookup: "branches", Placeholder: "All companies", Multiple: true);

    private static HrmReportFilterDefinition DepartmentFilter() =>
        new("departmentIds", "Department", "select", Lookup: "departments", Placeholder: "All departments", Multiple: true);

    private static HrmReportFilterDefinition SectionFilter() =>
        new("sectionIds", "Section", "select", Lookup: "sections", Placeholder: "All sections", Multiple: true);

    private static HrmReportFilterDefinition EmployeeFilter() =>
        new("employeeIds", "Employee", "employee", Lookup: "employees", Placeholder: "All employees", Multiple: true);

    private static HrmReportFilterDefinition LeaveTypeFilter() =>
        new("leaveTypeId", "Leave type", "select", Lookup: "leaveTypes", Placeholder: "All leave types");

    private static HrmReportFilterDefinition LeaveYearFilter() =>
        new("leaveYear", "Leave year", "select", Lookup: "years", Placeholder: "Current leave year", Default: "currentYear");

    private static HrmReportFilterDefinition YearFilter(string label) =>
        new("year", label, "select", Lookup: "years", Placeholder: "All years", Default: "currentYear");

    private static HrmReportFilterDefinition MonthFilter(string label) =>
        new("month", label, "select", Options: MonthOptions, Placeholder: "All months", Default: "currentMonth");

    private static HrmReportFilterDefinition SearchFilter(string placeholder) =>
        new("search", "Search", "text", Placeholder: placeholder);
}
