namespace MultiTERP.Shared.Modules;

/// <summary>A routable page inside a module. Page keys are the unit of CRUD permissions.</summary>
public sealed record PageDefinition(
    string Key,
    string Name,
    string Route,
    string Description = "",
    bool AdminOnly = false,
    string Section = "",
    string Subsection = "");

/// <summary>
/// A module is a self-contained vertical slice (Area) that can be enabled per tenant by the host.
/// </summary>
public sealed record ModuleDefinition(
    string Key,
    string Name,
    string Description,
    string Area,
    string Icon,
    bool IsHostOnly,
    IReadOnlyList<PageDefinition> Pages);

public static class ModuleKeys
{
    public const string Host = "Host";
    public const string Administration = "Administration";
    public const string Crm = "CRM";
    public const string Sales = "Sales";
    public const string Accounts = "Accounts";
    public const string Hrm = "HRM";
    public const string Automation = "Automation";
}

public static class PageKeys
{
    public const string HostDashboard = "Host.Dashboard";
    public const string HostTenants = "Host.Tenants";

    public const string AdminUsers = "Administration.Users";
    public const string AdminPermissions = "Administration.Permissions";
    public const string AdminDeliverySettings = "Administration.DeliverySettings";

    public const string CrmDashboard = "CRM.Dashboard";
    public const string CrmSalesExecutiveDashboard = "CRM.SalesExecutiveDashboard";
    public const string CrmMonthlyTargets = "CRM.MonthlyTargets";
    public const string CrmCustomerTypes = "CRM.CustomerTypes";
    public const string CrmLeadSources = "CRM.LeadSources";
    public const string CrmLeadStages = "CRM.LeadStages";
    public const string CrmSalesPipelines = "CRM.SalesPipelines";
    public const string CrmServices = "CRM.Services";
    public const string CrmLeads = "CRM.Leads";
    public const string CrmProposals = "CRM.Proposals";
    public const string CrmDeals = "CRM.Deals";
    public const string CrmFollowUps = "CRM.FollowUps";
    public const string CrmLeadDetails = "CRM.LeadDetails";
    public const string CrmLeadStageHistories = "CRM.LeadStageHistories";

    public const string SalesQuotations = "Sales.Quotations";
    public const string SalesOrders = "Sales.SalesOrders";
    public const string SalesInvoices = "Sales.SalesInvoices";
    public const string SalesCustomerCollections = "Sales.CustomerCollections";

    public const string AccountsChartOfAccounts = "Accounts.ChartOfAccounts";
    public const string AccountsVoucherEntry = "Accounts.VoucherEntry";
    public const string AccountsGeneralLedger = "Accounts.GeneralLedger";
    public const string AccountsTrialBalance = "Accounts.TrialBalance";
    public const string AccountsFinancialStatements = "Accounts.FinancialStatements";

    public const string HrmCompanySetup = "HRM.CompanySetup";
    public const string HrmBranchSetup = "HRM.BranchSetup";
    public const string HrmDepartmentSetup = "HRM.DepartmentSetup";
    public const string HrmSectionSetup = "HRM.SectionSetup";
    public const string HrmDesignationSetup = "HRM.DesignationSetup";
    public const string HrmJobGradeSetup = "HRM.JobGradeSetup";
    public const string HrmEmployeeTypeSetup = "HRM.EmployeeTypeSetup";
    public const string HrmShiftManagement = "HRM.ShiftManagement";
    public const string HrmEmployeeEntry = "HRM.EmployeeEntry";
    public const string HrmEmployeeInformation = "HRM.EmployeeInformation";
    public const string HrmEmployeeTransfer = "HRM.EmployeeTransfer";
    public const string HrmEmployeePromotion = "HRM.EmployeePromotion";
    public const string HrmEmployeeTermination = "HRM.EmployeeTermination";
    public const string HrmEmployeeNominee = "HRM.EmployeeNominee";

    public const string HrmAttendancePolicy = "HRM.AttendancePolicy";
    public const string HrmShiftSchedule = "HRM.ShiftSchedule";
    public const string HrmEmployeeShiftAssignment = "HRM.EmployeeShiftAssignment";
    public const string HrmShiftRotation = "HRM.ShiftRotation";
    public const string HrmWeeklyOffSetup = "HRM.WeeklyOffSetup";
    public const string HrmHolidayCalendar = "HRM.HolidayCalendar";
    public const string HrmGraceTimeSetup = "HRM.GraceTimeSetup";
    public const string HrmOfficeTimeSetup = "HRM.OfficeTimeSetup";
    public const string HrmLateEarlyOutPolicy = "HRM.LateEarlyOutPolicy";
    public const string HrmOvertimePolicy = "HRM.OvertimePolicy";
    public const string HrmAttendanceDeviceSetup = "HRM.AttendanceDeviceSetup";
    public const string HrmAttendanceLocationSetup = "HRM.AttendanceLocationSetup";
    public const string HrmDailyAttendance = "HRM.DailyAttendance";
    public const string HrmManualAttendanceEntry = "HRM.ManualAttendanceEntry";
    public const string HrmAttendanceCorrection = "HRM.AttendanceCorrection";
    public const string HrmMissingAttendance = "HRM.MissingAttendance";
    public const string HrmAttendanceRegularization = "HRM.AttendanceRegularization";
    public const string HrmAttendanceApproval = "HRM.AttendanceApproval";
    public const string HrmEmployeeCheckInOut = "HRM.EmployeeCheckInOut";
    public const string HrmBulkAttendanceProcessing = "HRM.BulkAttendanceProcessing";
    public const string HrmAttendanceImport = "HRM.AttendanceImport";
    public const string HrmAttendanceDeviceLogs = "HRM.AttendanceDeviceLogs";
    public const string HrmPunchMachineAttendance = "HRM.PunchMachineAttendance";
    public const string HrmEmployeeBiometricMapping = "HRM.EmployeeBiometricMapping";
    public const string HrmUnmatchedPunches = "HRM.UnmatchedPunches";
    public const string HrmDeviceSyncStatus = "HRM.DeviceSyncStatus";
    public const string HrmDeviceConnectionCodes = "HRM.DeviceConnectionCodes";

    public const string HrmAttendanceDashboard = "HRM.AttendanceDashboard";
    public const string HrmPresentEmployees = "HRM.PresentEmployees";
    public const string HrmAbsentEmployees = "HRM.AbsentEmployees";
    public const string HrmLateEmployees = "HRM.LateEmployees";
    public const string HrmEarlyOutEmployees = "HRM.EarlyOutEmployees";
    public const string HrmMissingPunch = "HRM.MissingPunch";
    public const string HrmOnLeaveEmployees = "HRM.OnLeaveEmployees";
    public const string HrmOutOfOffice = "HRM.OutOfOffice";
    public const string HrmLiveAttendance = "HRM.LiveAttendance";
    public const string HrmEmployeeAttendanceHistory = "HRM.EmployeeAttendanceHistory";

    public const string HrmOvertimeRequest = "HRM.OvertimeRequest";
    public const string HrmOvertimeEntry = "HRM.OvertimeEntry";
    public const string HrmOvertimeApproval = "HRM.OvertimeApproval";
    public const string HrmOvertimeCalculation = "HRM.OvertimeCalculation";
    public const string HrmOvertimeSummary = "HRM.OvertimeSummary";
    public const string HrmOvertimeAdjustment = "HRM.OvertimeAdjustment";

    public const string HrmLeaveSetup = "HRM.LeaveSetup";
    public const string HrmLeaveType = "HRM.LeaveType";
    public const string HrmLeavePolicy = "HRM.LeavePolicy";
    public const string HrmLeaveEntitlement = "HRM.LeaveEntitlement";
    public const string HrmLeaveCarryForwardRule = "HRM.LeaveCarryForwardRule";
    public const string HrmLeaveEncashmentRule = "HRM.LeaveEncashmentRule";
    public const string HrmLeaveOpeningBalance = "HRM.LeaveOpeningBalance";
    public const string HrmLeaveYearSelection = "HRM.LeaveYearSelection";
    public const string HrmLeaveApplication = "HRM.LeaveApplication";
    public const string HrmLeaveHalfDayFullDay = "HRM.LeaveHalfDayFullDay";
    public const string HrmLeaveReason = "HRM.LeaveReason";
    public const string HrmLeaveSupportingDocument = "HRM.LeaveSupportingDocument";
    public const string HrmLeavePendingApplication = "HRM.LeavePendingApplication";
    public const string HrmLeaveApproveReject = "HRM.LeaveApproveReject";
    public const string HrmLeaveApprovalLevel = "HRM.LeaveApprovalLevel";
    public const string HrmLeaveBalanceAdjustment = "HRM.LeaveBalanceAdjustment";
    public const string HrmLeaveManualCorrection = "HRM.LeaveManualCorrection";
    public const string HrmLeaveAdjustmentReason = "HRM.LeaveAdjustmentReason";
    public const string HrmLeaveEmployeeBalance = "HRM.LeaveEmployeeBalance";
    public const string HrmLeaveBalanceSummary = "HRM.LeaveBalanceSummary";
    public const string HrmLeaveCompanyDepartmentBalance = "HRM.LeaveCompanyDepartmentBalance";
    public const string HrmLeaveEmployeeHistory = "HRM.LeaveEmployeeHistory";
    public const string HrmLeaveHistoryStatus = "HRM.LeaveHistoryStatus";
    public const string HrmLeavePreviousRecords = "HRM.LeavePreviousRecords";
    public const string HrmLeaveApproval = "HRM.LeaveApproval";
    public const string HrmLeaveAdjustment = "HRM.LeaveAdjustment";
    public const string HrmLeaveBalance = "HRM.LeaveBalance";
    public const string HrmLeaveHistory = "HRM.LeaveHistory";

    public const string HrmPayrollSummary = "HRM.PayrollSummary";

    public const string HrmSalaryComponent = "HRM.SalaryComponent";
    public const string HrmSalaryStructure = "HRM.SalaryStructure";
    public const string HrmEmployeeSalaryAssignment = "HRM.EmployeeSalaryAssignment";
    public const string HrmPayrollPolicyRule = "HRM.PayrollPolicyRule";
    public const string HrmSalaryIncrement = "HRM.SalaryIncrement";
    public const string HrmBonusIncentive = "HRM.BonusIncentive";
    public const string HrmPayrollDeduction = "HRM.PayrollDeduction";
    public const string HrmPayrollInput = "HRM.PayrollInput";
    public const string HrmPayrollProcessing = "HRM.PayrollProcessing";
    public const string HrmPayrollReview = "HRM.PayrollReview";
    public const string HrmPayrollApproval = "HRM.PayrollApproval";
    public const string HrmPayrollDisbursement = "HRM.PayrollDisbursement";
    public const string HrmSalarySheet = "HRM.SalarySheet";
    public const string HrmEmployeePayslip = "HRM.EmployeePayslip";

    public const string HrmEmployeeBenefitAssignment = "HRM.EmployeeBenefitAssignment";
    public const string HrmEmployeeBenefitRegister = "HRM.EmployeeBenefitRegister";
    public const string HrmBonusSetup = "HRM.BonusSetup";
    public const string HrmFestivalBonus = "HRM.FestivalBonus";
    public const string HrmProvidentFundSetup = "HRM.ProvidentFundSetup";
    public const string HrmEmployeePfContribution = "HRM.EmployeePfContribution";
    public const string HrmPfStatement = "HRM.PfStatement";
    public const string HrmGratuityPolicySetup = "HRM.GratuityPolicySetup";
    public const string HrmGratuityCalculation = "HRM.GratuityCalculation";
    public const string HrmGratuitySettlement = "HRM.GratuitySettlement";
    public const string HrmLoanApplication = "HRM.LoanApplication";
    public const string HrmLoanApproval = "HRM.LoanApproval";
    public const string HrmLoanDisbursement = "HRM.LoanDisbursement";
    public const string HrmLoanRecovery = "HRM.LoanRecovery";

    public const string HrmInsurancePolicySetup = "HRM.InsurancePolicySetup";
    public const string HrmEmployeeInsuranceEnrollment = "HRM.EmployeeInsuranceEnrollment";
    public const string HrmInsuranceClaim = "HRM.InsuranceClaim";
    public const string HrmMedicalBenefitSetup = "HRM.MedicalBenefitSetup";
    public const string HrmMedicalClaimEntry = "HRM.MedicalClaimEntry";
    public const string HrmMedicalClaimApproval = "HRM.MedicalClaimApproval";
    public const string HrmWelfareFundSetup = "HRM.WelfareFundSetup";
    public const string HrmEmployeeWelfareRequest = "HRM.EmployeeWelfareRequest";
    public const string HrmWelfareAssistanceApproval = "HRM.WelfareAssistanceApproval";
    public const string HrmEmployeeBenefitSummary = "HRM.EmployeeBenefitSummary";
    public const string HrmBonusReport = "HRM.BonusReport";
    public const string HrmProvidentFundReport = "HRM.ProvidentFundReport";
    public const string HrmGratuityReport = "HRM.GratuityReport";
    public const string HrmEmployeeLoanReport = "HRM.EmployeeLoanReport";
    public const string HrmInsuranceReport = "HRM.InsuranceReport";
    public const string HrmMedicalClaimReport = "HRM.MedicalClaimReport";
    public const string HrmWelfareExpenseReport = "HRM.WelfareExpenseReport";

    public const string HrmOrganizationStructureReport = "HRM.OrganizationStructureReport";
    public const string HrmEmployeeMasterReport = "HRM.EmployeeMasterReport";
    public const string HrmEmployeeHeadcountReport = "HRM.EmployeeHeadcountReport";
    public const string HrmEmployeeMovementReport = "HRM.EmployeeMovementReport";
    public const string HrmEmployeeAttritionReport = "HRM.EmployeeAttritionReport";
    public const string HrmDailyAttendanceRegisterReport = "HRM.DailyAttendanceRegisterReport";
    public const string HrmMonthlyAttendanceSummaryReport = "HRM.MonthlyAttendanceSummaryReport";
    public const string HrmAbsenteeismReport = "HRM.AbsenteeismReport";
    public const string HrmOvertimeReport = "HRM.OvertimeReport";
    public const string HrmLeaveUtilizationReport = "HRM.LeaveUtilizationReport";
    public const string HrmLeaveLiabilityReport = "HRM.LeaveLiabilityReport";
    public const string HrmMonthlyLeaveReport = "HRM.MonthlyLeaveReport";
    public const string HrmLeaveAdjustmentReport = "HRM.LeaveAdjustmentReport";
    public const string HrmBankTransferReport = "HRM.BankTransferReport";
    public const string HrmPayrollCostSummaryReport = "HRM.PayrollCostSummaryReport";

    public const string AutomationGoogleSheet = "Automation.GoogleSheet";
    public const string AutomationFacebookMessenger = "Automation.FacebookMessenger";
}

/// <summary>
/// The single source of truth for modules and pages. Add a module here and it automatically
/// becomes available to the host access matrix and the tenant permission matrix.
/// </summary>
public static class ModuleCatalog
{
    private static readonly IReadOnlyList<ModuleDefinition> Definitions =
    [
        new ModuleDefinition(
            ModuleKeys.Host,
            "Host Console",
            "Platform-level tenant and module administration.",
            "Administration",
            "\u2699\uFE0F",
            IsHostOnly: true,
            Pages:
            [
                new PageDefinition(PageKeys.HostDashboard, "Dashboard", "/", "Host overview."),
                new PageDefinition(PageKeys.HostTenants, "Tenants & Module Access", "/Administration/Tenants", "Create tenants and choose the modules/pages they receive.")
            ]),

        new ModuleDefinition(
            ModuleKeys.Administration,
            "Administration",
            "Tenant user management and per-user CRUD permissions.",
            "Administration",
            "\uD83D\uDEE1\uFE0F",
            IsHostOnly: false,
            Pages:
            [
                new PageDefinition(PageKeys.AdminUsers, "Users", "/Administration/Users", "Invite and manage tenant users."),
                new PageDefinition(PageKeys.AdminPermissions, "Permissions", "/Administration/Users", "Set CRUD access per user and page."),
                new PageDefinition(PageKeys.AdminDeliverySettings, "Delivery Settings", "/Administration/DeliverySettings", "Connect SMTP email and WhatsApp Cloud API for sending proposals and quotations.")
            ]),

        new ModuleDefinition(
            ModuleKeys.Crm,
            "CRM",
            "Customer, lead, pipeline and service management.",
            "CRM",
            "\uD83E\uDD1D",
            IsHostOnly: false,
            Pages:
            [
                new PageDefinition(PageKeys.CrmDashboard, "Admin Dashboard", "/CRM/Dashboard", "Company-wide pipeline, team performance, follow-ups and revenue momentum.", AdminOnly: true),
                new PageDefinition(PageKeys.CrmSalesExecutiveDashboard, "Sales Executive Dashboard", "/CRM/Dashboard/SalesExecutive", "Your pipeline, follow-ups, target progress and won deals.", AdminOnly: false),
                new PageDefinition(PageKeys.CrmMonthlyTargets, "Monthly Target", "/CRM/MonthlyTargets", "Revenue goal for each month, tracked against won deals."),
                new PageDefinition(PageKeys.CrmCustomerTypes, "Customer Types", "/CRM/CustomerTypes", "Customer type master data."),
                new PageDefinition(PageKeys.CrmLeadSources, "Lead Sources", "/CRM/LeadSources", "Lead source master data."),
                new PageDefinition(PageKeys.CrmLeadStages, "Lead Stages", "/CRM/LeadStages", "Lead stage master data."),
                new PageDefinition(PageKeys.CrmSalesPipelines, "Sales Pipelines", "/CRM/SalesPipelines", "Sales pipeline master data."),
                new PageDefinition(PageKeys.CrmServices, "Services", "/CRM/Services", "Service catalogue master data."),
                new PageDefinition(PageKeys.CrmLeads, "Leads", "/CRM/Leads", "Capture and manage sales leads."),
                new PageDefinition(PageKeys.CrmProposals, "Proposals", "/CRM/Proposals", "Draft, price and send branded proposal PDFs."),
                new PageDefinition(PageKeys.CrmDeals, "Deals", "/CRM/Deals", "Converted leads and the deals they became."),
                new PageDefinition(PageKeys.CrmFollowUps, "Follow-ups", "/CRM/FollowUps", "Smart, priority-ranked queue of leads that need attention."),
                new PageDefinition(PageKeys.CrmLeadDetails, "Lead Details", "/CRM/LeadDetails", "Lead profile, pipeline insight and stage transition history."),
                new PageDefinition(PageKeys.CrmLeadStageHistories, "Lead Stage History", "/CRM/LeadStageHistories", "Stage change history for leads.")
            ]),

        new ModuleDefinition(
            ModuleKeys.Sales,
            "Sales",
            "Customer-facing quotations, sales orders, invoicing and PDF delivery.",
            "Sales",
            "\uD83D\uDCBC",
            IsHostOnly: false,
            Pages:
            [
                new PageDefinition(PageKeys.SalesQuotations, "Sales Quotation", "/Sales/Quotations", "Build, price and send formal quotation PDFs by email or WhatsApp."),
                new PageDefinition(PageKeys.SalesOrders, "Sales Orders", "/Sales/SalesOrders", "Create one or more sales orders from quotations and invoice them partially or in full."),
                new PageDefinition(PageKeys.SalesInvoices, "Sales Invoice", "/Sales/SalesInvoices", "Track partial and full invoices raised against sales orders."),
                new PageDefinition(PageKeys.SalesCustomerCollections, "Customer Collection", "/Sales/CustomerCollections", "Record customer collections and allocate one payment across multiple sales invoices.")
            ]),

        new ModuleDefinition(
            ModuleKeys.Accounts,
            "Accounts",
            "Chart of accounts, voucher entry and core accounting records.",
            "Accounts",
            "\uD83D\uDCD2",
            IsHostOnly: false,
            Pages:
            [
                new PageDefinition(PageKeys.AccountsChartOfAccounts, "Chart of Accounts", "/Accounts/ChartOfAccounts", "Define the ledger accounts used for transactions and financial reports."),
                new PageDefinition(PageKeys.AccountsVoucherEntry, "Voucher Entry", "/Accounts/VoucherEntries", "Record balanced double-entry vouchers across ledger accounts."),
                new PageDefinition(PageKeys.AccountsGeneralLedger, "General Ledger", "/Accounts/GeneralLedger", "Review posted voucher movements and account balances."),
                new PageDefinition(PageKeys.AccountsTrialBalance, "Trial Balance", "/Accounts/TrialBalance", "Check debit and credit account balances for a period."),
                new PageDefinition(PageKeys.AccountsFinancialStatements, "Financial Statements", "/Accounts/FinancialStatements", "Review the income statement and balance sheet from posted vouchers.")
            ]),

        new ModuleDefinition(
            ModuleKeys.Hrm,
            "HRM",
            "Organization",
            "HRM",
            "\uD83D\uDC65",
            IsHostOnly: false,
            Pages:
            [
                new PageDefinition(
                    PageKeys.HrmCompanySetup,
                    "Company Setup",
                    "/HRM/CompanySetup",
                    "Define the legal company profile and contact details used across HRM.",
                    Section: "Organization"),
                new PageDefinition(
                    PageKeys.HrmBranchSetup,
                    "Branch Setup",
                    "/HRM/BranchSetup",
                    "Manage offices, branches and their contact details across the organization.",
                    Section: "Organization"),
                new PageDefinition(
                    PageKeys.HrmDepartmentSetup,
                    "Department Setup",
                    "/HRM/DepartmentSetup",
                    "Group the workforce into departments and maintain department codes and descriptions.",
                    Section: "Organization"),
                new PageDefinition(
                    PageKeys.HrmSectionSetup,
                    "Section Setup",
                    "/HRM/SectionSetup",
                    "Define sections within departments and maintain their codes and descriptions.",
                    Section: "Organization"),
                new PageDefinition(
                    PageKeys.HrmDesignationSetup,
                    "Designation Setup",
                    "/HRM/DesignationSetup",
                    "Define job designations and maintain their titles, codes and descriptions.",
                    Section: "Organization"),
                new PageDefinition(
                    PageKeys.HrmJobGradeSetup,
                    "Job Grade Setup",
                    "/HRM/JobGradeSetup",
                    "Define job grades and maintain their names, codes and descriptions.",
                    Section: "Organization"),
                new PageDefinition(
                    PageKeys.HrmEmployeeTypeSetup,
                    "Employee Type Setup",
                    "/HRM/EmployeeTypeSetup",
                    "Define employee types and maintain their names, codes and descriptions.",
                    Section: "Organization"),
                new PageDefinition(
                    PageKeys.HrmOrganizationStructureReport,
                    "Organization Structure Report",
                    "/HRM/OrganizationStructureReport",
                    "Review the company, department and section structure with workforce counts and payroll cost.",
                    Section: "Organization",
                    Subsection: "Organization Reports"),
                new PageDefinition(
                    PageKeys.HrmEmployeeEntry,
                    "Employee Entry",
                    "/HRM/EmployeeEntry",
                    "Create and maintain complete employee records with a photo, child tables and documents.",
                    Section: "Employee Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeInformation,
                    "Employee Information",
                    "/HRM/EmployeeInformation",
                    "Review complete employee profiles in a read-only smart-card view.",
                    Section: "Employee Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeTransfer,
                    "Employee Transfer",
                    "/HRM/EmployeeTransfer",
                    "Record employee transfers across branches, departments, sections and designations.",
                    Section: "Employee Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeePromotion,
                    "Employee Promotion",
                    "/HRM/EmployeePromotion",
                    "Record employee promotions, designation and job grade changes and salary revisions.",
                    Section: "Employee Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeTermination,
                    "Employee Termination",
                    "/HRM/EmployeeTermination",
                    "Record employee resignations, terminations and retirements with exit details.",
                    Section: "Employee Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeNominee,
                    "Employee Nominee",
                    "/HRM/EmployeeNominee",
                    "Maintain employee nominees and beneficiaries with nominee photos and share percentages.",
                    Section: "Employee Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeMasterReport,
                    "Employee Master Report",
                    "/HRM/EmployeeMasterReport",
                    "Review the complete employee master with organisation, designation and salary details.",
                    Section: "Employee Management",
                    Subsection: "Employee Reports"),
                new PageDefinition(
                    PageKeys.HrmEmployeeHeadcountReport,
                    "Employee Headcount Report",
                    "/HRM/EmployeeHeadcountReport",
                    "Analyse headcount by company, department and employment status as of a date.",
                    Section: "Employee Management",
                    Subsection: "Employee Reports"),
                new PageDefinition(
                    PageKeys.HrmEmployeeMovementReport,
                    "Employee Movement Report",
                    "/HRM/EmployeeMovementReport",
                    "Review employee transfers and promotions with effective dates, movements and salary impact.",
                    Section: "Employee Management",
                    Subsection: "Employee Reports"),
                new PageDefinition(
                    PageKeys.HrmEmployeeAttritionReport,
                    "Employee Attrition & Termination Report",
                    "/HRM/EmployeeAttritionReport",
                    "Review employee terminations, resignation types, service tenure and rehire eligibility.",
                    Section: "Employee Management",
                    Subsection: "Employee Reports"),
                new PageDefinition(
                    PageKeys.HrmAttendancePolicy,
                    "Attendance Policy",
                    "/HRM/AttendancePolicy",
                    "Define company attendance rules including grace periods, working hours and overtime.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmShiftManagement,
                    "Shift Management",
                    "/HRM/ShiftManagement",
                    "Create and manage working shifts with their timings, codes and descriptions.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmShiftSchedule,
                    "Shift Schedule",
                    "/HRM/ShiftSchedule",
                    "Define shift working hours, breaks, grace periods and overtime thresholds.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmEmployeeShiftAssignment,
                    "Employee Shift Assignment",
                    "/HRM/EmployeeShiftAssignment",
                    "Assign employees to shifts and schedules with effective dates.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmShiftRotation,
                    "Shift Rotation",
                    "/HRM/ShiftRotation",
                    "Define shift rotation patterns and the sequence of shifts in each cycle.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmWeeklyOffSetup,
                    "Weekly Off Setup",
                    "/HRM/WeeklyOffSetup",
                    "Configure weekly off days for the company.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmHolidayCalendar,
                    "Holiday Calendar",
                    "/HRM/HolidayCalendar",
                    "Maintain company, festival, national and optional holidays.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmGraceTimeSetup,
                    "Grace Time Setup",
                    "/HRM/GraceTimeSetup",
                    "Configure late arrival grace periods and monthly allowances.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmOfficeTimeSetup,
                    "Office Time Setup",
                    "/HRM/OfficeTimeSetup",
                    "Define default office start/end times, breaks, grace and working hours used when an employee has no shift assigned.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmLateEarlyOutPolicy,
                    "Late & Early Out Policy",
                    "/HRM/LateEarlyOutPolicy",
                    "Configure late arrival and early-out thresholds and deduction rules.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmOvertimePolicy,
                    "Overtime Policy",
                    "/HRM/OvertimePolicy",
                    "Define overtime eligibility, rounding, multipliers and approval rules.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmAttendanceDeviceSetup,
                    "Attendance Device Setup",
                    "/HRM/AttendanceDeviceSetup",
                    "Configure biometric and attendance capture devices.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmAttendanceLocationSetup,
                    "Attendance Location Setup",
                    "/HRM/AttendanceLocationSetup",
                    "Define attendance locations and geofence boundaries.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmEmployeeBiometricMapping,
                    "Employee Biometric Mapping",
                    "/HRM/EmployeeBiometricMapping",
                    "Map device biometric IDs to employees so machine punches match automatically.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmDeviceConnectionCodes,
                    "Device Connection Codes",
                    "/HRM/DeviceConnectionCodes",
                    "Generate and revoke connection codes used by attendance machines to push punches.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmDeviceSyncStatus,
                    "Device Sync Status",
                    "/HRM/DeviceSyncStatus",
                    "Monitor attendance device connectivity, last data received and punch queue counts.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Configuration"),
                new PageDefinition(
                    PageKeys.HrmDailyAttendance,
                    "Daily Attendance",
                    "/HRM/DailyAttendance",
                    "View daily employee attendance records with status, timings and worked minutes.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmManualAttendanceEntry,
                    "Manual Attendance Entry",
                    "/HRM/ManualAttendanceEntry",
                    "Manually enter daily attendance records for employees.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmAttendanceCorrection,
                    "Attendance Correction",
                    "/HRM/AttendanceCorrection",
                    "Correct incorrect attendance timings, status and remarks with a reason.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmMissingAttendance,
                    "Missing Attendance",
                    "/HRM/MissingAttendance",
                    "Identify employees with missing punches or no attendance record for a date.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmAttendanceRegularization,
                    "Attendance Regularization",
                    "/HRM/AttendanceRegularization",
                    "Raise and manage employee attendance correction requests.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmAttendanceApproval,
                    "Attendance Approval",
                    "/HRM/AttendanceApproval",
                    "Review and approve or reject pending attendance regularization requests.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeCheckInOut,
                    "Employee Check In / Check Out",
                    "/HRM/EmployeeCheckInOut",
                    "Record and manage employee check-in and check-out punches.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmBulkAttendanceProcessing,
                    "Bulk Attendance Processing",
                    "/HRM/BulkAttendanceProcessing",
                    "Process attendance for multiple employees over a date range from punch data.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmAttendanceImport,
                    "Attendance Import",
                    "/HRM/AttendanceImport",
                    "Import daily attendance records from Excel files and review import history.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmAttendanceDeviceLogs,
                    "Attendance Device Logs",
                    "/HRM/AttendanceDeviceLogs",
                    "View raw biometric punch records and process pending device logs.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmPunchMachineAttendance,
                    "Punch Machine Attendance",
                    "/HRM/PunchMachineAttendance",
                    "Automatically mark Present attendance from punch machine data and skip records already marked Present.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmUnmatchedPunches,
                    "Unmatched Punches Queue",
                    "/HRM/UnmatchedPunches",
                    "Review unmatched or failed device punches, assign an employee and reprocess them into attendance.",
                    Section: "Attendance Management",
                    Subsection: "Daily Attendance Management"),
                new PageDefinition(
                    PageKeys.HrmAttendanceDashboard,
                    "Attendance Dashboard",
                    "/HRM/AttendanceMonitoring/Dashboard",
                    "Overall attendance overview with daily totals, attendance rate and department breakdown.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmPresentEmployees,
                    "Present Employee",
                    "/HRM/AttendanceMonitoring/PresentEmployees",
                    "Currently present employees with check-in and check-out details.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmAbsentEmployees,
                    "Absent Employee",
                    "/HRM/AttendanceMonitoring/AbsentEmployees",
                    "Employees absent today or without an attendance record.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmLateEmployees,
                    "Late Employee",
                    "/HRM/AttendanceMonitoring/LateEmployees",
                    "Employees who arrived late according to attendance rules.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmEarlyOutEmployees,
                    "Early Out Employee",
                    "/HRM/AttendanceMonitoring/EarlyOutEmployees",
                    "Employees who left early before the end of their shift.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmMissingPunch,
                    "Missing Punch",
                    "/HRM/AttendanceMonitoring/MissingPunch",
                    "Employees with incomplete check-in or check-out punches.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmOnLeaveEmployees,
                    "On Leave Employee",
                    "/HRM/AttendanceMonitoring/OnLeaveEmployees",
                    "Employees who are currently on leave.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmOutOfOffice,
                    "Out of Office",
                    "/HRM/AttendanceMonitoring/OutOfOffice",
                    "Employees outside the office with approved permission.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmLiveAttendance,
                    "Live Attendance",
                    "/HRM/AttendanceMonitoring/Live",
                    "Real-time attendance monitoring with live punch activity.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmEmployeeAttendanceHistory,
                    "Employee Attendance History",
                    "/HRM/AttendanceMonitoring/History",
                    "Individual employee attendance history with summary totals.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Monitoring"),
                new PageDefinition(
                    PageKeys.HrmOvertimeRequest,
                    "Overtime Request",
                    "/HRM/OvertimeRequest",
                    "Raise and manage employee overtime requests.",
                    Section: "Attendance Management",
                    Subsection: "Overtime Management"),
                new PageDefinition(
                    PageKeys.HrmOvertimeEntry,
                    "Overtime Entry",
                    "/HRM/OvertimeEntry",
                    "Manually record employee overtime entries.",
                    Section: "Attendance Management",
                    Subsection: "Overtime Management"),
                new PageDefinition(
                    PageKeys.HrmOvertimeApproval,
                    "Overtime Approval",
                    "/HRM/OvertimeApproval",
                    "Review and approve or reject pending overtime requests.",
                    Section: "Attendance Management",
                    Subsection: "Overtime Management"),
                new PageDefinition(
                    PageKeys.HrmOvertimeCalculation,
                    "Overtime Calculation",
                    "/HRM/OvertimeCalculation",
                    "Calculate payable overtime using the configured overtime policies.",
                    Section: "Attendance Management",
                    Subsection: "Overtime Management"),
                new PageDefinition(
                    PageKeys.HrmOvertimeSummary,
                    "Overtime Summary",
                    "/HRM/OvertimeSummary",
                    "Employee-wise overtime totals, adjustments and payable hours.",
                    Section: "Attendance Management",
                    Subsection: "Overtime Management"),
                new PageDefinition(
                    PageKeys.HrmOvertimeAdjustment,
                    "Overtime Adjustment",
                    "/HRM/OvertimeAdjustment",
                    "Adjust overtime entries with an auditable reason and history.",
                    Section: "Attendance Management",
                    Subsection: "Overtime Management"),
                new PageDefinition(
                    PageKeys.HrmDailyAttendanceRegisterReport,
                    "Daily Attendance Register",
                    "/HRM/DailyAttendanceRegisterReport",
                    "Review day-wise attendance records across companies, departments and employees.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Reports"),
                new PageDefinition(
                    PageKeys.HrmMonthlyAttendanceSummaryReport,
                    "Monthly Attendance Summary",
                    "/HRM/MonthlyAttendanceSummaryReport",
                    "Summarise employee-wise monthly attendance, working hours, overtime, late and absent days.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Reports"),
                new PageDefinition(
                    PageKeys.HrmAbsenteeismReport,
                    "Absenteeism Report",
                    "/HRM/AbsenteeismReport",
                    "Analyse employee absenteeism, late arrivals, early outs and attendance rate for a period.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Reports"),
                new PageDefinition(
                    PageKeys.HrmOvertimeReport,
                    "Overtime Report",
                    "/HRM/OvertimeReport",
                    "Review employee-wise overtime entries, payable hours and adjustments for a period.",
                    Section: "Attendance Management",
                    Subsection: "Attendance Reports"),
                new PageDefinition(
                    PageKeys.HrmLeaveType,
                    "Leave Type",
                    "/HRM/LeaveType",
                    "Define leave categories, codes, paid status and document requirements.",
                    Section: "Leave Management",
                    Subsection: "Leave Setup"),
                new PageDefinition(
                    PageKeys.HrmLeavePolicy,
                    "Leave Policy",
                    "/HRM/LeavePolicy",
                    "Configure eligibility, entitlement, approval levels and policy options per leave type.",
                    Section: "Leave Management",
                    Subsection: "Leave Setup"),
                new PageDefinition(
                    PageKeys.HrmLeaveEntitlement,
                    "Leave Entitlement",
                    "/HRM/LeaveEntitlement",
                    "Allocate employee-wise annual leave entitlements by leave type and year.",
                    Section: "Leave Management",
                    Subsection: "Leave Setup"),
                new PageDefinition(
                    PageKeys.HrmLeaveCarryForwardRule,
                    "Carry Forward Rules",
                    "/HRM/LeaveCarryForwardRule",
                    "Define maximum carry-forward days and expiry for each leave type.",
                    Section: "Leave Management",
                    Subsection: "Leave Setup"),
                new PageDefinition(
                    PageKeys.HrmLeaveEncashmentRule,
                    "Encashment Rules",
                    "/HRM/LeaveEncashmentRule",
                    "Configure leave encashment limits and minimum balance requirements.",
                    Section: "Leave Management",
                    Subsection: "Leave Setup"),
                new PageDefinition(
                    PageKeys.HrmLeaveOpeningBalance,
                    "Employee-wise Opening Balance",
                    "/HRM/LeaveOpeningBalance",
                    "Maintain employee-wise opening leave balances for a leave year.",
                    Section: "Leave Management",
                    Subsection: "Leave Opening Balance"),
                new PageDefinition(
                    PageKeys.HrmLeaveYearSelection,
                    "Leave Year Selection",
                    "/HRM/LeaveYearSelection",
                    "Maintain leave year periods, current year and closed year settings.",
                    Section: "Leave Management",
                    Subsection: "Leave Opening Balance"),
                new PageDefinition(
                    PageKeys.HrmLeaveApplication,
                    "Apply for Leave",
                    "/HRM/LeaveApplication",
                    "Apply for leave with employee, leave type, dates, reason and supporting document.",
                    Section: "Leave Management",
                    Subsection: "Leave Application"),
                new PageDefinition(
                    PageKeys.HrmLeaveHalfDayFullDay,
                    "Half-Day / Full-Day",
                    "/HRM/LeaveHalfDayFullDay",
                    "Define half-day and full-day leave options with session and day value.",
                    Section: "Leave Management",
                    Subsection: "Leave Application"),
                new PageDefinition(
                    PageKeys.HrmLeaveReason,
                    "Leave Reason",
                    "/HRM/LeaveReason",
                    "Maintain reusable leave reasons and detail requirements.",
                    Section: "Leave Management",
                    Subsection: "Leave Application"),
                new PageDefinition(
                    PageKeys.HrmLeaveSupportingDocument,
                    "Supporting Document",
                    "/HRM/LeaveSupportingDocument",
                    "Manage supporting documents uploaded against leave applications.",
                    Section: "Leave Management",
                    Subsection: "Leave Application"),
                new PageDefinition(
                    PageKeys.HrmLeavePendingApplication,
                    "Pending Applications",
                    "/HRM/LeavePendingApplication",
                    "Review pending leave applications waiting for approval.",
                    Section: "Leave Management",
                    Subsection: "Leave Approval"),
                new PageDefinition(
                    PageKeys.HrmLeaveApproveReject,
                    "Approve / Reject",
                    "/HRM/LeaveApproveReject",
                    "Approve or reject leave applications with remarks and audit history.",
                    Section: "Leave Management",
                    Subsection: "Leave Approval"),
                new PageDefinition(
                    PageKeys.HrmLeaveApprovalLevel,
                    "Multi-level Approval",
                    "/HRM/LeaveApprovalLevel",
                    "Configure multiple approval levels and approver roles per leave policy.",
                    Section: "Leave Management",
                    Subsection: "Leave Approval"),
                new PageDefinition(
                    PageKeys.HrmLeaveBalanceAdjustment,
                    "Add / Deduct Leave Balance",
                    "/HRM/LeaveBalanceAdjustment",
                    "Add or deduct leave balance for an employee with before/after balance tracking.",
                    Section: "Leave Management",
                    Subsection: "Leave Adjustment"),
                new PageDefinition(
                    PageKeys.HrmLeaveManualCorrection,
                    "Manual Correction",
                    "/HRM/LeaveManualCorrection",
                    "Correct an employee's leave balance to an adjusted value with an audit reason.",
                    Section: "Leave Management",
                    Subsection: "Leave Adjustment"),
                new PageDefinition(
                    PageKeys.HrmLeaveAdjustmentReason,
                    "Adjustment Reason",
                    "/HRM/LeaveAdjustmentReason",
                    "Maintain reusable reasons for leave balance adjustments and corrections.",
                    Section: "Leave Management",
                    Subsection: "Leave Adjustment"),
                new PageDefinition(
                    PageKeys.HrmLeaveAdjustment,
                    "Leave Adjustment",
                    "/HRM/LeaveAdjustment",
                    "Add or deduct leave balance with a manual correction reason.",
                    Section: "Leave Management",
                    Subsection: "Leave Adjustment"),
                new PageDefinition(
                    PageKeys.HrmLeaveEmployeeBalance,
                    "Employee-wise Leave Balance",
                    "/HRM/LeaveEmployeeBalance",
                    "View employee-wise allocated, availed, adjusted and remaining leave balances for a leave year.",
                    Section: "Leave Management",
                    Subsection: "Leave Balance"),
                new PageDefinition(
                    PageKeys.HrmLeaveBalanceSummary,
                    "Allocated / Availed / Remaining",
                    "/HRM/LeaveBalanceSummary",
                    "Analyse allocated, availed, adjusted and remaining leave days by employee and leave type.",
                    Section: "Leave Management",
                    Subsection: "Leave Balance"),
                new PageDefinition(
                    PageKeys.HrmLeaveCompanyDepartmentBalance,
                    "Company / Department-wise Filter",
                    "/HRM/LeaveCompanyDepartmentBalance",
                    "Summarise leave balances by company branch and department with organisation filters.",
                    Section: "Leave Management",
                    Subsection: "Leave Balance"),
                new PageDefinition(
                    PageKeys.HrmLeaveBalance,
                    "Leave Balance",
                    "/HRM/LeaveBalance",
                    "Employee-wise allocated, availed and remaining leave balances with company filters.",
                    Section: "Leave Management",
                    Subsection: "Leave Balance"),
                new PageDefinition(
                    PageKeys.HrmLeaveEmployeeHistory,
                    "Employee-wise Leave History",
                    "/HRM/LeaveEmployeeHistory",
                    "Review an employee's complete leave application history with leave type and date filters.",
                    Section: "Leave Management",
                    Subsection: "Leave History"),
                new PageDefinition(
                    PageKeys.HrmLeaveHistoryStatus,
                    "Approved / Rejected / Cancelled",
                    "/HRM/LeaveHistoryStatus",
                    "Focus on approved, rejected and cancelled leave applications with status summary totals.",
                    Section: "Leave Management",
                    Subsection: "Leave History"),
                new PageDefinition(
                    PageKeys.HrmLeavePreviousRecords,
                    "Previous Leave Records",
                    "/HRM/LeavePreviousRecords",
                    "Review leave applications from previous leave years and archived records.",
                    Section: "Leave Management",
                    Subsection: "Leave History"),
                new PageDefinition(
                    PageKeys.HrmLeaveHistory,
                    "Leave History",
                    "/HRM/LeaveHistory",
                    "Employee-wise leave history of approved, rejected and cancelled records.",
                    Section: "Leave Management",
                    Subsection: "Leave History"),
                new PageDefinition(
                    PageKeys.HrmLeaveUtilizationReport,
                    "Leave Utilization Report",
                    "/HRM/LeaveUtilizationReport",
                    "Compare allocated, availed, adjusted and remaining leave days by employee and leave type.",
                    Section: "Leave Management",
                    Subsection: "Leave Reports"),
                new PageDefinition(
                    PageKeys.HrmLeaveLiabilityReport,
                    "Leave Liability Report",
                    "/HRM/LeaveLiabilityReport",
                    "Estimate outstanding leave liability from remaining leave balances and employee salaries.",
                    Section: "Leave Management",
                    Subsection: "Leave Reports"),
                new PageDefinition(
                    PageKeys.HrmMonthlyLeaveReport,
                    "Monthly Leave Report",
                    "/HRM/MonthlyLeaveReport",
                    "Review monthly leave applications and status-wise days by employee and leave type.",
                    Section: "Leave Management",
                    Subsection: "Leave Reports"),
                new PageDefinition(
                    PageKeys.HrmLeaveAdjustmentReport,
                    "Leave Adjustment Report",
                    "/HRM/LeaveAdjustmentReport",
                    "Review leave balance adjustments, manual corrections and their balance impact.",
                    Section: "Leave Management",
                    Subsection: "Leave Reports"),
                new PageDefinition(
                    PageKeys.HrmSalaryComponent,
                    "Salary Component",
                    "/HRM/SalaryComponent",
                    "Configure earning and deduction components with calculation rules.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Setup"),
                new PageDefinition(
                    PageKeys.HrmSalaryStructure,
                    "Salary Structure",
                    "/HRM/SalaryStructure",
                    "Build reusable salary structures from components with fixed or percentage rules.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Setup"),
                new PageDefinition(
                    PageKeys.HrmEmployeeSalaryAssignment,
                    "Employee Salary Assignment",
                    "/HRM/EmployeeSalaryAssignment",
                    "Assign salary structures and basic salary to employees by company and effective date.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Setup"),
                new PageDefinition(
                    PageKeys.HrmPayrollPolicyRule,
                    "Payroll Policy & Rules",
                    "/HRM/PayrollPolicyRule",
                    "Configure working days, late rules, overtime, bonus, tax and provident fund policies.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Setup"),
                new PageDefinition(
                    PageKeys.HrmSalaryIncrement,
                    "Salary Increment & Adjustment",
                    "/HRM/SalaryIncrement",
                    "Record and apply employee salary increments, decrements and adjustments.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Preparation"),
                new PageDefinition(
                    PageKeys.HrmBonusIncentive,
                    "Bonus & Incentive Entry",
                    "/HRM/BonusIncentive",
                    "Record bonus, incentive, commission and ex-gratia entries by pay period.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Preparation"),
                new PageDefinition(
                    PageKeys.HrmPayrollDeduction,
                    "Deduction & Other Adjustment",
                    "/HRM/PayrollDeduction",
                    "Record loan, advance, fine and other deduction adjustments by pay period.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Preparation"),
                new PageDefinition(
                    PageKeys.HrmPayrollInput,
                    "Payroll Input / Attendance Integration",
                    "/HRM/PayrollInput",
                    "Maintain monthly payroll inputs and import attendance, overtime and leave data.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Preparation"),
                new PageDefinition(
                    PageKeys.HrmPayrollProcessing,
                    "Payroll Processing",
                    "/HRM/PayrollProcessing",
                    "Create payroll runs and process salary for the selected pay period and company.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Processing"),
                new PageDefinition(
                    PageKeys.HrmPayrollReview,
                    "Payroll Review & Verification",
                    "/HRM/PayrollReview",
                    "Review processed payroll runs, verify employee salary lines and move runs for approval.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Processing"),
                new PageDefinition(
                    PageKeys.HrmPayrollApproval,
                    "Payroll Approval",
                    "/HRM/PayrollApproval",
                    "Approve or reject reviewed payroll runs with remarks and audit history.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Processing"),
                new PageDefinition(
                    PageKeys.HrmPayrollDisbursement,
                    "Salary Disbursement",
                    "/HRM/PayrollDisbursement",
                    "Disburse approved payroll runs with payment method, reference and date.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Processing"),
                new PageDefinition(
                    PageKeys.HrmSalarySheet,
                    "Salary Sheet",
                    "/HRM/SalarySheet",
                    "View processed salary lines with pay period, company and status filters.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Reports"),
                new PageDefinition(
                    PageKeys.HrmEmployeePayslip,
                    "Employee Payslip",
                    "/HRM/EmployeePayslip",
                    "View employee-wise payslip earnings and deductions by pay period.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Reports"),
                new PageDefinition(
                    PageKeys.HrmPayrollSummary,
                    "Payroll Summary & History",
                    "/HRM/PayrollSummary",
                    "Review payroll run totals, approval status and disbursement history.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Reports"),
                new PageDefinition(
                    PageKeys.HrmBankTransferReport,
                    "Bank Transfer Report",
                    "/HRM/BankTransferReport",
                    "Review employee net pay with bank account details for salary disbursement.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Reports"),
                new PageDefinition(
                    PageKeys.HrmPayrollCostSummaryReport,
                    "Payroll Cost Summary",
                    "/HRM/PayrollCostSummaryReport",
                    "Summarise payroll cost by company and pay period including earnings, deductions, net pay and employer cost.",
                    Section: "Payroll Management",
                    Subsection: "Payroll Reports"),
                new PageDefinition(
                    PageKeys.HrmEmployeeBenefitAssignment,
                    "Employee Benefit Assignment",
                    "/HRM/EmployeeBenefitAssignment",
                    "Assign employee benefits such as insurance, pension, allowance and wellness programmes.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Benefit Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeBenefitRegister,
                    "Employee Benefit Register",
                    "/HRM/EmployeeBenefitRegister",
                    "Review all employee benefit enrollments by company, benefit type and status.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Benefit Management"),
                new PageDefinition(
                    PageKeys.HrmBonusSetup,
                    "Bonus Setup",
                    "/HRM/BonusSetup",
                    "Configure festival, performance and annual bonus plans with eligibility rules.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Bonus Management"),
                new PageDefinition(
                    PageKeys.HrmFestivalBonus,
                    "Festival Bonus",
                    "/HRM/FestivalBonus",
                    "Prepare, approve and pay festival bonuses to employees by bonus year.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Bonus Management"),
                new PageDefinition(
                    PageKeys.HrmProvidentFundSetup,
                    "Provident Fund Setup",
                    "/HRM/ProvidentFundSetup",
                    "Configure provident fund contribution rates, base, interest and eligibility.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Provident Fund Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeePfContribution,
                    "Employee PF Contribution",
                    "/HRM/EmployeePfContribution",
                    "Record monthly employee and employer provident fund contributions.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Provident Fund Management"),
                new PageDefinition(
                    PageKeys.HrmPfStatement,
                    "PF Statement",
                    "/HRM/PfStatement",
                    "View employee provident fund contributions and balances by year and company.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Provident Fund Management"),
                new PageDefinition(
                    PageKeys.HrmGratuityPolicySetup,
                    "Gratuity Policy Setup",
                    "/HRM/GratuityPolicySetup",
                    "Configure gratuity days, working days, eligibility and maximum payout rules.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Gratuity Management"),
                new PageDefinition(
                    PageKeys.HrmGratuityCalculation,
                    "Gratuity Calculation",
                    "/HRM/GratuityCalculation",
                    "Calculate employee gratuity from service years, last salary and active policy.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Gratuity Management"),
                new PageDefinition(
                    PageKeys.HrmGratuitySettlement,
                    "Gratuity Settlement",
                    "/HRM/GratuitySettlement",
                    "Track gratuity settlement requests, payment references and settlement status.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Gratuity Management"),
                new PageDefinition(
                    PageKeys.HrmLoanApplication,
                    "Loan Application",
                    "/HRM/LoanApplication",
                    "Record employee loan applications with installment plan and interest terms.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Loan Management"),
                new PageDefinition(
                    PageKeys.HrmLoanApproval,
                    "Loan Approval",
                    "/HRM/LoanApproval",
                    "Approve or reject pending employee loan applications with remarks.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Loan Management"),
                new PageDefinition(
                    PageKeys.HrmLoanDisbursement,
                    "Loan Disbursement",
                    "/HRM/LoanDisbursement",
                    "Disburse approved employee loans with payment method and reference.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Loan Management"),
                new PageDefinition(
                    PageKeys.HrmLoanRecovery,
                    "Loan Recovery",
                    "/HRM/LoanRecovery",
                    "Record loan installment recoveries and track outstanding balances.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Loan Management"),
                new PageDefinition(
                    PageKeys.HrmInsurancePolicySetup,
                    "Insurance Policy Setup",
                    "/HRM/InsurancePolicySetup",
                    "Configure employee insurance policies, coverage, premiums and eligibility.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Insurance Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeInsuranceEnrollment,
                    "Employee Insurance Enrollment",
                    "/HRM/EmployeeInsuranceEnrollment",
                    "Enroll employees under insurance policies with nominees, coverage and approval.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Insurance Management"),
                new PageDefinition(
                    PageKeys.HrmInsuranceClaim,
                    "Insurance Claim",
                    "/HRM/InsuranceClaim",
                    "Record employee insurance claims, approve or reject and track settlement.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Insurance Management"),
                new PageDefinition(
                    PageKeys.HrmMedicalBenefitSetup,
                    "Medical Benefit Setup",
                    "/HRM/MedicalBenefitSetup",
                    "Configure medical benefit plans with annual limits, per-visit caps and coverage.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Medical Benefits Management"),
                new PageDefinition(
                    PageKeys.HrmMedicalClaimEntry,
                    "Medical Claim Entry",
                    "/HRM/MedicalClaimEntry",
                    "Enter employee medical expense claims with treatment, provider and diagnosis details.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Medical Benefits Management"),
                new PageDefinition(
                    PageKeys.HrmMedicalClaimApproval,
                    "Medical Claim Approval",
                    "/HRM/MedicalClaimApproval",
                    "Review pending medical claims, approve or reject and mark approved claims paid.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Medical Benefits Management"),
                new PageDefinition(
                    PageKeys.HrmWelfareFundSetup,
                    "Welfare Fund Setup",
                    "/HRM/WelfareFundSetup",
                    "Configure employee welfare funds with contributions, opening balance and assistance limits.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Welfare Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeWelfareRequest,
                    "Employee Welfare Request",
                    "/HRM/EmployeeWelfareRequest",
                    "Record employee welfare assistance requests with fund, amount and reason.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Welfare Management"),
                new PageDefinition(
                    PageKeys.HrmWelfareAssistanceApproval,
                    "Welfare Assistance Approval",
                    "/HRM/WelfareAssistanceApproval",
                    "Approve or reject welfare requests and record assistance disbursement.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Employee Welfare Management"),
                new PageDefinition(
                    PageKeys.HrmEmployeeBenefitSummary,
                    "Employee Benefit Summary",
                    "/HRM/EmployeeBenefitSummary",
                    "Summarise employee benefits, insurance coverage and contributions by employee.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports"),
                new PageDefinition(
                    PageKeys.HrmBonusReport,
                    "Bonus Report",
                    "/HRM/BonusReport",
                    "Review festival bonus entries, amounts, approval and payment status.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports"),
                new PageDefinition(
                    PageKeys.HrmProvidentFundReport,
                    "Provident Fund Report",
                    "/HRM/ProvidentFundReport",
                    "Review monthly employee and employer provident fund contributions.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports"),
                new PageDefinition(
                    PageKeys.HrmGratuityReport,
                    "Gratuity Report",
                    "/HRM/GratuityReport",
                    "Review gratuity settlements with amounts, payment references and status.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports"),
                new PageDefinition(
                    PageKeys.HrmEmployeeLoanReport,
                    "Employee Loan Report",
                    "/HRM/EmployeeLoanReport",
                    "Review employee loans with installments, recovery and outstanding balances.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports"),
                new PageDefinition(
                    PageKeys.HrmInsuranceReport,
                    "Insurance Report",
                    "/HRM/InsuranceReport",
                    "Review employee insurance enrollments with coverage, contributions and claims.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports"),
                new PageDefinition(
                    PageKeys.HrmMedicalClaimReport,
                    "Medical Claim Report",
                    "/HRM/MedicalClaimReport",
                    "Review employee medical claims with treatment, approved amount and status.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports"),
                new PageDefinition(
                    PageKeys.HrmWelfareExpenseReport,
                    "Welfare Expense Report",
                    "/HRM/WelfareExpenseReport",
                    "Review welfare assistance requests with approved amounts and disbursement.",
                    Section: "Employee Benefits & Welfare",
                    Subsection: "Benefits & Welfare Reports")
            ]),

        new ModuleDefinition(
            ModuleKeys.Automation,
            "Automation",
            "Google Sheets lead capture and a real-time Facebook Messenger inbox.",
            "Automation",
            "\u26A1",
            IsHostOnly: false,
            Pages:
            [
                new PageDefinition(PageKeys.AutomationGoogleSheet, "Google Sheet", "/Automation/GoogleSheet", "Live sheet activity and secure ingress settings."),
                new PageDefinition(PageKeys.AutomationFacebookMessenger, "Facebook Messenger", "/Automation/FacebookMessenger", "Connect multiple Facebook Pages and chat in real time.")
            ])
    ];

    public static IReadOnlyList<ModuleDefinition> All => Definitions;

    public static IReadOnlyList<ModuleDefinition> HostModules =>
        Definitions.Where(m => m.IsHostOnly).ToList();

    public static IReadOnlyList<ModuleDefinition> TenantModules =>
        Definitions.Where(m => !m.IsHostOnly).ToList();

    public static IReadOnlyList<PageDefinition> AllPages =>
        Definitions.SelectMany(m => m.Pages).ToList();

    public static IReadOnlyList<PageDefinition> TenantPages =>
        TenantModules.SelectMany(m => m.Pages).ToList();

    public static ModuleDefinition? FindModule(string key) =>
        Definitions.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase));

    public static PageDefinition? FindPage(string key) =>
        AllPages.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));

    public static ModuleDefinition? FindModuleForPage(string pageKey) =>
        Definitions.FirstOrDefault(m => m.Pages.Any(p =>
            string.Equals(p.Key, pageKey, StringComparison.OrdinalIgnoreCase)));

    public static bool IsHostOnlyPage(string pageKey) =>
        FindModuleForPage(pageKey)?.IsHostOnly ?? true;
}
