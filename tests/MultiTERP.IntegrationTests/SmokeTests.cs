using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Infrastructure.Persistence.Interceptors;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class SmokeTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public SmokeTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_page_is_public()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("MultiTERP", html);
        Assert.Contains("Tenant code", html);
    }

    [Fact]
    public async Task Host_can_login_and_open_the_tenant_console()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");

        var response = await PostLoginAsync(client, token, "host@multiterp.local", "Host@12345", tenantSlug: null);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/Administration/Tenants", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("Tenant directory", html);
    }

    [Fact]
    public async Task Tenant_user_sees_only_own_tenant_crm_data()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");

        await PostLoginAsync(client, token, "user@acme.local", "User@12345", tenantSlug: "acme");

        var response = await client.GetAsync("/CRM/CustomerTypes");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = await client.GetStringAsync("/CRM/CustomerTypes/List");
        Assert.Contains("VIP", data);
        Assert.DoesNotContain("Standard", data);
    }

    [Fact]
    public async Task Tenant_user_cannot_open_host_console()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, token, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var response = await client.GetAsync("/Administration/Tenants");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("AccessDenied", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Tenant_admin_can_open_every_module_page_and_permission_matrix()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, token, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pages = new[]
        {
            "/",
            "/CRM/Dashboard",
            "/CRM/Dashboard/SalesExecutive",
            "/CRM/MonthlyTargets",
            "/CRM/CustomerTypes",
            "/CRM/LeadSources",
            "/CRM/LeadStages",
            "/CRM/SalesPipelines",
            "/CRM/Services",
            "/CRM/Leads",
            "/CRM/LeadStageHistories",
            "/HRM/CompanySetup",
            "/HRM/BranchSetup",
            "/HRM/DepartmentSetup",
            "/HRM/SectionSetup",
            "/HRM/DesignationSetup",
            "/HRM/JobGradeSetup",
            "/HRM/EmployeeTypeSetup",
            "/HRM/ShiftManagement",
            "/HRM/AttendancePolicy",
            "/HRM/ShiftSchedule",
            "/HRM/EmployeeShiftAssignment",
            "/HRM/ShiftRotation",
            "/HRM/WeeklyOffSetup",
            "/HRM/HolidayCalendar",
            "/HRM/OfficeTimeSetup",
            "/HRM/OvertimePolicy",
            "/HRM/AttendanceDeviceSetup",
            "/HRM/AttendanceLocationSetup",
            "/HRM/EmployeeBiometricMapping",
            "/HRM/DeviceConnectionCodes",
            "/HRM/DeviceSyncStatus",
            "/HRM/DailyAttendance",
            "/HRM/UnmatchedPunches",
            "/HRM/ManualAttendanceEntry",
            "/HRM/AttendanceCorrection",
            "/HRM/MissingAttendance",
            "/HRM/AttendanceRegularization",
            "/HRM/AttendanceApproval",
            "/HRM/EmployeeCheckInOut",
            "/HRM/BulkAttendanceProcessing",
            "/HRM/AttendanceImport",
            "/HRM/AttendanceDeviceLogs",
            "/HRM/PunchMachineAttendance",
            "/HRM/AttendanceMonitoring/Dashboard",
            "/HRM/AttendanceMonitoring/PresentEmployees",
            "/HRM/AttendanceMonitoring/AbsentEmployees",
            "/HRM/AttendanceMonitoring/LateEmployees",
            "/HRM/AttendanceMonitoring/EarlyOutEmployees",
            "/HRM/AttendanceMonitoring/MissingPunch",
            "/HRM/AttendanceMonitoring/OnLeaveEmployees",
            "/HRM/AttendanceMonitoring/OutOfOffice",
            "/HRM/AttendanceMonitoring/Live",
            "/HRM/AttendanceMonitoring/History",
            "/HRM/OvertimeRequest",
            "/HRM/OvertimeEntry",
            "/HRM/OvertimeApproval",
            "/HRM/OvertimeCalculation",
            "/HRM/OvertimeSummary",
            "/HRM/OvertimeAdjustment",
            "/HRM/LeaveType",
            "/HRM/LeavePolicy",
            "/HRM/LeaveCarryForwardRule",
            "/HRM/LeaveEncashmentRule",
            "/HRM/LeaveOpeningBalance",
            "/HRM/LeaveYearSelection",
            "/HRM/LeaveApplication",
            "/HRM/LeaveHalfDayFullDay",
            "/HRM/LeaveReason",
            "/HRM/LeaveSupportingDocument",
            "/HRM/LeavePendingApplication",
            "/HRM/LeaveApproveReject",
            "/HRM/LeaveApprovalLevel",
            "/HRM/LeaveBalanceAdjustment",
            "/HRM/LeaveManualCorrection",
            "/HRM/LeaveAdjustmentReason",
            "/HRM/LeaveEmployeeBalance",
            "/HRM/LeaveBalanceSummary",
            "/HRM/LeaveCompanyDepartmentBalance",
            "/HRM/LeaveEmployeeHistory",
            "/HRM/LeaveHistoryStatus",
            "/HRM/LeavePreviousRecords",
            "/HRM/LeaveSetup",
            "/HRM/LeaveApproval",
            "/HRM/LeaveAdjustment",
            "/HRM/LeaveBalance",
            "/HRM/LeaveHistory",
            "/HRM/EmployeeEntry",
            "/HRM/EmployeeInformation",
            "/HRM/SalaryComponent",
            "/HRM/SalaryStructure",
            "/HRM/EmployeeSalaryAssignment",
            "/HRM/PayrollPolicyRule",
            "/HRM/SalaryIncrement",
            "/HRM/BonusIncentive",
            "/HRM/PayrollDeduction",
            "/HRM/PayrollInput",
            "/HRM/PayrollProcessing",
            "/HRM/PayrollReview",
            "/HRM/PayrollApproval",
            "/HRM/PayrollDisbursement",
            "/HRM/SalarySheet",
            "/HRM/EmployeePayslip",
            "/HRM/PayrollSummary",
            "/HRM/EmployeeBenefitAssignment",
            "/HRM/EmployeeBenefitRegister",
            "/HRM/BonusSetup",
            "/HRM/FestivalBonus",
            "/HRM/ProvidentFundSetup",
            "/HRM/EmployeePfContribution",
            "/HRM/PfStatement",
            "/HRM/GratuityPolicySetup",
            "/HRM/GratuityCalculation",
            "/HRM/GratuitySettlement",
            "/HRM/LoanApplication",
            "/HRM/LoanApproval",
            "/HRM/LoanDisbursement",
            "/HRM/LoanRecovery",
            "/HRM/InsurancePolicySetup",
            "/HRM/EmployeeInsuranceEnrollment",
            "/HRM/InsuranceClaim",
            "/HRM/MedicalBenefitSetup",
            "/HRM/MedicalClaimEntry",
            "/HRM/MedicalClaimApproval",
            "/HRM/WelfareFundSetup",
            "/HRM/EmployeeWelfareRequest",
            "/HRM/WelfareAssistanceApproval",
            "/HRM/EmployeeBenefitSummary",
            "/HRM/BonusReport",
            "/HRM/ProvidentFundReport",
            "/HRM/GratuityReport",
            "/HRM/EmployeeLoanReport",
            "/HRM/InsuranceReport",
            "/HRM/MedicalClaimReport",
            "/HRM/WelfareExpenseReport",
            "/HRM/OrganizationStructureReport",
            "/HRM/EmployeeMasterReport",
            "/HRM/EmployeeHeadcountReport",
            "/HRM/EmployeeMovementReport",
            "/HRM/EmployeeAttritionReport",
            "/HRM/DailyAttendanceRegisterReport",
            "/HRM/MonthlyAttendanceSummaryReport",
            "/HRM/AbsenteeismReport",
            "/HRM/OvertimeReport",
            "/HRM/LeaveUtilizationReport",
            "/HRM/LeaveLiabilityReport",
            "/HRM/MonthlyLeaveReport",
            "/HRM/LeaveAdjustmentReport",
            "/HRM/BankTransferReport",
            "/HRM/PayrollCostSummaryReport",
            "/Administration/Users"
        };

        foreach (var page in pages)
        {
            var response = await client.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var adminDashboard = await client.GetStringAsync("/CRM/Dashboard");
        Assert.Contains("chart.umd.min.js", adminDashboard);
        Assert.Contains("js/CRM/Dashboard.js", adminDashboard);
        Assert.Contains("id=\"crmDashboardData\"", adminDashboard);
        Assert.Contains("id=\"crmFunnelChart\"", adminDashboard);
        Assert.Contains("id=\"crmTargetChart\"", adminDashboard);
        Assert.Contains("Team monthly target", adminDashboard);
        Assert.Contains("Owner leaderboard", adminDashboard);

        var salesDashboard = await client.GetStringAsync("/CRM/Dashboard/SalesExecutive");
        Assert.Contains("chart.umd.min.js", salesDashboard);
        Assert.Contains("js/CRM/Dashboard.js", salesDashboard);
        Assert.Contains("id=\"crmDashboardData\"", salesDashboard);
        Assert.Contains("My sales cockpit", salesDashboard);
        Assert.Contains("My monthly target", salesDashboard);

        var usersHtml = await client.GetStringAsync("/Administration/Users");
        var userId = ExtractUserId(usersHtml, "user@acme.local");
        Assert.False(string.IsNullOrWhiteSpace(userId));
        Assert.Contains("action=\"/Account/Logout\"", usersHtml);
        Assert.Contains("class=\"breadcrumbs\"", usersHtml);

        var matrixResponse = await client.GetAsync($"/Administration/Permissions/Edit?userId={userId}");
        var matrixHtml = await matrixResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, matrixResponse.StatusCode);
        Assert.Contains("Effective", matrixHtml);
        Assert.Contains("Admin only", matrixHtml);
        Assert.Contains("CRM.Dashboard", matrixHtml);
        Assert.Contains("CRM.SalesExecutiveDashboard", matrixHtml);
        Assert.Contains("CRM.MonthlyTargets", matrixHtml);
        Assert.Contains("CRM.CustomerTypes", matrixHtml);
        Assert.Contains("CRM.LeadSources", matrixHtml);
        Assert.Contains("CRM.LeadStages", matrixHtml);
        Assert.Contains("CRM.SalesPipelines", matrixHtml);
        Assert.Contains("CRM.Services", matrixHtml);
        Assert.Contains("CRM.Leads", matrixHtml);
        Assert.Contains("CRM.LeadStageHistories", matrixHtml);
        Assert.Contains("HRM.CompanySetup", matrixHtml);
        Assert.Contains("HRM.BranchSetup", matrixHtml);
        Assert.Contains("HRM.DepartmentSetup", matrixHtml);
        Assert.Contains("HRM.SectionSetup", matrixHtml);
        Assert.Contains("HRM.DesignationSetup", matrixHtml);
        Assert.Contains("HRM.JobGradeSetup", matrixHtml);
        Assert.Contains("HRM.EmployeeTypeSetup", matrixHtml);
        Assert.Contains("HRM.ShiftManagement", matrixHtml);
        Assert.Contains("HRM.AttendancePolicy", matrixHtml);
        Assert.Contains("HRM.ShiftSchedule", matrixHtml);
        Assert.Contains("HRM.EmployeeShiftAssignment", matrixHtml);
        Assert.Contains("HRM.ShiftRotation", matrixHtml);
        Assert.Contains("HRM.WeeklyOffSetup", matrixHtml);
        Assert.Contains("HRM.HolidayCalendar", matrixHtml);
        Assert.DoesNotContain("HRM.GraceTimeSetup", matrixHtml);
        Assert.Contains("HRM.OfficeTimeSetup", matrixHtml);
        Assert.DoesNotContain("HRM.LateEarlyOutPolicy", matrixHtml);
        Assert.Contains("HRM.OvertimePolicy", matrixHtml);
        Assert.Contains("HRM.AttendanceDeviceSetup", matrixHtml);
        Assert.Contains("HRM.AttendanceLocationSetup", matrixHtml);
        Assert.Contains("HRM.DailyAttendance", matrixHtml);
        Assert.Contains("HRM.ManualAttendanceEntry", matrixHtml);
        Assert.Contains("HRM.AttendanceCorrection", matrixHtml);
        Assert.Contains("HRM.MissingAttendance", matrixHtml);
        Assert.Contains("HRM.AttendanceRegularization", matrixHtml);
        Assert.Contains("HRM.AttendanceApproval", matrixHtml);
        Assert.Contains("HRM.EmployeeCheckInOut", matrixHtml);
        Assert.Contains("HRM.BulkAttendanceProcessing", matrixHtml);
        Assert.Contains("HRM.AttendanceImport", matrixHtml);
        Assert.Contains("HRM.AttendanceDeviceLogs", matrixHtml);
        Assert.Contains("HRM.PunchMachineAttendance", matrixHtml);
        Assert.Contains("HRM.EmployeeBiometricMapping", matrixHtml);
        Assert.Contains("HRM.UnmatchedPunches", matrixHtml);
        Assert.Contains("HRM.DeviceSyncStatus", matrixHtml);
        Assert.Contains("HRM.DeviceConnectionCodes", matrixHtml);
        Assert.Contains("HRM.AttendanceDashboard", matrixHtml);
        Assert.Contains("HRM.PresentEmployees", matrixHtml);
        Assert.Contains("HRM.AbsentEmployees", matrixHtml);
        Assert.Contains("HRM.LateEmployees", matrixHtml);
        Assert.Contains("HRM.EarlyOutEmployees", matrixHtml);
        Assert.Contains("HRM.MissingPunch", matrixHtml);
        Assert.Contains("HRM.OnLeaveEmployees", matrixHtml);
        Assert.Contains("HRM.OutOfOffice", matrixHtml);
        Assert.Contains("HRM.LiveAttendance", matrixHtml);
        Assert.Contains("HRM.EmployeeAttendanceHistory", matrixHtml);
        Assert.Contains("HRM.OvertimeRequest", matrixHtml);
        Assert.Contains("HRM.OvertimeEntry", matrixHtml);
        Assert.Contains("HRM.OvertimeApproval", matrixHtml);
        Assert.Contains("HRM.OvertimeCalculation", matrixHtml);
        Assert.Contains("HRM.OvertimeSummary", matrixHtml);
        Assert.Contains("HRM.OvertimeAdjustment", matrixHtml);
        Assert.Contains("Attendance Management / Attendance Configuration", matrixHtml);
        Assert.Contains("Attendance Management / Daily Attendance Management", matrixHtml);
        Assert.Contains("Attendance Management / Attendance Monitoring", matrixHtml);
        Assert.Contains("Overtime Management / Overtime Processing", matrixHtml);
        Assert.Contains("HRM.LeaveType", matrixHtml);
        Assert.Contains("HRM.LeavePolicy", matrixHtml);
        Assert.Contains("HRM.LeaveCarryForwardRule", matrixHtml);
        Assert.Contains("HRM.LeaveEncashmentRule", matrixHtml);
        Assert.Contains("HRM.LeaveOpeningBalance", matrixHtml);
        Assert.Contains("HRM.LeaveYearSelection", matrixHtml);
        Assert.Contains("HRM.LeaveApplication", matrixHtml);
        Assert.Contains("HRM.LeaveHalfDayFullDay", matrixHtml);
        Assert.Contains("HRM.LeaveReason", matrixHtml);
        Assert.Contains("HRM.LeaveSupportingDocument", matrixHtml);
        Assert.Contains("HRM.LeavePendingApplication", matrixHtml);
        Assert.Contains("HRM.LeaveApproveReject", matrixHtml);
        Assert.Contains("HRM.LeaveApprovalLevel", matrixHtml);
        Assert.Contains("HRM.LeaveBalanceAdjustment", matrixHtml);
        Assert.Contains("HRM.LeaveManualCorrection", matrixHtml);
        Assert.Contains("HRM.LeaveAdjustmentReason", matrixHtml);
        Assert.Contains("HRM.LeaveEmployeeBalance", matrixHtml);
        Assert.Contains("HRM.LeaveBalanceSummary", matrixHtml);
        Assert.Contains("HRM.LeaveCompanyDepartmentBalance", matrixHtml);
        Assert.Contains("HRM.LeaveEmployeeHistory", matrixHtml);
        Assert.Contains("HRM.LeaveHistoryStatus", matrixHtml);
        Assert.Contains("HRM.LeavePreviousRecords", matrixHtml);
        Assert.Contains("HRM.LeaveAdjustment", matrixHtml);
        Assert.Contains("HRM.LeaveBalance", matrixHtml);
        Assert.Contains("HRM.LeaveHistory", matrixHtml);
        Assert.Contains("Leave Management", matrixHtml);
        Assert.Contains("HRM.EmployeeEntry", matrixHtml);
        Assert.Contains("HRM.EmployeeInformation", matrixHtml);
        Assert.Contains("HRM.SalaryComponent", matrixHtml);
        Assert.Contains("HRM.SalaryStructure", matrixHtml);
        Assert.Contains("HRM.EmployeeSalaryAssignment", matrixHtml);
        Assert.Contains("HRM.PayrollPolicyRule", matrixHtml);
        Assert.Contains("HRM.SalaryIncrement", matrixHtml);
        Assert.Contains("HRM.BonusIncentive", matrixHtml);
        Assert.Contains("HRM.PayrollDeduction", matrixHtml);
        Assert.Contains("HRM.PayrollInput", matrixHtml);
        Assert.Contains("HRM.PayrollProcessing", matrixHtml);
        Assert.Contains("HRM.PayrollReview", matrixHtml);
        Assert.Contains("HRM.PayrollApproval", matrixHtml);
        Assert.Contains("HRM.PayrollDisbursement", matrixHtml);
        Assert.Contains("HRM.SalarySheet", matrixHtml);
        Assert.Contains("HRM.EmployeePayslip", matrixHtml);
        Assert.Contains("HRM.PayrollSummary", matrixHtml);
        Assert.Contains("Payroll Management / Payroll Setup", matrixHtml);
        Assert.Contains("Payroll Management / Payroll Preparation", matrixHtml);
        Assert.Contains("Payroll Management / Payroll Processing", matrixHtml);
        Assert.Contains("Payroll Management / Payroll Reports", matrixHtml);
        Assert.Contains("HRM.EmployeeBenefitAssignment", matrixHtml);
        Assert.Contains("HRM.EmployeeBenefitRegister", matrixHtml);
        Assert.Contains("HRM.BonusSetup", matrixHtml);
        Assert.Contains("HRM.FestivalBonus", matrixHtml);
        Assert.Contains("HRM.ProvidentFundSetup", matrixHtml);
        Assert.Contains("HRM.EmployeePfContribution", matrixHtml);
        Assert.Contains("HRM.PfStatement", matrixHtml);
        Assert.Contains("HRM.GratuityPolicySetup", matrixHtml);
        Assert.Contains("HRM.GratuityCalculation", matrixHtml);
        Assert.Contains("HRM.GratuitySettlement", matrixHtml);
        Assert.Contains("HRM.LoanApplication", matrixHtml);
        Assert.Contains("HRM.LoanApproval", matrixHtml);
        Assert.Contains("HRM.LoanDisbursement", matrixHtml);
        Assert.Contains("HRM.LoanRecovery", matrixHtml);
        Assert.Contains("HRM.InsurancePolicySetup", matrixHtml);
        Assert.Contains("HRM.EmployeeInsuranceEnrollment", matrixHtml);
        Assert.Contains("HRM.InsuranceClaim", matrixHtml);
        Assert.Contains("HRM.MedicalBenefitSetup", matrixHtml);
        Assert.Contains("HRM.MedicalClaimEntry", matrixHtml);
        Assert.Contains("HRM.MedicalClaimApproval", matrixHtml);
        Assert.Contains("HRM.WelfareFundSetup", matrixHtml);
        Assert.Contains("HRM.EmployeeWelfareRequest", matrixHtml);
        Assert.Contains("HRM.WelfareAssistanceApproval", matrixHtml);
        Assert.Contains("HRM.EmployeeBenefitSummary", matrixHtml);
        Assert.Contains("HRM.BonusReport", matrixHtml);
        Assert.Contains("HRM.ProvidentFundReport", matrixHtml);
        Assert.Contains("HRM.GratuityReport", matrixHtml);
        Assert.Contains("HRM.EmployeeLoanReport", matrixHtml);
        Assert.Contains("HRM.InsuranceReport", matrixHtml);
        Assert.Contains("HRM.MedicalClaimReport", matrixHtml);
        Assert.Contains("HRM.WelfareExpenseReport", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Employee Benefit Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Bonus Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Provident Fund Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Gratuity Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Employee Loan Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Insurance Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Medical Benefits Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Employee Welfare Management", matrixHtml);
        Assert.Contains("Employee Benefits &amp; Welfare / Benefits &amp; Welfare Reports", matrixHtml);
        Assert.Contains("HRM.OrganizationStructureReport", matrixHtml);
        Assert.Contains("Organization / Organization Reports", matrixHtml);
        Assert.Contains("HRM.EmployeeMasterReport", matrixHtml);
        Assert.Contains("HRM.EmployeeHeadcountReport", matrixHtml);
        Assert.Contains("HRM.EmployeeMovementReport", matrixHtml);
        Assert.Contains("HRM.EmployeeAttritionReport", matrixHtml);
        Assert.Contains("Employee Management / Employee Reports", matrixHtml);
        Assert.Contains("HRM.DailyAttendanceRegisterReport", matrixHtml);
        Assert.Contains("HRM.MonthlyAttendanceSummaryReport", matrixHtml);
        Assert.Contains("HRM.AbsenteeismReport", matrixHtml);
        Assert.Contains("HRM.OvertimeReport", matrixHtml);
        Assert.Contains("Attendance Management / Attendance Reports", matrixHtml);
        Assert.Contains("HRM.LeaveUtilizationReport", matrixHtml);
        Assert.Contains("HRM.LeaveLiabilityReport", matrixHtml);
        Assert.Contains("HRM.MonthlyLeaveReport", matrixHtml);
        Assert.Contains("HRM.LeaveAdjustmentReport", matrixHtml);
        Assert.Contains("Leave Management / Leave Reports", matrixHtml);
        Assert.Contains("HRM.BankTransferReport", matrixHtml);
        Assert.Contains("HRM.PayrollCostSummaryReport", matrixHtml);
        Assert.Contains("Employee Management", matrixHtml);
        Assert.Contains("Organization", matrixHtml);
        Assert.DoesNotContain("HRM.Employees", matrixHtml);
        Assert.DoesNotContain("HRM.Departments", matrixHtml);

        var hrmDirectory = await client.GetStringAsync("/Pages?module=HRM");
        var leaveSectionIndex = hrmDirectory.IndexOf("data-section-key=\"Leave Management\"", StringComparison.Ordinal);
        var overtimeSectionIndex = hrmDirectory.IndexOf("data-section-key=\"Overtime Management\"", StringComparison.Ordinal);
        var payrollSectionIndex = hrmDirectory.IndexOf("data-section-key=\"Payroll Management\"", StringComparison.Ordinal);
        Assert.True(leaveSectionIndex >= 0);
        Assert.True(overtimeSectionIndex > leaveSectionIndex);
        Assert.True(payrollSectionIndex > overtimeSectionIndex);
        Assert.Contains("data-subsection-key=\"Overtime Setup\"", hrmDirectory);
        Assert.Contains("data-subsection-key=\"Overtime Processing\"", hrmDirectory);
        Assert.Contains("data-subsection-key=\"Overtime Reports\"", hrmDirectory);

        var overtimeEntryHtml = await client.GetStringAsync("/HRM/OvertimeEntry");
        Assert.Contains("data-hrm-org-select=\"branch\"", overtimeEntryHtml);
        Assert.Contains("data-hrm-org-select=\"department\"", overtimeEntryHtml);
        Assert.Contains("data-hrm-org-select=\"section\"", overtimeEntryHtml);

        var bonusIncentiveHtml = await client.GetStringAsync("/HRM/BonusIncentive");
        Assert.Contains("data-hrm-org-select=\"department\"", bonusIncentiveHtml);
        Assert.Contains("data-hrm-org-select=\"section\"", bonusIncentiveHtml);
    }

    [Fact]
    public async Task Tenant_admin_can_update_company_setup_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/CompanySetup");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("Company profile", pageHtml);
        Assert.Contains("Organization", pageHtml);
        Assert.Contains("companySetupSave", pageHtml);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/CompanySetup");
        var update = await adminClient.PostAsync("/HRM/CompanySetup/Update", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["CompanyName"] = "Acme Global",
                ["LegalName"] = "Acme Global Ltd.",
                ["Email"] = "hq@acme.example",
                ["CurrencyCode"] = "usd",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var updateBody = await update.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Contains("\"success\":true", updateBody);

        // Tenant isolation: the other tenant keeps its own company profile.
        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexPage = await globexClient.GetStringAsync("/HRM/CompanySetup");
        Assert.Contains("Globex Inc.", globexPage);
        Assert.DoesNotContain("Acme Global", globexPage);

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var readOnlyPage = await userClient.GetAsync("/HRM/CompanySetup");
        var readOnlyHtml = await readOnlyPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, readOnlyPage.StatusCode);
        Assert.Contains("Acme Global", readOnlyHtml);
        Assert.Contains("Read only", readOnlyHtml);
        Assert.DoesNotContain("companySetupSave", readOnlyHtml);

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/CompanySetup");
        var forbidden = await userClient.PostAsync("/HRM/CompanySetup/Update", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["CompanyName"] = "Unauthorized Rename",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_branch_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/BranchSetup");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("BranchSetupGrid", pageHtml);
        Assert.Contains("js/HRM/BranchSetup.js", pageHtml);

        var seeded = await adminClient.GetStringAsync("/HRM/BranchSetup/List");
        Assert.Contains("Acme Headquarters", seeded);
        Assert.Contains("ACME-HQ", seeded);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/BranchSetup");
        var create = await adminClient.PostAsync("/HRM/BranchSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Acme West",
                ["Code"] = " acme-west ",
                ["ContactPerson"] = "Taylor Reed",
                ["Email"] = "west@acme.example",
                ["Phone"] = "+1 555 0111",
                ["City"] = "Denver",
                ["State"] = "CO",
                ["Country"] = "United States",
                ["IsHeadOffice"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal("ACME-WEST", createJson.RootElement.GetProperty("data").GetProperty("code").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/BranchSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Branch",
                ["Code"] = "ACME-WEST",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var list = await adminClient.GetStringAsync("/HRM/BranchSetup/List");
        using (var listJson = JsonDocument.Parse(list))
        {
            var headOffices = listJson.RootElement.EnumerateArray()
                .Where(item => item.GetProperty("isHeadOffice").GetBoolean())
                .Select(item => item.GetProperty("code").GetString())
                .ToList();
            Assert.Single(headOffices);
            Assert.Equal("ACME-WEST", headOffices[0]);
        }

        var update = await adminClient.PostAsync($"/HRM/BranchSetup/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Acme West Coast",
                ["Code"] = "ACME-WEST",
                ["ContactPerson"] = "Taylor Reed",
                ["Email"] = "west@acme.example",
                ["Phone"] = "+1 555 0111",
                ["City"] = "Seattle",
                ["State"] = "WA",
                ["Country"] = "United States",
                ["IsHeadOffice"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Contains("Acme West Coast", await adminClient.GetStringAsync("/HRM/BranchSetup/List"));

        // Tenant isolation: Globex only sees its own branches.
        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await globexClient.GetStringAsync("/HRM/BranchSetup/List");
        Assert.Contains("Globex Headquarters", globexList);
        Assert.DoesNotContain("Acme West Coast", globexList);

        // Standard users can read branches but cannot write them.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/BranchSetup");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("BranchSetupGrid", userPageHtml);
        Assert.Contains("data-can-create=\"false\"", userPageHtml);
        Assert.Contains("Acme West Coast", await userClient.GetStringAsync("/HRM/BranchSetup/List"));

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/BranchSetup");
        var forbidden = await userClient.PostAsync("/HRM/BranchSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Branch",
                ["Code"] = "NOPE",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await adminClient.PostAsync($"/HRM/BranchSetup/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("Acme West Coast", await adminClient.GetStringAsync("/HRM/BranchSetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_department_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/DepartmentSetup");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("DepartmentSetupGrid", pageHtml);
        Assert.Contains("js/HRM/DepartmentSetup.js", pageHtml);

        var seeded = await adminClient.GetStringAsync("/HRM/DepartmentSetup/List");
        Assert.Contains("Engineering", seeded);
        Assert.Contains("ENG", seeded);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/DepartmentSetup");
        var create = await adminClient.PostAsync("/HRM/DepartmentSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Acme Support",
                ["Code"] = " acme-sup ",
                ["Description"] = "Customer support",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal("ACME-SUP", createJson.RootElement.GetProperty("data").GetProperty("code").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/DepartmentSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Department",
                ["Code"] = "ACME-SUP",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var update = await adminClient.PostAsync($"/HRM/DepartmentSetup/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Acme Client Support",
                ["Code"] = "ACME-SUP",
                ["Description"] = "Client support and onboarding",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedList = await adminClient.GetStringAsync("/HRM/DepartmentSetup/List");
        Assert.Contains("Acme Client Support", updatedList);
        Assert.Contains("Client support and onboarding", updatedList);

        // Tenant isolation: Globex only sees its own departments.
        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await globexClient.GetStringAsync("/HRM/DepartmentSetup/List");
        Assert.Contains("Operations", globexList);
        Assert.DoesNotContain("Acme Client Support", globexList);

        // Standard users can read departments but cannot write them.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/DepartmentSetup");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("DepartmentSetupGrid", userPageHtml);
        Assert.Contains("data-can-create=\"false\"", userPageHtml);
        Assert.Contains("Acme Client Support", await userClient.GetStringAsync("/HRM/DepartmentSetup/List"));

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/DepartmentSetup");
        var forbidden = await userClient.PostAsync("/HRM/DepartmentSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Department",
                ["Code"] = "NOPE",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await adminClient.PostAsync($"/HRM/DepartmentSetup/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("Acme Client Support", await adminClient.GetStringAsync("/HRM/DepartmentSetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_section_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/SectionSetup");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("SectionSetupGrid", pageHtml);
        Assert.Contains("js/HRM/SectionSetup.js", pageHtml);

        var seeded = await adminClient.GetStringAsync("/HRM/SectionSetup/List");
        Assert.Contains("Product Development", seeded);
        Assert.Contains("DEV", seeded);

        var departmentsJson = await adminClient.GetStringAsync("/HRM/DepartmentSetup/List");
        using var departments = JsonDocument.Parse(departmentsJson);
        var engineeringId = departments.RootElement.EnumerateArray()
            .Single(department => department.GetProperty("code").GetString() == "ENG")
            .GetProperty("id").GetGuid();

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/SectionSetup");
        var create = await adminClient.PostAsync("/HRM/SectionSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["DepartmentId"] = engineeringId.ToString(),
                ["Name"] = " Quality Assurance ",
                ["Code"] = " qa ",
                ["Description"] = "Quality engineering",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal("QA", createJson.RootElement.GetProperty("data").GetProperty("code").GetString());
        Assert.Equal("Engineering", createJson.RootElement.GetProperty("data").GetProperty("departmentName").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/SectionSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["DepartmentId"] = engineeringId.ToString(),
                ["Name"] = "Duplicate Section",
                ["Code"] = "QA",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var update = await adminClient.PostAsync($"/HRM/SectionSetup/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["DepartmentId"] = engineeringId.ToString(),
                ["Name"] = "Quality Engineering",
                ["Code"] = "QA",
                ["Description"] = "Quality engineering and release readiness",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedList = await adminClient.GetStringAsync("/HRM/SectionSetup/List");
        Assert.Contains("Quality Engineering", updatedList);
        Assert.Contains("Quality engineering and release readiness", updatedList);

        // A department that still owns sections cannot be deleted.
        var blockedDepartmentDelete = await adminClient.PostAsync(
            $"/HRM/DepartmentSetup/Delete/{engineeringId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, blockedDepartmentDelete.StatusCode);
        Assert.Contains("sections", await blockedDepartmentDelete.Content.ReadAsStringAsync());

        // Tenant isolation: Globex only sees its own sections.
        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await globexClient.GetStringAsync("/HRM/SectionSetup/List");
        Assert.Contains("Logistics", globexList);
        Assert.DoesNotContain("Quality Engineering", globexList);

        // Standard users can read sections but cannot write them.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/SectionSetup");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("SectionSetupGrid", userPageHtml);
        Assert.Contains("data-can-create=\"false\"", userPageHtml);
        Assert.Contains("Quality Engineering", await userClient.GetStringAsync("/HRM/SectionSetup/List"));

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/SectionSetup");
        var forbidden = await userClient.PostAsync("/HRM/SectionSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["DepartmentId"] = engineeringId.ToString(),
                ["Name"] = "Unauthorized Section",
                ["Code"] = "NOPE",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await adminClient.PostAsync($"/HRM/SectionSetup/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("Quality Engineering", await adminClient.GetStringAsync("/HRM/SectionSetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_designation_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/DesignationSetup");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("DesignationSetupGrid", pageHtml);
        Assert.Contains("js/HRM/DesignationSetup.js", pageHtml);

        var seeded = await adminClient.GetStringAsync("/HRM/DesignationSetup/List");
        Assert.Contains("Software Engineer", seeded);
        Assert.Contains("SWE", seeded);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/DesignationSetup");
        var create = await adminClient.PostAsync("/HRM/DesignationSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = " Senior QA Engineer ",
                ["Code"] = " sr-qa ",
                ["Description"] = "Quality assurance lead",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal("SR-QA", createJson.RootElement.GetProperty("data").GetProperty("code").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/DesignationSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Designation",
                ["Code"] = "SR-QA",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var update = await adminClient.PostAsync($"/HRM/DesignationSetup/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Principal QA Engineer",
                ["Code"] = "SR-QA",
                ["Description"] = "Quality assurance and release strategy",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedList = await adminClient.GetStringAsync("/HRM/DesignationSetup/List");
        Assert.Contains("Principal QA Engineer", updatedList);
        Assert.Contains("Quality assurance and release strategy", updatedList);

        // Tenant isolation: Globex only sees its own designations.
        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await globexClient.GetStringAsync("/HRM/DesignationSetup/List");
        Assert.Contains("Operations Manager", globexList);
        Assert.DoesNotContain("Principal QA Engineer", globexList);

        // Standard users can read designations but cannot write them.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/DesignationSetup");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("DesignationSetupGrid", userPageHtml);
        Assert.Contains("data-can-create=\"false\"", userPageHtml);
        Assert.Contains("Principal QA Engineer", await userClient.GetStringAsync("/HRM/DesignationSetup/List"));

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/DesignationSetup");
        var forbidden = await userClient.PostAsync("/HRM/DesignationSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Designation",
                ["Code"] = "NOPE",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await adminClient.PostAsync($"/HRM/DesignationSetup/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("Principal QA Engineer", await adminClient.GetStringAsync("/HRM/DesignationSetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_job_grade_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/JobGradeSetup");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("JobGradeSetupGrid", pageHtml);
        Assert.Contains("js/HRM/JobGradeSetup.js", pageHtml);

        var seeded = await adminClient.GetStringAsync("/HRM/JobGradeSetup/List");
        Assert.Contains("Senior Professional", seeded);
        Assert.Contains("JG-4", seeded);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/JobGradeSetup");
        var create = await adminClient.PostAsync("/HRM/JobGradeSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = " Staff Engineer ",
                ["Code"] = " staff ",
                ["Description"] = "Engineering career track",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal("STAFF", createJson.RootElement.GetProperty("data").GetProperty("code").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/JobGradeSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Grade",
                ["Code"] = "STAFF",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var update = await adminClient.PostAsync($"/HRM/JobGradeSetup/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Principal Engineer",
                ["Code"] = "STAFF",
                ["Description"] = "Architecture and mentoring",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedList = await adminClient.GetStringAsync("/HRM/JobGradeSetup/List");
        Assert.Contains("Principal Engineer", updatedList);
        Assert.Contains("Architecture and mentoring", updatedList);

        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await globexClient.GetStringAsync("/HRM/JobGradeSetup/List");
        Assert.Contains("Operations Lead", globexList);
        Assert.DoesNotContain("Principal Engineer", globexList);

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/JobGradeSetup");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("JobGradeSetupGrid", userPageHtml);
        Assert.Contains("data-can-create=\"false\"", userPageHtml);
        Assert.Contains("Principal Engineer", await userClient.GetStringAsync("/HRM/JobGradeSetup/List"));

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/JobGradeSetup");
        var forbidden = await userClient.PostAsync("/HRM/JobGradeSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Grade",
                ["Code"] = "NOPE",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await adminClient.PostAsync($"/HRM/JobGradeSetup/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("Principal Engineer", await adminClient.GetStringAsync("/HRM/JobGradeSetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_an_employee_type_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/EmployeeTypeSetup");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("EmployeeTypeSetupGrid", pageHtml);
        Assert.Contains("js/HRM/EmployeeTypeSetup.js", pageHtml);

        var seeded = await adminClient.GetStringAsync("/HRM/EmployeeTypeSetup/List");
        Assert.Contains("Full Time", seeded);
        Assert.Contains("\"code\":\"FT\"", seeded);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeTypeSetup");
        var create = await adminClient.PostAsync("/HRM/EmployeeTypeSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = " Intern ",
                ["Code"] = " int ",
                ["Description"] = "Early-career placement",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal("INT", createJson.RootElement.GetProperty("data").GetProperty("code").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/EmployeeTypeSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Type",
                ["Code"] = "INT",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var update = await adminClient.PostAsync($"/HRM/EmployeeTypeSetup/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Temporary Intern",
                ["Code"] = "INT",
                ["Description"] = "Fixed-term early-career placement",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedList = await adminClient.GetStringAsync("/HRM/EmployeeTypeSetup/List");
        Assert.Contains("Temporary Intern", updatedList);
        Assert.Contains("Fixed-term early-career placement", updatedList);

        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await globexClient.GetStringAsync("/HRM/EmployeeTypeSetup/List");
        Assert.Contains("Part Time", globexList);
        Assert.DoesNotContain("Temporary Intern", globexList);

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/EmployeeTypeSetup");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("EmployeeTypeSetupGrid", userPageHtml);
        Assert.Contains("data-can-create=\"false\"", userPageHtml);
        Assert.Contains("Temporary Intern", await userClient.GetStringAsync("/HRM/EmployeeTypeSetup/List"));

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/EmployeeTypeSetup");
        var forbidden = await userClient.PostAsync("/HRM/EmployeeTypeSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Type",
                ["Code"] = "NOPE",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await adminClient.PostAsync($"/HRM/EmployeeTypeSetup/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("Temporary Intern", await adminClient.GetStringAsync("/HRM/EmployeeTypeSetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_shift_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var page = await adminClient.GetAsync("/HRM/ShiftManagement");
        var pageHtml = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("ShiftManagementGrid", pageHtml);
        Assert.Contains("js/HRM/ShiftManagement.js", pageHtml);

        var seeded = await adminClient.GetStringAsync("/HRM/ShiftManagement/List");
        Assert.Contains("Day Shift", seeded);
        Assert.Contains("09:00", seeded);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/ShiftManagement");
        var missingTime = await adminClient.PostAsync("/HRM/ShiftManagement/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Invalid Shift",
                ["Code"] = "BAD",
                ["EndTime"] = "17:00",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, missingTime.StatusCode);
        Assert.Contains("Start time is required", await missingTime.Content.ReadAsStringAsync());

        var create = await adminClient.PostAsync("/HRM/ShiftManagement/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = " Evening Shift ",
                ["Code"] = " eve ",
                ["StartTime"] = "18:00",
                ["EndTime"] = "02:00",
                ["Description"] = "Evening support",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var data = createJson.RootElement.GetProperty("data");
        var id = data.GetProperty("id").GetGuid();
        Assert.Equal("EVE", data.GetProperty("code").GetString());
        Assert.StartsWith("18:00", data.GetProperty("startTime").GetString());
        Assert.StartsWith("02:00", data.GetProperty("endTime").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/ShiftManagement/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Shift",
                ["Code"] = "EVE",
                ["StartTime"] = "09:00",
                ["EndTime"] = "17:00",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var update = await adminClient.PostAsync($"/HRM/ShiftManagement/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Late Shift",
                ["Code"] = "EVE",
                ["StartTime"] = "19:30",
                ["EndTime"] = "03:30",
                ["Description"] = "Late evening support",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updatedList = await adminClient.GetStringAsync("/HRM/ShiftManagement/List");
        Assert.Contains("Late Shift", updatedList);
        Assert.Contains("19:30", updatedList);
        Assert.Contains("03:30", updatedList);

        using var globexClient = _factory.CreateClient();
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await globexClient.GetStringAsync("/HRM/ShiftManagement/List");
        Assert.Contains("General Shift", globexList);
        Assert.DoesNotContain("Late Shift", globexList);

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/ShiftManagement");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("ShiftManagementGrid", userPageHtml);
        Assert.Contains("data-can-create=\"false\"", userPageHtml);
        Assert.Contains("Late Shift", await userClient.GetStringAsync("/HRM/ShiftManagement/List"));

        var readOnlyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/ShiftManagement");
        var forbidden = await userClient.PostAsync("/HRM/ShiftManagement/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Shift",
                ["Code"] = "NOPE",
                ["StartTime"] = "09:00",
                ["EndTime"] = "17:00",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = readOnlyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await adminClient.PostAsync($"/HRM/ShiftManagement/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("Late Shift", await adminClient.GetStringAsync("/HRM/ShiftManagement/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_attendance_configuration_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminLoginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminLoginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        foreach (var route in new[]
                 {
                     "/HRM/AttendancePolicy",
                     "/HRM/ShiftSchedule",
                     "/HRM/EmployeeShiftAssignment",
                     "/HRM/ShiftRotation",
                     "/HRM/WeeklyOffSetup",
                     "/HRM/HolidayCalendar",
                     "/HRM/OfficeTimeSetup"
                 })
        {
            var page = await adminClient.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            var html = await page.Content.ReadAsStringAsync();
            Assert.Contains("__RequestVerificationToken", html);
            Assert.Contains("data-list-url", html);
        }

        // Attendance policy.
        var policyToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendancePolicy");
        var policyName = $"Standard Policy {tag}";
        var policyCode = $"POL{tag}";
        var policyCreate = await adminClient.PostAsync("/HRM/AttendancePolicy/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = policyName,
                ["Code"] = policyCode.ToLowerInvariant(),
                ["Description"] = "Standard attendance rules",
                ["LateGraceMinutes"] = "10",
                ["EarlyLeavingGraceMinutes"] = "5",
                ["StandardWorkHours"] = "8",
                ["HalfDayHours"] = "4",
                ["OvertimeEnabled"] = "true",
                ["OvertimeAfterMinutes"] = "30",
                ["IsDefault"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = policyToken
            }));
        Assert.Equal(HttpStatusCode.OK, policyCreate.StatusCode);
        Guid policyId;
        using (var policyJson = JsonDocument.Parse(await policyCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(policyJson.RootElement.GetProperty("success").GetBoolean());
            var data = policyJson.RootElement.GetProperty("data");
            policyId = data.GetProperty("id").GetGuid();
            Assert.Equal(policyCode, data.GetProperty("code").GetString());
            Assert.True(data.GetProperty("isDefault").GetBoolean());
        }

        var policyDuplicate = await adminClient.PostAsync("/HRM/AttendancePolicy/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Policy",
                ["Code"] = policyCode,
                ["StandardWorkHours"] = "8",
                ["HalfDayHours"] = "4",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = policyToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, policyDuplicate.StatusCode);
        Assert.Contains("already exists", await policyDuplicate.Content.ReadAsStringAsync());

        var policyUpdate = await adminClient.PostAsync($"/HRM/AttendancePolicy/Update/{policyId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Updated Policy {tag}",
                ["Code"] = policyCode,
                ["StandardWorkHours"] = "9",
                ["HalfDayHours"] = "4.5",
                ["LateGraceMinutes"] = "15",
                ["IsDefault"] = "true",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = policyToken
            }));
        Assert.Equal(HttpStatusCode.OK, policyUpdate.StatusCode);
        var policyList = await adminClient.GetStringAsync("/HRM/AttendancePolicy/List");
        Assert.Contains($"Updated Policy {tag}", policyList);
        Assert.Contains("9", policyList);

        // Lookups for schedules / assignments / rotations.
        var scheduleToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/ShiftSchedule");
        using var attendanceLookups = JsonDocument.Parse(
            await adminClient.GetStringAsync("/HRM/ShiftSchedule/Lookups"));
        var shifts = attendanceLookups.RootElement.GetProperty("shifts").EnumerateArray().ToList();
        Assert.True(shifts.Count >= 2);
        var dayShiftId = shifts[0].GetProperty("id").GetGuid();
        var nightShiftId = shifts[1].GetProperty("id").GetGuid();

        // Shift schedule.
        var scheduleTitle = $"Standard Schedule {tag}";
        var scheduleCreate = await adminClient.PostAsync("/HRM/ShiftSchedule/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["ShiftId"] = dayShiftId.ToString(),
                ["Title"] = scheduleTitle,
                ["WorkingHours"] = "8",
                ["BreakMinutes"] = "30",
                ["OvertimeAfterMinutes"] = "30",
                ["IsFlexible"] = "true",
                ["EffectiveFrom"] = "2026-01-01",
                ["EffectiveTo"] = "2026-12-31",
                ["Description"] = "Day shift working hours",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = scheduleToken
            }));
        Assert.Equal(HttpStatusCode.OK, scheduleCreate.StatusCode);
        Guid scheduleId;
        using (var scheduleJson = JsonDocument.Parse(await scheduleCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(scheduleJson.RootElement.GetProperty("success").GetBoolean());
            var data = scheduleJson.RootElement.GetProperty("data");
            scheduleId = data.GetProperty("id").GetGuid();
            Assert.Equal("Day Shift", data.GetProperty("shiftName").GetString());
            Assert.Equal(8m, data.GetProperty("workingHours").GetDecimal());
            Assert.False(data.TryGetProperty("graceMinutes", out _));
        }

        var scheduleUpdate = await adminClient.PostAsync($"/HRM/ShiftSchedule/Update/{scheduleId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["ShiftId"] = dayShiftId.ToString(),
                ["Title"] = $"Flexible Schedule {tag}",
                ["WorkingHours"] = "7.5",
                ["BreakMinutes"] = "45",
                ["OvertimeAfterMinutes"] = "15",
                ["IsFlexible"] = "false",
                ["EffectiveFrom"] = "2026-02-01",
                ["EffectiveTo"] = "",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = scheduleToken
            }));
        Assert.Equal(HttpStatusCode.OK, scheduleUpdate.StatusCode);
        var scheduleList = await adminClient.GetStringAsync("/HRM/ShiftSchedule/List");
        Assert.Contains($"Flexible Schedule {tag}", scheduleList);
        Assert.DoesNotContain("graceMinutes", scheduleList);

        // Create an employee to assign to a shift.
        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeNo = $"ATT-{tag}";
        var employeeEmail = $"attendance.{tag.ToLowerInvariant()}@acme.example";
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["EmployeeNo"] = employeeNo,
                ["FirstName"] = "Attendance",
                ["LastName"] = $"Tester {tag}",
                ["Email"] = employeeEmail,
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var employeeJson = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = employeeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // Employee shift assignment.
        var assignmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeShiftAssignment");
        var assignmentCreate = await adminClient.PostAsync("/HRM/EmployeeShiftAssignment/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["ShiftId"] = dayShiftId.ToString(),
                ["ShiftScheduleId"] = scheduleId.ToString(),
                ["EffectiveFrom"] = "2026-02-01",
                ["EffectiveTo"] = "2026-02-28",
                ["Remarks"] = "Initial assignment",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = assignmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, assignmentCreate.StatusCode);
        Guid assignmentId;
        using (var assignmentJson = JsonDocument.Parse(await assignmentCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(assignmentJson.RootElement.GetProperty("success").GetBoolean());
            var data = assignmentJson.RootElement.GetProperty("data");
            assignmentId = data.GetProperty("id").GetGuid();
            Assert.Contains("Tester", data.GetProperty("employeeName").GetString());
            Assert.Equal($"Flexible Schedule {tag}", data.GetProperty("shiftScheduleTitle").GetString());
        }

        var overlappingAssignment = await adminClient.PostAsync("/HRM/EmployeeShiftAssignment/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["ShiftId"] = dayShiftId.ToString(),
                ["EffectiveFrom"] = "2026-02-15",
                ["EffectiveTo"] = "2026-03-15",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = assignmentToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, overlappingAssignment.StatusCode);
        Assert.Contains("already has an active shift assignment", await overlappingAssignment.Content.ReadAsStringAsync());

        // Shift rotation with child items.
        var rotationToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/ShiftRotation");
        var rotationName = $"Two Shift Rotation {tag}";
        var rotationCode = $"ROT{tag}";
        var rotationCreate = await adminClient.PostAsync("/HRM/ShiftRotation/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = rotationName,
                ["Code"] = rotationCode,
                ["StartDate"] = "2026-01-01",
                ["Description"] = "Two week rotation",
                ["IsActive"] = "true",
                ["Items[0].ShiftId"] = dayShiftId.ToString(),
                ["Items[0].Sequence"] = "1",
                ["Items[0].Days"] = "5",
                ["Items[1].ShiftId"] = nightShiftId.ToString(),
                ["Items[1].Sequence"] = "2",
                ["Items[1].Days"] = "2",
                ["__RequestVerificationToken"] = rotationToken
            }));
        Assert.Equal(HttpStatusCode.OK, rotationCreate.StatusCode);
        Guid rotationId;
        using (var rotationJson = JsonDocument.Parse(await rotationCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(rotationJson.RootElement.GetProperty("success").GetBoolean());
            var data = rotationJson.RootElement.GetProperty("data");
            rotationId = data.GetProperty("id").GetGuid();
            Assert.Equal(7, data.GetProperty("cycleDays").GetInt32());
            Assert.Equal(2, data.GetProperty("items").GetArrayLength());
        }

        var rotationUpdate = await adminClient.PostAsync($"/HRM/ShiftRotation/Update/{rotationId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Updated Rotation {tag}",
                ["Code"] = rotationCode,
                ["StartDate"] = "2026-02-01",
                ["IsActive"] = "true",
                ["Items[0].ShiftId"] = nightShiftId.ToString(),
                ["Items[0].Sequence"] = "1",
                ["Items[0].Days"] = "3",
                ["__RequestVerificationToken"] = rotationToken
            }));
        Assert.Equal(HttpStatusCode.OK, rotationUpdate.StatusCode);
        var rotationList = await adminClient.GetStringAsync("/HRM/ShiftRotation/List");
        Assert.Contains($"Updated Rotation {tag}", rotationList);
        Assert.Contains("\"cycleDays\":3", rotationList);

        // Weekly off setup.
        var weeklyOffToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/WeeklyOffSetup");
        var weeklyOffName = $"Weekend Setup {tag}";
        var weeklyOffCreate = await adminClient.PostAsync("/HRM/WeeklyOffSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = weeklyOffName,
                ["Code"] = $"WK{tag}",
                ["Days[0]"] = "Sunday",
                ["Days[1]"] = "Saturday",
                ["EffectiveFrom"] = "2026-01-01",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = weeklyOffToken
            }));
        Assert.Equal(HttpStatusCode.OK, weeklyOffCreate.StatusCode);
        Guid weeklyOffId;
        using (var weeklyOffJson = JsonDocument.Parse(await weeklyOffCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(weeklyOffJson.RootElement.GetProperty("success").GetBoolean());
            var data = weeklyOffJson.RootElement.GetProperty("data");
            weeklyOffId = data.GetProperty("id").GetGuid();
            Assert.Equal(2, data.GetProperty("days").GetArrayLength());
        }

        var weeklyOffUpdate = await adminClient.PostAsync($"/HRM/WeeklyOffSetup/Update/{weeklyOffId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = weeklyOffName,
                ["Code"] = $"WK{tag}",
                ["Days[0]"] = "Friday",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = weeklyOffToken
            }));
        Assert.Equal(HttpStatusCode.OK, weeklyOffUpdate.StatusCode);
        var weeklyOffList = await adminClient.GetStringAsync("/HRM/WeeklyOffSetup/List");
        Assert.Contains(weeklyOffName, weeklyOffList);
        Assert.Contains("Friday", weeklyOffList);

        // Holiday calendar.
        var holidayToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/HolidayCalendar");
        var holidayName = $"Festival Holiday {tag}";
        var holidayCreate = await adminClient.PostAsync("/HRM/HolidayCalendar/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = holidayName,
                ["HolidayType"] = "Festival",
                ["HolidayDate"] = "2026-03-20",
                ["Description"] = "Annual festival",
                ["IsRecurringAnnually"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = holidayToken
            }));
        Assert.Equal(HttpStatusCode.OK, holidayCreate.StatusCode);
        Guid holidayId;
        using (var holidayJson = JsonDocument.Parse(await holidayCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(holidayJson.RootElement.GetProperty("success").GetBoolean());
            holidayId = holidayJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var holidayDuplicate = await adminClient.PostAsync("/HRM/HolidayCalendar/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = holidayName,
                ["HolidayType"] = "Festival",
                ["HolidayDate"] = "2026-03-20",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = holidayToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, holidayDuplicate.StatusCode);

        var holidayUpdate = await adminClient.PostAsync($"/HRM/HolidayCalendar/Update/{holidayId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Updated Holiday {tag}",
                ["HolidayType"] = "National",
                ["HolidayDate"] = "2026-03-21",
                ["IsRecurringAnnually"] = "false",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = holidayToken
            }));
        Assert.Equal(HttpStatusCode.OK, holidayUpdate.StatusCode);
        var holidayList = await adminClient.GetStringAsync("/HRM/HolidayCalendar/List");
        Assert.Contains($"Updated Holiday {tag}", holidayList);
        Assert.Contains("National", holidayList);

        // Office time setup (default timing fallback for unassigned employees).
        var officeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OfficeTimeSetup");
        var officeName = $"Head Office Time {tag}";
        var officeCode = $"OT{tag}";
        var officeCreate = await adminClient.PostAsync("/HRM/OfficeTimeSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = officeName,
                ["Code"] = officeCode.ToLowerInvariant(),
                ["StartTime"] = "09:00",
                ["EndTime"] = "18:00",
                ["BreakMinutes"] = "30",
                ["StandardWorkHours"] = "8",
                ["HalfDayHours"] = "4",
                ["OvertimeEnabled"] = "true",
                ["OvertimeAfterMinutes"] = "30",
                ["IsDefault"] = "true",
                ["Description"] = "Office timing test",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = officeToken
            }));
        Assert.Equal(HttpStatusCode.OK, officeCreate.StatusCode);
        Guid officeId;
        using (var officeJson = JsonDocument.Parse(await officeCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(officeJson.RootElement.GetProperty("success").GetBoolean());
            var data = officeJson.RootElement.GetProperty("data");
            officeId = data.GetProperty("id").GetGuid();
            Assert.Equal(officeCode, data.GetProperty("code").GetString());
            Assert.True(data.GetProperty("isDefault").GetBoolean());
        }

        var officeUpdate = await adminClient.PostAsync($"/HRM/OfficeTimeSetup/Update/{officeId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Updated Office Time {tag}",
                ["Code"] = officeCode,
                ["StartTime"] = "10:00",
                ["EndTime"] = "19:00",
                ["BreakMinutes"] = "45",
                ["StandardWorkHours"] = "8",
                ["HalfDayHours"] = "4",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = officeToken
            }));
        Assert.Equal(HttpStatusCode.OK, officeUpdate.StatusCode);
        var officeList = await adminClient.GetStringAsync("/HRM/OfficeTimeSetup/List");
        Assert.Contains($"Updated Office Time {tag}", officeList);
        Assert.Contains("\"breakMinutes\":45", officeList);
        Assert.DoesNotContain("lateGraceMinutes", officeList);
        Assert.DoesNotContain("earlyGraceMinutes", officeList);

        // Tenant isolation: Globex does not see Acme attendance configuration.
        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLoginToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLoginToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/AttendancePolicy/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/ShiftSchedule/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/EmployeeShiftAssignment/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/ShiftRotation/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/WeeklyOffSetup/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/HolidayCalendar/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/OfficeTimeSetup/List"));

        // Standard user can view every attendance page but cannot write.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var route in new[]
                 {
                     "/HRM/AttendancePolicy",
                     "/HRM/ShiftSchedule",
                     "/HRM/EmployeeShiftAssignment",
                     "/HRM/ShiftRotation",
                     "/HRM/WeeklyOffSetup",
                     "/HRM/HolidayCalendar",
                     "/HRM/OfficeTimeSetup"
                 })
        {
            var userPage = await userClient.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
            Assert.Contains("data-can-create=\"false\"", await userPage.Content.ReadAsStringAsync());
        }
        Assert.Contains($"Updated Policy {tag}", await userClient.GetStringAsync("/HRM/AttendancePolicy/List"));

        var userPolicyToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/AttendancePolicy");
        var forbidden = await userClient.PostAsync("/HRM/AttendancePolicy/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Policy",
                ["Code"] = $"NO{tag}",
                ["StandardWorkHours"] = "8",
                ["HalfDayHours"] = "4",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = userPolicyToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        // Cleanup.
        await adminClient.PostAsync($"/HRM/EmployeeShiftAssignment/Delete/{assignmentId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = assignmentToken
            }));
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/ShiftRotation/Delete/{rotationId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = rotationToken
                }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/ShiftSchedule/Delete/{scheduleId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = scheduleToken
                }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/WeeklyOffSetup/Delete/{weeklyOffId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = weeklyOffToken
                }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/HolidayCalendar/Delete/{holidayId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = holidayToken
                }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/AttendancePolicy/Delete/{policyId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = policyToken
                }))).StatusCode);
        await adminClient.PostAsync($"/HRM/EmployeeInformation/Delete/{employeeId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = employeeToken
            }));

        Assert.DoesNotContain($"Updated Policy {tag}", await adminClient.GetStringAsync("/HRM/AttendancePolicy/List"));
        Assert.DoesNotContain($"Updated Rotation {tag}", await adminClient.GetStringAsync("/HRM/ShiftRotation/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_attendance_rule_and_device_setup_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminLoginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminLoginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        foreach (var route in new[]
                 {
                     "/HRM/OvertimePolicy",
                     "/HRM/AttendanceDeviceSetup",
                     "/HRM/AttendanceLocationSetup"
                 })
        {
            var page = await adminClient.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            var html = await page.Content.ReadAsStringAsync();
            Assert.Contains("__RequestVerificationToken", html);
            Assert.Contains("data-list-url", html);
        }

        // Overtime policy.
        var overtimeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OvertimePolicy");
        var overtimeCode = $"OTP{tag}";
        var overtimeCreate = await adminClient.PostAsync("/HRM/OvertimePolicy/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Weekend Overtime {tag}",
                ["Code"] = overtimeCode,
                ["OvertimeType"] = "Weekend",
                ["MinimumMinutes"] = "30",
                ["RoundingMinutes"] = "15",
                ["RateMultiplier"] = "1.75",
                ["MaxMinutesPerDay"] = "480",
                ["RequireApproval"] = "true",
                ["IsDefault"] = "true",
                ["EffectiveFrom"] = "2026-01-01",
                ["Description"] = "Weekend overtime rules",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = overtimeToken
            }));
        Assert.Equal(HttpStatusCode.OK, overtimeCreate.StatusCode);
        Guid overtimeId;
        using (var overtimeJson = JsonDocument.Parse(await overtimeCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(overtimeJson.RootElement.GetProperty("success").GetBoolean());
            var data = overtimeJson.RootElement.GetProperty("data");
            overtimeId = data.GetProperty("id").GetGuid();
            Assert.Equal("Weekend", data.GetProperty("overtimeType").GetString());
            Assert.Equal(1.75m, data.GetProperty("rateMultiplier").GetDecimal());
            Assert.True(data.GetProperty("isDefault").GetBoolean());
        }

        var overtimeDuplicate = await adminClient.PostAsync("/HRM/OvertimePolicy/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Overtime",
                ["Code"] = overtimeCode,
                ["OvertimeType"] = "All",
                ["MinimumMinutes"] = "30",
                ["RoundingMinutes"] = "15",
                ["RateMultiplier"] = "1.5",
                ["MaxMinutesPerDay"] = "240",
                ["EffectiveFrom"] = "2026-01-01",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = overtimeToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, overtimeDuplicate.StatusCode);

        var overtimeInvalid = await adminClient.PostAsync("/HRM/OvertimePolicy/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Invalid Overtime",
                ["Code"] = $"BAD{tag}",
                ["OvertimeType"] = "Weekday",
                ["MinimumMinutes"] = "30",
                ["RoundingMinutes"] = "0",
                ["RateMultiplier"] = "1.5",
                ["MaxMinutesPerDay"] = "240",
                ["EffectiveFrom"] = "2026-01-01",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = overtimeToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, overtimeInvalid.StatusCode);

        var overtimeUpdate = await adminClient.PostAsync($"/HRM/OvertimePolicy/Update/{overtimeId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Updated Overtime {tag}",
                ["Code"] = overtimeCode,
                ["OvertimeType"] = "Holiday",
                ["MinimumMinutes"] = "45",
                ["RoundingMinutes"] = "30",
                ["RateMultiplier"] = "2.0",
                ["MaxMinutesPerDay"] = "0",
                ["RequireApproval"] = "false",
                ["IsDefault"] = "true",
                ["EffectiveFrom"] = "2026-02-01",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = overtimeToken
            }));
        Assert.Equal(HttpStatusCode.OK, overtimeUpdate.StatusCode);
        using (var overtimeList = JsonDocument.Parse(await adminClient.GetStringAsync("/HRM/OvertimePolicy/List")))
        {
            var updated = overtimeList.RootElement.EnumerateArray()
                .First(x => x.GetProperty("id").GetGuid() == overtimeId);
            Assert.Equal($"Updated Overtime {tag}", updated.GetProperty("name").GetString());
            Assert.Equal("Holiday", updated.GetProperty("overtimeType").GetString());
            Assert.Equal(2m, updated.GetProperty("rateMultiplier").GetDecimal());
        }

        // Attendance device setup.
        var deviceToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceDeviceSetup");
        var deviceCode = $"DEV{tag}";
        var serial = $"SN-{tag}";
        var deviceCreate = await adminClient.PostAsync("/HRM/AttendanceDeviceSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Main Gate Biometric {tag}",
                ["Code"] = deviceCode,
                ["DeviceType"] = "Biometric",
                ["SerialNumber"] = serial,
                ["IpAddress"] = "192.168.1.50",
                ["Port"] = "4370",
                ["Location"] = "Main Gate",
                ["Description"] = "Entry device",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = deviceToken
            }));
        Assert.Equal(HttpStatusCode.OK, deviceCreate.StatusCode);
        Guid deviceId;
        using (var deviceJson = JsonDocument.Parse(await deviceCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(deviceJson.RootElement.GetProperty("success").GetBoolean());
            var data = deviceJson.RootElement.GetProperty("data");
            deviceId = data.GetProperty("id").GetGuid();
            Assert.Equal(serial, data.GetProperty("serialNumber").GetString());
            Assert.Equal(4370, data.GetProperty("port").GetInt32());
        }

        var deviceDuplicate = await adminClient.PostAsync("/HRM/AttendanceDeviceSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Serial",
                ["Code"] = $"DUP{tag}",
                ["DeviceType"] = "Card",
                ["SerialNumber"] = serial,
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = deviceToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, deviceDuplicate.StatusCode);
        Assert.Contains("serial number", await deviceDuplicate.Content.ReadAsStringAsync());

        var deviceUpdate = await adminClient.PostAsync($"/HRM/AttendanceDeviceSetup/Update/{deviceId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Updated Device {tag}",
                ["Code"] = deviceCode,
                ["DeviceType"] = "FaceRecognition",
                ["SerialNumber"] = serial,
                ["IpAddress"] = "192.168.1.51",
                ["Port"] = "4371",
                ["Location"] = "Reception",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = deviceToken
            }));
        Assert.Equal(HttpStatusCode.OK, deviceUpdate.StatusCode);
        var deviceList = await adminClient.GetStringAsync("/HRM/AttendanceDeviceSetup/List");
        Assert.Contains($"Updated Device {tag}", deviceList);
        Assert.Contains(serial, deviceList);

        // Attendance location setup.
        var locationToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceLocationSetup");
        var locationCode = $"LOC{tag}";
        var locationCreate = await adminClient.PostAsync("/HRM/AttendanceLocationSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Head Office {tag}",
                ["Code"] = locationCode,
                ["Address"] = "MG Road, Bengaluru",
                ["Latitude"] = "12.971599",
                ["Longitude"] = "77.594566",
                ["GeofenceRadiusMeters"] = "150",
                ["Description"] = "Main office campus",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = locationToken
            }));
        Assert.Equal(HttpStatusCode.OK, locationCreate.StatusCode);
        Guid locationId;
        using (var locationJson = JsonDocument.Parse(await locationCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(locationJson.RootElement.GetProperty("success").GetBoolean());
            var data = locationJson.RootElement.GetProperty("data");
            locationId = data.GetProperty("id").GetGuid();
            Assert.Equal(150, data.GetProperty("geofenceRadiusMeters").GetInt32());
        }

        var locationInvalid = await adminClient.PostAsync("/HRM/AttendanceLocationSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Invalid Location",
                ["Code"] = $"BAD{tag}",
                ["Latitude"] = "91",
                ["Longitude"] = "77.594566",
                ["GeofenceRadiusMeters"] = "100",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = locationToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, locationInvalid.StatusCode);

        var locationDuplicate = await adminClient.PostAsync("/HRM/AttendanceLocationSetup/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Duplicate Location",
                ["Code"] = locationCode,
                ["Latitude"] = "12.971599",
                ["Longitude"] = "77.594566",
                ["GeofenceRadiusMeters"] = "100",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = locationToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, locationDuplicate.StatusCode);

        var locationUpdate = await adminClient.PostAsync($"/HRM/AttendanceLocationSetup/Update/{locationId}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = $"Updated Location {tag}",
                ["Code"] = locationCode,
                ["Address"] = "Brigade Road, Bengaluru",
                ["Latitude"] = "12.971599",
                ["Longitude"] = "77.594566",
                ["GeofenceRadiusMeters"] = "250",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = locationToken
            }));
        Assert.Equal(HttpStatusCode.OK, locationUpdate.StatusCode);
        var locationList = await adminClient.GetStringAsync("/HRM/AttendanceLocationSetup/List");
        Assert.Contains($"Updated Location {tag}", locationList);
        Assert.Contains("\"geofenceRadiusMeters\":250", locationList);

        // Tenant isolation.
        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLoginToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLoginToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/OvertimePolicy/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/AttendanceDeviceSetup/List"));
        Assert.DoesNotContain(tag, await globexClient.GetStringAsync("/HRM/AttendanceLocationSetup/List"));

        // Standard user can view every page but cannot write.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var route in new[]
                 {
                     "/HRM/OvertimePolicy",
                     "/HRM/AttendanceDeviceSetup",
                     "/HRM/AttendanceLocationSetup"
                 })
        {
            var userPage = await userClient.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
            Assert.Contains("data-can-create=\"false\"", await userPage.Content.ReadAsStringAsync());
        }
        Assert.Contains($"Updated Overtime {tag}", await userClient.GetStringAsync("/HRM/OvertimePolicy/List"));

        var userOvertimeToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/OvertimePolicy");
        var forbidden = await userClient.PostAsync("/HRM/OvertimePolicy/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Overtime Policy",
                ["Code"] = $"NO{tag}",
                ["OvertimeType"] = "Weekday",
                ["MinimumMinutes"] = "30",
                ["RoundingMinutes"] = "15",
                ["RateMultiplier"] = "1.5",
                ["MaxMinutesPerDay"] = "240",
                ["EffectiveFrom"] = "2026-01-01",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = userOvertimeToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        // Cleanup.
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/OvertimePolicy/Delete/{overtimeId}",
                new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = overtimeToken }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/AttendanceDeviceSetup/Delete/{deviceId}",
                new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = deviceToken }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await adminClient.PostAsync($"/HRM/AttendanceLocationSetup/Delete/{locationId}",
                new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = locationToken }))).StatusCode);

        Assert.DoesNotContain($"Updated Device {tag}", await adminClient.GetStringAsync("/HRM/AttendanceDeviceSetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_crud_employee_information_files_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var entryPage = await adminClient.GetAsync("/HRM/EmployeeEntry");
        var entryHtml = await entryPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, entryPage.StatusCode);
        Assert.Contains("EmployeeEntryPage", entryHtml);
        Assert.Contains("employeeEditorCard", entryHtml);
        Assert.DoesNotContain("EmployeeEntryGrid", entryHtml);
        Assert.DoesNotContain("employeeDirectorySection", entryHtml);
        Assert.Contains("js/HRM/EmployeeEntry.js", entryHtml);
        Assert.Contains("data-can-create=\"true\"", entryHtml);
        Assert.Contains("data-upload-photo-url", entryHtml);
        Assert.Contains("employeePhotoPreview", entryHtml);
        Assert.Contains("Employment History", entryHtml);
        Assert.Contains("Bank &amp; Statutory", entryHtml);

        var infoPage = await adminClient.GetAsync("/HRM/EmployeeInformation");
        var infoHtml = await infoPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, infoPage.StatusCode);
        Assert.Contains("EmployeeInformationPage", infoHtml);
        Assert.Contains("js/HRM/EmployeeInformation.js", infoHtml);
        Assert.Contains("employeeInfoPicker", infoHtml);
        Assert.Contains("data-can-open-entry=\"true\"", infoHtml);
        Assert.Contains("Read-only", infoHtml);
        Assert.DoesNotContain("EmployeeInformationGrid", infoHtml);
        Assert.DoesNotContain("data-can-create", infoHtml);
        Assert.DoesNotContain("employeeSave", infoHtml);

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var lookupsJson = await adminClient.GetStringAsync("/HRM/EmployeeInformation/Lookups");
        using var lookups = JsonDocument.Parse(lookupsJson);
        var departmentId = lookups.RootElement.GetProperty("departments").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == "ENG").GetProperty("id").GetGuid();
        var sectionId = lookups.RootElement.GetProperty("sections").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == "DEV").GetProperty("id").GetGuid();
        var designationId = lookups.RootElement.GetProperty("designations").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == "SWE").GetProperty("id").GetGuid();
        var jobGradeId = lookups.RootElement.GetProperty("jobGrades").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == "JG-4").GetProperty("id").GetGuid();
        var employeeTypeId = lookups.RootElement.GetProperty("employeeTypes").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == "FT").GetProperty("id").GetGuid();
        var shiftId = lookups.RootElement.GetProperty("shifts").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == "DAY").GetProperty("id").GetGuid();
        var branchId = lookups.RootElement.GetProperty("branches").EnumerateArray()
            .Single(x => x.GetProperty("code").GetString() == "ACME-HQ").GetProperty("id").GetGuid();

        var managerCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["EmployeeNo"] = "INT-EMP-000",
                ["FirstName"] = "Grace",
                ["LastName"] = "Hopper",
                ["Email"] = "grace.hopper@acme.example",
                ["JoinedOn"] = "2020-01-06",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, managerCreate.StatusCode);
        Guid managerId;
        using (var managerJson = JsonDocument.Parse(await managerCreate.Content.ReadAsStringAsync()))
        {
            managerId = managerJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var baseFields = new Dictionary<string, string>
        {
            ["EmployeeNo"] = " INT-EMP-001 ",
            ["FirstName"] = " Ada ",
            ["MiddleName"] = "Augusta",
            ["LastName"] = " Lovelace ",
            ["PreferredName"] = "Ada",
            ["DateOfBirth"] = "1990-05-10",
            ["Gender"] = "Female",
            ["MaritalStatus"] = "Married",
            ["BloodGroup"] = "O+",
            ["Nationality"] = "British",
            ["Religion"] = "None",
            ["NationalId"] = "NID-001",
            ["PassportNumber"] = "P-001",
            ["PassportExpiryDate"] = "2030-12-31",
            ["Email"] = "ada.lovelace@acme.example",
            ["PersonalEmail"] = "ada@example.test",
            ["PhoneNumber"] = "+1 555 0100",
            ["AlternatePhone"] = "+1 555 0101",
            ["PresentAddress"] = "1 Analytical Engine Way",
            ["PresentCity"] = "London",
            ["PresentState"] = "Greater London",
            ["PresentPostalCode"] = "SW1A 1AA",
            ["PresentCountry"] = "United Kingdom",
            ["PermanentAddress"] = "2 Difference Road",
            ["PermanentCity"] = "Manchester",
            ["PermanentState"] = "Greater Manchester",
            ["PermanentPostalCode"] = "M1 1AA",
            ["PermanentCountry"] = "United Kingdom",
            ["WorkLocation"] = "London HQ",
            ["DepartmentId"] = departmentId.ToString(),
            ["SectionId"] = sectionId.ToString(),
            ["DesignationId"] = designationId.ToString(),
            ["JobGradeId"] = jobGradeId.ToString(),
            ["EmployeeTypeId"] = employeeTypeId.ToString(),
            ["ShiftId"] = shiftId.ToString(),
            ["BranchId"] = branchId.ToString(),
            ["ReportingToId"] = managerId.ToString(),
            ["JoinedOn"] = "2024-02-01",
            ["ConfirmationDate"] = "2024-08-01",
            ["ProbationEndDate"] = "2024-07-31",
            ["ContractStartDate"] = "2024-02-01",
            ["ContractEndDate"] = "2027-01-31",
            ["EmploymentStatus"] = "On Leave",
            ["MonthlySalary"] = "9500",
            ["IsActive"] = "true",
            ["BankName"] = "First Bank",
            ["BankAccountTitle"] = "Ada Lovelace",
            ["BankAccountNumber"] = "123456789",
            ["BankBranch"] = "Main",
            ["BankRoutingNumber"] = "011000015",
            ["BankSwiftCode"] = "FIRSTUS33",
            ["BankIban"] = "GB00TEST123456",
            ["TaxIdentifier"] = "TAX-001",
            ["SocialSecurityNumber"] = "SSN-001",
            ["ProvidentFundNumber"] = "PF-001",
            ["PensionNumber"] = "PEN-001",
            ["HealthInsuranceProvider"] = "Health Co",
            ["HealthInsurancePolicyNumber"] = "POL-001",
            ["HealthInsuranceExpiryDate"] = "2027-12-31",
            ["Remarks"] = "Key contributor"
        };

        var createFields = new Dictionary<string, string>(baseFields)
        {
            ["Educations[0].Qualification"] = "BSc Computer Science",
            ["Educations[0].Institution"] = "University of London",
            ["Educations[0].FieldOfStudy"] = "Computing",
            ["Educations[0].Grade"] = "First Class",
            ["Educations[0].StartDate"] = "2008-09-01",
            ["Educations[0].EndDate"] = "2011-06-30",
            ["Educations[0].IsCompleted"] = "true",
            ["AcademicRecords[0].Examination"] = "A Levels",
            ["AcademicRecords[0].BoardOrUniversity"] = "Cambridge",
            ["AcademicRecords[0].PassingYear"] = "2008",
            ["AcademicRecords[0].GradeOrPercentage"] = "A*",
            ["EmploymentRecords[0].CompanyName"] = "Analytical Ltd",
            ["EmploymentRecords[0].JobTitle"] = "Engineer",
            ["EmploymentRecords[0].StartDate"] = "2011-07-01",
            ["EmploymentRecords[0].EndDate"] = "2024-01-31",
            ["EmploymentRecords[0].LastSalary"] = "8500",
            ["Parents[0].Relationship"] = "Father",
            ["Parents[0].Name"] = "George Byron",
            ["Parents[0].IsPrimary"] = "true",
            ["JobResponsibilities[0].Title"] = "Platform delivery",
            ["JobResponsibilities[0].Priority"] = "High",
            ["JobResponsibilities[0].IsCurrent"] = "true",
            ["SalaryDetails[0].EffectiveDate"] = "2026-01-01",
            ["SalaryDetails[0].BasicSalary"] = "7000",
            ["SalaryDetails[0].GrossSalary"] = "9500",
            ["SalaryDetails[0].NetSalary"] = "7800",
            ["SalaryDetails[0].Currency"] = "gbp",
            ["SalaryDetails[0].PayFrequency"] = "Monthly",
            ["Children[0].Name"] = "Annabella",
            ["Children[0].DateOfBirth"] = "2018-03-15",
            ["Children[0].IsDependent"] = "true",
            ["EmergencyContacts[0].Name"] = "Charles Babbage",
            ["EmergencyContacts[0].Phone"] = "+1 555 0103",
            ["EmergencyContacts[0].IsPrimary"] = "true",
            ["__RequestVerificationToken"] = token
        };

        var create = await adminClient.PostAsync("/HRM/EmployeeInformation/Create", new FormUrlEncodedContent(createFields));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(createBody);
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var employeeId = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal("INT-EMP-001", createJson.RootElement.GetProperty("data").GetProperty("employeeNo").GetString());

        var duplicate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["EmployeeNo"] = "INT-EMP-001",
                ["FirstName"] = "Duplicate",
                ["LastName"] = "Person",
                ["Email"] = "duplicate@acme.example",
                ["JoinedOn"] = "2026-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var invalid = await adminClient.PostAsync("/HRM/EmployeeInformation/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["EmployeeNo"] = "INT-EMP-BAD",
                ["FirstName"] = "",
                ["LastName"] = "Person",
                ["Email"] = "not-an-email",
                ["JoinedOn"] = "2026-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("FirstName", await invalid.Content.ReadAsStringAsync());

        var get = await adminClient.GetStringAsync($"/HRM/EmployeeInformation/Get/{employeeId}");
        using (var detail = JsonDocument.Parse(get))
        {
            var data = detail.RootElement.GetProperty("data");
            Assert.Equal("Engineering", data.GetProperty("departmentName").GetString());
            Assert.Equal("Product Development", data.GetProperty("sectionName").GetString());
            Assert.Equal("Software Engineer", data.GetProperty("designationName").GetString());
            Assert.Equal("Senior Professional", data.GetProperty("jobGradeName").GetString());
            Assert.Equal("Full Time", data.GetProperty("employeeTypeName").GetString());
            Assert.Equal("Day Shift", data.GetProperty("shiftName").GetString());
            Assert.Equal("Acme Headquarters", data.GetProperty("branchName").GetString());
            Assert.Equal("Grace Hopper", data.GetProperty("reportingToName").GetString());
            Assert.Equal("On Leave", data.GetProperty("employmentStatus").GetString());
            Assert.Single(data.GetProperty("educations").EnumerateArray());
            Assert.Single(data.GetProperty("academicRecords").EnumerateArray());
            Assert.Single(data.GetProperty("employmentRecords").EnumerateArray());
            Assert.Single(data.GetProperty("parents").EnumerateArray());
            Assert.Single(data.GetProperty("jobResponsibilities").EnumerateArray());
            Assert.Single(data.GetProperty("salaryDetails").EnumerateArray());
            Assert.Single(data.GetProperty("children").EnumerateArray());
            Assert.Single(data.GetProperty("emergencyContacts").EnumerateArray());
            Assert.Equal("GBP", data.GetProperty("salaryDetails")[0].GetProperty("currency").GetString());
        }

        using var badPhotoContent = new MultipartFormDataContent();
        badPhotoContent.Add(new StringContent(employeeId.ToString()), "employeeId");
        badPhotoContent.Add(new StringContent(token), "__RequestVerificationToken");
        var badPhoto = new ByteArrayContent(new byte[] { 1, 2, 3, 4 });
        badPhoto.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
        badPhotoContent.Add(badPhoto, "photo", "photo.exe");
        var badPhotoUpload = await adminClient.PostAsync("/HRM/EmployeeInformation/UploadPhoto", badPhotoContent);
        Assert.Equal(HttpStatusCode.BadRequest, badPhotoUpload.StatusCode);
        Assert.Contains("PNG", await badPhotoUpload.Content.ReadAsStringAsync());

        using var photoContent = new MultipartFormDataContent();
        photoContent.Add(new StringContent(employeeId.ToString()), "employeeId");
        photoContent.Add(new StringContent(token), "__RequestVerificationToken");
        var photoBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
        var photoFile = new ByteArrayContent(photoBytes);
        photoFile.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        photoContent.Add(photoFile, "photo", "ada.png");
        var photoUpload = await adminClient.PostAsync("/HRM/EmployeeInformation/UploadPhoto", photoContent);
        var photoUploadBody = await photoUpload.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, photoUpload.StatusCode);
        string photoPath;
        using (var photoJson = JsonDocument.Parse(photoUploadBody))
        {
            Assert.True(photoJson.RootElement.GetProperty("success").GetBoolean());
            photoPath = photoJson.RootElement.GetProperty("data").GetProperty("photoPath").GetString()!;
        }
        Assert.StartsWith("/image/employee/", photoPath);

        var photoGet = await adminClient.GetStringAsync($"/HRM/EmployeeInformation/Get/{employeeId}");
        using (var photoDetail = JsonDocument.Parse(photoGet))
        {
            Assert.Equal(photoPath, photoDetail.RootElement.GetProperty("data").GetProperty("photoPath").GetString());
        }

        var fileBytes = System.Text.Encoding.UTF8.GetBytes("Employee contract text");
        using var uploadContent = new MultipartFormDataContent();
        uploadContent.Add(new StringContent(employeeId.ToString()), "employeeId");
        uploadContent.Add(new StringContent("Employment contract"), "title");
        uploadContent.Add(new StringContent("Contract"), "documentType");
        uploadContent.Add(new StringContent("Signed copy"), "remarks");
        uploadContent.Add(new StringContent(token), "__RequestVerificationToken");
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        uploadContent.Add(fileContent, "file", "contract.txt");
        var upload = await adminClient.PostAsync("/HRM/EmployeeInformation/UploadFile", uploadContent);
        var uploadBody = await upload.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        Guid fileId;
        using (var uploadJson = JsonDocument.Parse(uploadBody))
        {
            Assert.True(uploadJson.RootElement.GetProperty("success").GetBoolean());
            fileId = uploadJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        using var badUploadContent = new MultipartFormDataContent();
        badUploadContent.Add(new StringContent(employeeId.ToString()), "employeeId");
        badUploadContent.Add(new StringContent(token), "__RequestVerificationToken");
        var badFile = new ByteArrayContent(new byte[] { 1, 2, 3 });
        badFile.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
        badUploadContent.Add(badFile, "file", "malware.exe");
        var badUpload = await adminClient.PostAsync("/HRM/EmployeeInformation/UploadFile", badUploadContent);
        Assert.Equal(HttpStatusCode.BadRequest, badUpload.StatusCode);
        Assert.Contains("Upload a PDF", await badUpload.Content.ReadAsStringAsync());

        var download = await adminClient.GetAsync($"/HRM/EmployeeInformation/DownloadFile/{fileId}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(fileBytes, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal("text/plain", download.Content.Headers.ContentType?.MediaType);

        var updateFields = new Dictionary<string, string>(baseFields)
        {
            ["FirstName"] = "Augusta",
            ["DesignationId"] = "",
            ["Educations[0].Qualification"] = "MBA",
            ["Educations[0].Institution"] = "Business School",
            ["Educations[0].IsCompleted"] = "false",
            ["__RequestVerificationToken"] = token
        };
        var update = await adminClient.PostAsync(
            $"/HRM/EmployeeInformation/Update/{employeeId}",
            new FormUrlEncodedContent(updateFields));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Contains("\"success\":true", await update.Content.ReadAsStringAsync());

        var updatedGet = await adminClient.GetStringAsync($"/HRM/EmployeeInformation/Get/{employeeId}");
        using (var updated = JsonDocument.Parse(updatedGet))
        {
            var data = updated.RootElement.GetProperty("data");
            Assert.Equal("Augusta", data.GetProperty("firstName").GetString());
            Assert.Equal(JsonValueKind.Null, data.GetProperty("designationId").ValueKind);
            Assert.Equal(JsonValueKind.Null, data.GetProperty("designationName").ValueKind);
            var education = Assert.Single(data.GetProperty("educations").EnumerateArray());
            Assert.Equal("MBA", education.GetProperty("qualification").GetString());
            Assert.False(education.GetProperty("isCompleted").GetBoolean());
            Assert.Empty(data.GetProperty("academicRecords").EnumerateArray());
            Assert.Empty(data.GetProperty("parents").EnumerateArray());
            Assert.Empty(data.GetProperty("children").EnumerateArray());
            Assert.Single(data.GetProperty("files").EnumerateArray());
            Assert.Equal(photoPath, data.GetProperty("photoPath").GetString());
        }

        // Tenant isolation: Globex cannot view, download, modify or delete Acme employee records.
        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLoginToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLoginToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/HRM/EmployeeInformation");

        var globexList = await globexClient.GetStringAsync("/HRM/EmployeeInformation/List");
        Assert.DoesNotContain("INT-EMP-001", globexList);
        Assert.Equal(HttpStatusCode.NotFound,
            (await globexClient.GetAsync($"/HRM/EmployeeInformation/Get/{employeeId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await globexClient.GetAsync($"/HRM/EmployeeInformation/DownloadFile/{fileId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await globexClient.PostAsync($"/HRM/EmployeeInformation/Delete/{employeeId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = globexToken
                }))).StatusCode);

        // Standard users can read and download but cannot create, upload or delete.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var userPage = await userClient.GetAsync("/HRM/EmployeeInformation");
        var userPageHtml = await userPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userPage.StatusCode);
        Assert.Contains("EmployeeInformationPage", userPageHtml);
        Assert.Contains("data-can-open-entry=\"true\"", userPageHtml);
        Assert.DoesNotContain("EmployeeInformationGrid", userPageHtml);

        var userEntryPage = await userClient.GetAsync("/HRM/EmployeeEntry");
        var userEntryHtml = await userEntryPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, userEntryPage.StatusCode);
        Assert.Contains("EmployeeEntryPage", userEntryHtml);
        Assert.Contains("data-can-create=\"false\"", userEntryHtml);
        Assert.Contains("data-can-update=\"false\"", userEntryHtml);
        Assert.Contains("data-can-delete=\"false\"", userEntryHtml);

        Assert.Contains("INT-EMP-001", await userClient.GetStringAsync("/HRM/EmployeeInformation/List"));
        Assert.Equal(HttpStatusCode.OK,
            (await userClient.GetAsync($"/HRM/EmployeeInformation/DownloadFile/{fileId}")).StatusCode);

        var userReadToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/EmployeeEntry");
        var forbidden = await userClient.PostAsync("/HRM/EmployeeInformation/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["EmployeeNo"] = "INT-EMP-NO",
                ["FirstName"] = "No",
                ["LastName"] = "Access",
                ["Email"] = "no.access@acme.example",
                ["JoinedOn"] = "2026-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = userReadToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);

        using var readOnlyUpload = new MultipartFormDataContent();
        readOnlyUpload.Add(new StringContent(employeeId.ToString()), "employeeId");
        readOnlyUpload.Add(new StringContent(userReadToken), "__RequestVerificationToken");
        var blockedFile = new ByteArrayContent(fileBytes);
        blockedFile.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        readOnlyUpload.Add(blockedFile, "file", "blocked.txt");
        var forbiddenUpload = await userClient.PostAsync("/HRM/EmployeeInformation/UploadFile", readOnlyUpload);
        Assert.Equal(HttpStatusCode.Redirect, forbiddenUpload.StatusCode);
        Assert.Contains("AccessDenied", forbiddenUpload.Headers.Location?.OriginalString ?? string.Empty);

        var forbiddenFileDelete = await userClient.PostAsync($"/HRM/EmployeeInformation/DeleteFile/{fileId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = userReadToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenFileDelete.StatusCode);
        Assert.Contains("AccessDenied", forbiddenFileDelete.Headers.Location?.OriginalString ?? string.Empty);

        using var readOnlyPhoto = new MultipartFormDataContent();
        readOnlyPhoto.Add(new StringContent(employeeId.ToString()), "employeeId");
        readOnlyPhoto.Add(new StringContent(userReadToken), "__RequestVerificationToken");
        var blockedPhoto = new ByteArrayContent(photoBytes);
        blockedPhoto.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        readOnlyPhoto.Add(blockedPhoto, "photo", "blocked.png");
        var forbiddenPhoto = await userClient.PostAsync("/HRM/EmployeeInformation/UploadPhoto", readOnlyPhoto);
        Assert.Equal(HttpStatusCode.Redirect, forbiddenPhoto.StatusCode);
        Assert.Contains("AccessDenied", forbiddenPhoto.Headers.Location?.OriginalString ?? string.Empty);

        var deleteFile = await adminClient.PostAsync($"/HRM/EmployeeInformation/DeleteFile/{fileId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, deleteFile.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await adminClient.GetAsync($"/HRM/EmployeeInformation/DownloadFile/{fileId}")).StatusCode);

        var delete = await adminClient.PostAsync($"/HRM/EmployeeInformation/Delete/{employeeId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.DoesNotContain("INT-EMP-001", await adminClient.GetStringAsync("/HRM/EmployeeInformation/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_run_daily_attendance_workflows_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var manualToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/ManualAttendanceEntry");
        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var employeeNo = $"DA-{tag}";
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = employeeNo,
                ["FirstName"] = "Daily",
                ["LastName"] = $"Attendance {tag}",
                ["Email"] = $"daily.attendance.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var employeeJson = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = employeeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        const string manualDate = "2032-05-10";

        // Manual attendance entry: create, duplicate guard, update and correction.
        var create = await adminClient.PostAsync("/HRM/ManualAttendanceEntry/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = manualDate,
                ["CheckInTime"] = manualDate + "T09:00:00",
                ["CheckOutTime"] = manualDate + "T18:00:00",
                ["Status"] = "Present",
                ["Source"] = "Manual",
                ["Remarks"] = "Workflow test record",
                ["__RequestVerificationToken"] = manualToken
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        Guid recordId;
        using (var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync()))
        {
            Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
            recordId = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var duplicate = await adminClient.PostAsync("/HRM/ManualAttendanceEntry/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = manualDate,
                ["Status"] = "Present",
                ["Source"] = "Manual",
                ["__RequestVerificationToken"] = manualToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("already exists", await duplicate.Content.ReadAsStringAsync());

        var update = await adminClient.PostAsync($"/HRM/ManualAttendanceEntry/Update/{recordId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = manualDate,
                ["CheckInTime"] = manualDate + "T09:05:00",
                ["CheckOutTime"] = manualDate + "T18:05:00",
                ["Status"] = "Present",
                ["Source"] = "Manual",
                ["Remarks"] = "Updated workflow test record",
                ["__RequestVerificationToken"] = manualToken
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var correctionToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceCorrection");
        var correction = await adminClient.PostAsync($"/HRM/AttendanceCorrection/Correct/{recordId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["CheckInTime"] = manualDate + "T09:15:00",
                ["CheckOutTime"] = manualDate + "T17:45:00",
                ["Status"] = "Present",
                ["CorrectionReason"] = "Missed biometric punch",
                ["Remarks"] = "Corrected in workflow test",
                ["__RequestVerificationToken"] = correctionToken
            }));
        Assert.Equal(HttpStatusCode.OK, correction.StatusCode);
        using (var correctedJson = JsonDocument.Parse(
                   await adminClient.GetStringAsync($"/HRM/AttendanceCorrection/Get/{recordId}")))
        {
            Assert.True(correctedJson.RootElement.GetProperty("isCorrected").GetBoolean());
            Assert.Equal("Missed biometric punch",
                correctedJson.RootElement.GetProperty("correctionReason").GetString());
        }

        // Regularization request: duplicate guards, update, delete and approval applying the correction.
        var regularizationToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceRegularization");
        const string regularizationDate = "2032-05-11";
        var regularizationCreate = await adminClient.PostAsync("/HRM/AttendanceRegularization/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = regularizationDate,
                ["RequestType"] = "Correction",
                ["RequestedCheckIn"] = regularizationDate + "T09:00:00",
                ["RequestedCheckOut"] = regularizationDate + "T18:00:00",
                ["RequestedStatus"] = "Present",
                ["Reason"] = "Forgot to punch out",
                ["__RequestVerificationToken"] = regularizationToken
            }));
        Assert.Equal(HttpStatusCode.OK, regularizationCreate.StatusCode);
        Guid regularizationId;
        using (var regularizationJson = JsonDocument.Parse(await regularizationCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(regularizationJson.RootElement.GetProperty("success").GetBoolean());
            regularizationId = regularizationJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var regularizationDuplicate = await adminClient.PostAsync("/HRM/AttendanceRegularization/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = regularizationDate,
                ["RequestType"] = "Correction",
                ["RequestedStatus"] = "Present",
                ["Reason"] = "Duplicate request",
                ["__RequestVerificationToken"] = regularizationToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, regularizationDuplicate.StatusCode);
        Assert.Contains("pending regularization request already exists",
            await regularizationDuplicate.Content.ReadAsStringAsync());

        const string secondRegularizationDate = "2032-05-12";
        var secondRegularization = await adminClient.PostAsync("/HRM/AttendanceRegularization/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = secondRegularizationDate,
                ["RequestType"] = "Correction",
                ["RequestedStatus"] = "Present",
                ["Reason"] = "Second request",
                ["__RequestVerificationToken"] = regularizationToken
            }));
        Assert.Equal(HttpStatusCode.OK, secondRegularization.StatusCode);
        Guid secondRegularizationId;
        using (var secondJson = JsonDocument.Parse(await secondRegularization.Content.ReadAsStringAsync()))
        {
            secondRegularizationId = secondJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var conflictingUpdate = await adminClient.PostAsync(
            $"/HRM/AttendanceRegularization/Update/{secondRegularizationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = regularizationDate,
                ["RequestType"] = "Correction",
                ["RequestedStatus"] = "Present",
                ["Reason"] = "Conflicting update",
                ["__RequestVerificationToken"] = regularizationToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, conflictingUpdate.StatusCode);
        Assert.Contains("pending regularization request already exists",
            await conflictingUpdate.Content.ReadAsStringAsync());

        var secondDelete = await adminClient.PostAsync(
            $"/HRM/AttendanceRegularization/Delete/{secondRegularizationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = regularizationToken
            }));
        Assert.Equal(HttpStatusCode.OK, secondDelete.StatusCode);

        var approvalToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceApproval");
        var approve = await adminClient.PostAsync($"/HRM/AttendanceApproval/Approve/{regularizationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Approved in workflow test",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        var dailyList = await adminClient.GetStringAsync(
            $"/HRM/DailyAttendance/List?fromDate={manualDate}&toDate=2032-05-12&employeeId={employeeId}");
        Assert.Contains("Regularization approved: Forgot to punch out", dailyList);

        // Device logs: process in batch, including in-batch duplicate detection.
        var deviceLogToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceDeviceLogs");
        foreach (var entry in new[]
                 {
                     ("2032-05-13T09:00:00", "CheckIn"),
                     ("2032-05-13T09:00:00", "CheckIn"),
                     ("2032-05-13T18:00:00", "CheckOut")
                 })
        {
            var logCreate = await adminClient.PostAsync("/HRM/AttendanceDeviceLogs/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["EmployeeId"] = employeeId.ToString(),
                    ["PunchTime"] = entry.Item1,
                    ["PunchType"] = entry.Item2,
                    ["Remarks"] = "Biometric import",
                    ["__RequestVerificationToken"] = deviceLogToken
                }));
            Assert.Equal(HttpStatusCode.OK, logCreate.StatusCode);
        }

        var process = await adminClient.PostAsync("/HRM/AttendanceDeviceLogs/Process",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = "2032-05-13",
                ["ToDate"] = "2032-05-13",
                ["__RequestVerificationToken"] = deviceLogToken
            }));
        Assert.Equal(HttpStatusCode.OK, process.StatusCode);
        using (var processJson = JsonDocument.Parse(await process.Content.ReadAsStringAsync()))
        {
            Assert.True(processJson.RootElement.GetProperty("success").GetBoolean());
            var data = processJson.RootElement.GetProperty("data");
            Assert.Equal(3, data.GetProperty("totalLogs").GetInt32());
            Assert.Equal(2, data.GetProperty("processed").GetInt32());
            Assert.Equal(1, data.GetProperty("skipped").GetInt32());
        }

        var deviceLogList = await adminClient.GetStringAsync(
            "/HRM/AttendanceDeviceLogs/List?fromDate=2032-05-13&toDate=2032-05-13");
        Assert.Contains("Processed", deviceLogList);
        Assert.Contains("Skipped", deviceLogList);

        // Bulk attendance processing derives a record for an active employee.
        var bulkToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/BulkAttendanceProcessing");
        var bulk = await adminClient.PostAsync("/HRM/BulkAttendanceProcessing/Process",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = "2032-05-14",
                ["ToDate"] = "2032-05-14",
                ["EmployeeId"] = employeeId.ToString(),
                ["OverwriteExisting"] = "true",
                ["__RequestVerificationToken"] = bulkToken
            }));
        Assert.Equal(HttpStatusCode.OK, bulk.StatusCode);
        using (var bulkJson = JsonDocument.Parse(await bulk.Content.ReadAsStringAsync()))
        {
            Assert.True(bulkJson.RootElement.GetProperty("success").GetBoolean());
            var data = bulkJson.RootElement.GetProperty("data");
            Assert.Equal(1, data.GetProperty("employeesProcessed").GetInt32());
            Assert.True(
                data.GetProperty("recordsCreated").GetInt32() +
                data.GetProperty("recordsUpdated").GetInt32() >= 1);
        }

        // Invalid import upload is rejected with a readable error.
        var importToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceImport");
        using (var multipart = new MultipartFormDataContent())
        {
            multipart.Add(new StringContent(importToken), "__RequestVerificationToken");
            var invalidFile = new ByteArrayContent("not an excel workbook"u8.ToArray());
            invalidFile.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            multipart.Add(invalidFile, "file", "attendance.xlsx");
            var upload = await adminClient.PostAsync("/HRM/AttendanceImport/Upload", multipart);
            Assert.Equal(HttpStatusCode.BadRequest, upload.StatusCode);
            Assert.Contains("could not be read", await upload.Content.ReadAsStringAsync());
        }

        // Standard users can read attendance but cannot mutate it.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");
        var userRead = await userClient.GetAsync(
            $"/HRM/DailyAttendance/List?fromDate={manualDate}&toDate=2032-05-14&employeeId={employeeId}");
        Assert.Equal(HttpStatusCode.OK, userRead.StatusCode);

        var userToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/ManualAttendanceEntry");
        var userCreate = await userClient.PostAsync("/HRM/ManualAttendanceEntry/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = "2032-05-15",
                ["Status"] = "Present",
                ["Source"] = "Manual",
                ["Remarks"] = "Should not be created",
                ["__RequestVerificationToken"] = userToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, userCreate.StatusCode);
        Assert.Contains("AccessDenied", userCreate.Headers.Location?.OriginalString ?? string.Empty);
        var adminCheck = await adminClient.GetStringAsync(
            "/HRM/DailyAttendance/List?fromDate=2032-05-15&toDate=2032-05-15");
        Assert.DoesNotContain("Should not be created", adminCheck);
    }

    [Fact]
    public async Task Standard_user_gets_personal_dashboard_and_cannot_open_admin_dashboard()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var usersHtml = await adminClient.GetStringAsync("/Administration/Users");
        var userId = ExtractUserId(usersHtml, "user@acme.local");
        Assert.False(string.IsNullOrWhiteSpace(userId));

        // Try to grant the company-wide dashboard directly; AdminOnly pages must ignore user grants.
        var matrixUrl = $"/Administration/Permissions/Edit?userId={userId}";
        var matrixToken = await GetAntiforgeryTokenAsync(adminClient, matrixUrl);
        var save = await adminClient.PostAsync(matrixUrl, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["UserId"] = userId,
            ["DisplayName"] = "Acme Sales User",
            ["Email"] = "user@acme.local",
            ["Rows[0].PageKey"] = "CRM.Dashboard",
            ["Rows[0].CanCreate"] = "true",
            ["Rows[0].CanRead"] = "true",
            ["Rows[0].CanUpdate"] = "true",
            ["Rows[0].CanDelete"] = "true",
            ["__RequestVerificationToken"] = matrixToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var adminDashboard = await userClient.GetAsync("/CRM/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, adminDashboard.StatusCode);
        Assert.Contains("AccessDenied", adminDashboard.Headers.Location?.OriginalString ?? string.Empty);

        var salesDashboard = await userClient.GetAsync("/CRM/Dashboard/SalesExecutive");
        var salesHtml = await salesDashboard.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, salesDashboard.StatusCode);
        Assert.Contains("My sales cockpit", salesHtml);
        Assert.Contains("id=\"crmDashboardData\"", salesHtml);
        Assert.Contains("chart.umd.min.js", salesHtml);
        Assert.Contains("id=\"crmHeroSpark\"", salesHtml);

        var crmRoot = await userClient.GetAsync("/CRM");
        Assert.Equal(HttpStatusCode.Redirect, crmRoot.StatusCode);
        Assert.Contains("/CRM/Dashboard/SalesExecutive", crmRoot.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_customer_type()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/CustomerTypes");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/CustomerTypes");

        var create = await client.PostAsync("/CRM/CustomerTypes/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Enterprise",
                ["Description"] = "Large accounts",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var list = await client.GetStringAsync("/CRM/CustomerTypes/List");
        Assert.Contains("Enterprise", list);

        var update = await client.PostAsync($"/CRM/CustomerTypes/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Enterprise Plus",
                ["Description"] = "Large accounts",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        list = await client.GetStringAsync("/CRM/CustomerTypes/List");
        Assert.Contains("Enterprise Plus", list);

        var delete = await client.PostAsync($"/CRM/CustomerTypes/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/CustomerTypes/List");
        Assert.DoesNotContain("Enterprise Plus", list);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_monthly_target()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/MonthlyTargets");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        Assert.Contains("Monthly revenue goal", await index.Content.ReadAsStringAsync());

        var summaryJson = await client.GetStringAsync("/CRM/MonthlyTargets/Summary");
        Assert.Contains("targetAmount", summaryJson);

        var usersHtml = await client.GetStringAsync("/Administration/Users");
        var ownerId = ExtractUserId(usersHtml, "user@acme.local");
        Assert.False(string.IsNullOrWhiteSpace(ownerId));

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/MonthlyTargets");

        var create = await client.PostAsync("/CRM/MonthlyTargets/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["AssignedUserId"] = ownerId,
                ["Year"] = "2099",
                ["Month"] = "1",
                ["TargetAmount"] = "12345",
                ["Notes"] = "Future goal",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var duplicate = await client.PostAsync("/CRM/MonthlyTargets/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["AssignedUserId"] = ownerId,
                ["Year"] = "2099",
                ["Month"] = "1",
                ["TargetAmount"] = "5000",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

        var list = await client.GetStringAsync("/CRM/MonthlyTargets/List");
        Assert.Contains("January 2099", list);
        Assert.Contains("Acme Sales User", list);

        var update = await client.PostAsync($"/CRM/MonthlyTargets/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["AssignedUserId"] = ownerId,
                ["Year"] = "2099",
                ["Month"] = "2",
                ["TargetAmount"] = "15000",
                ["Notes"] = "Future goal revised",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        list = await client.GetStringAsync("/CRM/MonthlyTargets/List");
        Assert.Contains("February 2099", list);

        var delete = await client.PostAsync($"/CRM/MonthlyTargets/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/MonthlyTargets/List");
        Assert.DoesNotContain("February 2099", list);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_lead_source()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/LeadSources");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/LeadSources");

        var create = await client.PostAsync("/CRM/LeadSources/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Webinar",
                ["Description"] = "Online event",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var list = await client.GetStringAsync("/CRM/LeadSources/List");
        Assert.Contains("Webinar", list);

        var update = await client.PostAsync($"/CRM/LeadSources/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Webinar Plus",
                ["Description"] = "Online event",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        list = await client.GetStringAsync("/CRM/LeadSources/List");
        Assert.Contains("Webinar Plus", list);

        var delete = await client.PostAsync($"/CRM/LeadSources/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/LeadSources/List");
        Assert.DoesNotContain("Webinar Plus", list);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_sales_pipeline()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/SalesPipelines");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/SalesPipelines");

        var create = await client.PostAsync("/CRM/SalesPipelines/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Partner Pipeline",
                ["Description"] = "Channel partner deals",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var list = await client.GetStringAsync("/CRM/SalesPipelines/List");
        Assert.Contains("Partner Pipeline", list);

        var update = await client.PostAsync($"/CRM/SalesPipelines/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Partner Pipeline Plus",
                ["Description"] = "Channel partner deals",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        list = await client.GetStringAsync("/CRM/SalesPipelines/List");
        Assert.Contains("Partner Pipeline Plus", list);

        var delete = await client.PostAsync($"/CRM/SalesPipelines/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/SalesPipelines/List");
        Assert.DoesNotContain("Partner Pipeline Plus", list);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_service()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/Services");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/Services");

        var create = await client.PostAsync("/CRM/Services/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Consulting",
                ["Description"] = "Advisory services",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var list = await client.GetStringAsync("/CRM/Services/List");
        Assert.Contains("Consulting", list);

        var update = await client.PostAsync($"/CRM/Services/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Consulting Plus",
                ["Description"] = "Advisory services",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        list = await client.GetStringAsync("/CRM/Services/List");
        Assert.Contains("Consulting Plus", list);

        var delete = await client.PostAsync($"/CRM/Services/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/Services/List");
        Assert.DoesNotContain("Consulting Plus", list);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_lead_stage()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/LeadStages");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/LeadStages");

        var create = await client.PostAsync("/CRM/LeadStages/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Proposal",
                ["Description"] = "Proposal sent to the lead",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var list = await client.GetStringAsync("/CRM/LeadStages/List");
        Assert.Contains("Proposal", list);

        var update = await client.PostAsync($"/CRM/LeadStages/Update/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Name"] = "Proposal Sent",
                ["Description"] = "Proposal sent to the lead",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        list = await client.GetStringAsync("/CRM/LeadStages/List");
        Assert.Contains("Proposal Sent", list);

        var delete = await client.PostAsync($"/CRM/LeadStages/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/LeadStages/List");
        Assert.DoesNotContain("Proposal Sent", list);
    }

    [Fact]
    public async Task Tenant_admin_can_crud_a_lead()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/Leads");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/Leads");
        using var options = JsonDocument.Parse(await client.GetStringAsync("/CRM/Leads/Options"));

        var form = new Dictionary<string, string>
        {
            ["Name"] = "Northwind Lead",
            ["CompanyName"] = "Northwind Traders",
            ["Email"] = "buyer@northwind.example",
            ["Phone"] = "+1 555 0142",
            ["EstimatedBudget"] = "12500.50",
            ["CustomerTypeId"] = FirstOptionId(options.RootElement, "customerTypes").ToString(),
            ["LeadSourceId"] = FirstOptionId(options.RootElement, "leadSources").ToString(),
            ["LeadStageId"] = FirstOptionId(options.RootElement, "leadStages").ToString(),
            ["ServiceId"] = FirstOptionId(options.RootElement, "services").ToString(),
            ["IsConvertedToDeal"] = "false",
            ["__RequestVerificationToken"] = token
        };

        var create = await client.PostAsync("/CRM/Leads/Create", new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var list = await client.GetStringAsync("/CRM/Leads/List");
        Assert.Contains("Northwind Lead", list);

        form["Name"] = "Northwind Lead Updated";
        form["EstimatedBudget"] = "15000";
        var update = await client.PostAsync($"/CRM/Leads/Update/{id}", new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        list = await client.GetStringAsync("/CRM/Leads/List");
        Assert.Contains("Northwind Lead Updated", list);

        var delete = await client.PostAsync($"/CRM/Leads/Delete/{id}", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/Leads/List");
        Assert.DoesNotContain("Northwind Lead Updated", list);
    }

    [Fact]
    public async Task Tenants_leads_grid_pages_sorts_and_filters_on_the_server()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var paged = await client.GetStringAsync(
            "/CRM/Leads/List?page=1&pageSize=10&sortBy=estimatedBudget&sortDir=desc");
        using var pagedJson = JsonDocument.Parse(paged);

        Assert.True(pagedJson.RootElement.GetProperty("totalCount").GetInt32() >= 1);
        Assert.True(pagedJson.RootElement.GetProperty("items").GetArrayLength() <= 10);
        Assert.Equal(
            "Acme Enterprise Lead",
            pagedJson.RootElement.GetProperty("items")[0].GetProperty("name").GetString());

        // Lookup columns sort through correlated subqueries - make sure EF can
        // translate every sort the grid can send.
        foreach (var sortBy in new[]
                 {
                     "name", "companyName", "email", "phone", "leadStageName", "leadSourceName",
                     "assignedUserName", "nextFollowUpDate", "creationTime"
                 })
        {
            var sorted = await client.GetStringAsync(
                $"/CRM/Leads/List?page=1&pageSize=5&sortBy={sortBy}&sortDir=asc");
            using var sortedJson = JsonDocument.Parse(sorted);
            Assert.True(sortedJson.RootElement.GetProperty("totalCount").GetInt32() >= 1);
        }

        var filters = Uri.EscapeDataString(
            "[{\"field\":\"estimatedBudget\",\"type\":\"greaterThan\",\"value\":\"40000\"}]");
        var filtered = await client.GetStringAsync(
            $"/CRM/Leads/List?page=1&pageSize=10&filters={filters}");
        using var filteredJson = JsonDocument.Parse(filtered);

        Assert.Equal(1, filteredJson.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(
            "Acme Enterprise Lead",
            filteredJson.RootElement.GetProperty("items")[0].GetProperty("name").GetString());

        var lookupFilters = Uri.EscapeDataString(
            "[{\"field\":\"leadStageName\",\"type\":\"contains\",\"value\":\"Qualified\"}," +
            "{\"field\":\"assignedUserName\",\"type\":\"contains\",\"value\":\"Acme Sales\"}," +
            "{\"field\":\"nextFollowUpDate\",\"type\":\"greaterThanOrEqual\",\"value\":\"2000-01-01\"}]");
        var lookupFiltered = await client.GetStringAsync(
            $"/CRM/Leads/List?page=1&pageSize=10&filters={lookupFilters}");
        using var lookupJson = JsonDocument.Parse(lookupFiltered);

        Assert.Equal(1, lookupJson.RootElement.GetProperty("totalCount").GetInt32());

        var missing = Uri.EscapeDataString(
            "[{\"field\":\"name\",\"type\":\"contains\",\"value\":\"no-such-lead\"}]");
        var empty = await client.GetStringAsync(
            $"/CRM/Leads/List?page=1&pageSize=10&filters={missing}");
        using var emptyJson = JsonDocument.Parse(empty);

        Assert.Equal(0, emptyJson.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Tenant_admin_can_export_leads_as_csv()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var response = await client.GetAsync("/CRM/Leads/Export");
        var csv = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Acme Enterprise Lead", csv);
    }

    [Fact]
    public async Task Tenant_admin_can_create_and_delete_a_lead_stage_history_entry()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var index = await client.GetAsync("/CRM/LeadStageHistories");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/CRM/LeadStageHistories");
        using var options = JsonDocument.Parse(
            await client.GetStringAsync("/CRM/LeadStageHistories/Options"));

        var create = await client.PostAsync("/CRM/LeadStageHistories/Create", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["LeadId"] = FirstOptionId(options.RootElement, "leads").ToString(),
                ["NewStageId"] = FirstOptionId(options.RootElement, "stages").ToString(),
                ["Remarks"] = "Integration-test stage change",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var id = createJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var list = await client.GetStringAsync("/CRM/LeadStageHistories/List");
        Assert.Contains("Integration-test stage change", list);

        var delete = await client.PostAsync(
            $"/CRM/LeadStageHistories/Delete/{id}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        list = await client.GetStringAsync("/CRM/LeadStageHistories/List");
        Assert.DoesNotContain("Integration-test stage change", list);
    }

    [Fact]
    public async Task Host_can_open_a_tenant_access_matrix()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, token, "host@multiterp.local", "Host@12345", tenantSlug: null);

        var tenantsHtml = await client.GetStringAsync("/Administration/Tenants");
        var match = Regex.Match(tenantsHtml, "/Administration/Tenants/Access/([0-9a-fA-F-]{36})");
        if (!match.Success)
        {
            match = Regex.Match(tenantsHtml, "Access\\?id=([0-9a-fA-F-]{36})");
        }

        Assert.True(match.Success, "No tenant access link was rendered.");

        var response = await client.GetAsync($"/Administration/Tenants/Access/{match.Groups[1].Value}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Host grants", html);
        Assert.Contains("CRM", html);
    }

    [Fact]
    public async Task Tenant_admin_can_grant_update_and_standard_user_receives_it()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var usersHtml = await adminClient.GetStringAsync("/Administration/Users");
        var userId = ExtractUserId(usersHtml, "user@acme.local");
        Assert.False(string.IsNullOrWhiteSpace(userId));

        var matrixUrl = $"/Administration/Permissions/Edit?userId={userId}";
        var matrixToken = await GetAntiforgeryTokenAsync(adminClient, matrixUrl);

        var form = new Dictionary<string, string>
        {
            ["UserId"] = userId,
            ["DisplayName"] = "Acme Sales User",
            ["Email"] = "user@acme.local",
            ["Rows[0].PageKey"] = "CRM.CustomerTypes",
            ["Rows[0].CanCreate"] = "true",
            ["Rows[0].CanRead"] = "true",
            ["Rows[0].CanUpdate"] = "true",
            ["Rows[0].CanDelete"] = "false",
            ["__RequestVerificationToken"] = matrixToken
        };

        var save = await adminClient.PostAsync(matrixUrl, new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);
        Assert.Contains("/Administration/Users", save.Headers.Location?.OriginalString ?? string.Empty);

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var customerTypesHtml = await userClient.GetStringAsync("/CRM/CustomerTypes");
        Assert.Contains("CustomerTypesGrid", customerTypesHtml);

        var deleteAttempt = await userClient.PostAsync(
            $"/CRM/CustomerTypes/Delete/{Guid.NewGuid()}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] =
                    await GetAntiforgeryTokenAsync(userClient, "/CRM/CustomerTypes")
            }));

        Assert.Equal(HttpStatusCode.Redirect, deleteAttempt.StatusCode);
        Assert.Contains(
            "AccessDenied",
            deleteAttempt.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Host_can_create_a_tenant_with_module_grants()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "host@multiterp.local", "Host@12345", tenantSlug: null);

        var createToken = await GetAntiforgeryTokenAsync(client, "/Administration/Tenants/Create");
        var form = new Dictionary<string, string>
        {
            ["Name"] = "Initech",
            ["Slug"] = "initech",
            ["Plan"] = "Standard",
            ["AdminDisplayName"] = "Bill Lumbergh",
            ["AdminEmail"] = "admin@initech.local",
            ["AdminPassword"] = "Initech@12345",
            ["EnabledModules"] = "CRM",
            ["__RequestVerificationToken"] = createToken
        };

        var response = await client.PostAsync("/Administration/Tenants/Create", new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Administration/Tenants", response.Headers.Location?.OriginalString ?? string.Empty);

        var tenantsHtml = await client.GetStringAsync("/Administration/Tenants");
        Assert.Contains("Initech", tenantsHtml);

        using var newTenantClient = _factory.CreateClient();
        var tenantLoginToken = await GetAntiforgeryTokenAsync(newTenantClient, "/Account/Login");
        var login = await PostLoginAsync(
            newTenantClient, tenantLoginToken, "admin@initech.local", "Initech@12345", tenantSlug: "initech");

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal("/", login.RequestMessage?.RequestUri?.AbsolutePath);
    }

    [Fact]
    public async Task Area_roots_redirect_instead_of_returning_404()
    {
        using var hostClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var hostToken = await GetAntiforgeryTokenAsync(hostClient, "/Account/Login");
        await PostLoginAsync(hostClient, hostToken, "host@multiterp.local", "Host@12345", tenantSlug: null);

        var hostArea = await hostClient.GetAsync("/Administration");
        Assert.Equal(HttpStatusCode.Redirect, hostArea.StatusCode);
        Assert.Contains("/Administration/Tenants", hostArea.Headers.Location?.OriginalString ?? string.Empty);

        using var tenantClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var tenantToken = await GetAntiforgeryTokenAsync(tenantClient, "/Account/Login");
        await PostLoginAsync(tenantClient, tenantToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tenantArea = await tenantClient.GetAsync("/Administration");
        Assert.Equal(HttpStatusCode.Redirect, tenantArea.StatusCode);
        Assert.Contains("/Administration/Users", tenantArea.Headers.Location?.OriginalString ?? string.Empty);

        var crmArea = await tenantClient.GetAsync("/CRM");
        Assert.Equal(HttpStatusCode.Redirect, crmArea.StatusCode);
        Assert.Contains("/CRM/Dashboard", crmArea.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Tenant_admin_can_auto_mark_punch_machine_attendance_and_view_monitoring()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var employeeNo = $"PM-{tag}";
        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = employeeNo,
                ["FirstName"] = "Punch",
                ["LastName"] = $"Machine {tag}",
                ["Email"] = $"punch.machine.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var employeeJson = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = employeeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        const string punchDate = "2032-06-01";

        // Pending device logs are converted to punches and then to a Present attendance record.
        var deviceLogToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceDeviceLogs");
        foreach (var entry in new[]
                 {
                     (punchDate + "T09:00:00", "CheckIn"),
                     (punchDate + "T18:00:00", "CheckOut")
                 })
        {
            var logCreate = await adminClient.PostAsync("/HRM/AttendanceDeviceLogs/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["EmployeeId"] = employeeId.ToString(),
                    ["PunchTime"] = entry.Item1,
                    ["PunchType"] = entry.Item2,
                    ["Remarks"] = "Punch machine test",
                    ["__RequestVerificationToken"] = deviceLogToken
                }));
            Assert.Equal(HttpStatusCode.OK, logCreate.StatusCode);
        }

        var punchToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PunchMachineAttendance");
        var process = await adminClient.PostAsync("/HRM/PunchMachineAttendance/Process",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = punchDate,
                ["ToDate"] = punchDate,
                ["EmployeeId"] = employeeId.ToString(),
                ["ProcessPendingLogs"] = "true",
                ["__RequestVerificationToken"] = punchToken
            }));
        Assert.Equal(HttpStatusCode.OK, process.StatusCode);
        using (var processJson = JsonDocument.Parse(await process.Content.ReadAsStringAsync()))
        {
            Assert.True(processJson.RootElement.GetProperty("success").GetBoolean());
            var data = processJson.RootElement.GetProperty("data");
            Assert.Equal(2, data.GetProperty("logsProcessed").GetInt32());
            Assert.Equal(2, data.GetProperty("punchesFound").GetInt32());
            Assert.Equal(1, data.GetProperty("recordsCreated").GetInt32());
            Assert.Equal(0, data.GetProperty("recordsSkipped").GetInt32());
        }

        // Re-running skips the already Present record instead of duplicating or overwriting it.
        var processAgain = await adminClient.PostAsync("/HRM/PunchMachineAttendance/Process",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = punchDate,
                ["ToDate"] = punchDate,
                ["EmployeeId"] = employeeId.ToString(),
                ["ProcessPendingLogs"] = "true",
                ["__RequestVerificationToken"] = punchToken
            }));
        Assert.Equal(HttpStatusCode.OK, processAgain.StatusCode);
        using (var processJson = JsonDocument.Parse(await processAgain.Content.ReadAsStringAsync()))
        {
            Assert.True(processJson.RootElement.GetProperty("success").GetBoolean());
            var data = processJson.RootElement.GetProperty("data");
            Assert.Equal(2, data.GetProperty("punchesFound").GetInt32());
            Assert.Equal(0, data.GetProperty("recordsCreated").GetInt32());
            Assert.Equal(0, data.GetProperty("recordsUpdated").GetInt32());
            Assert.Equal(1, data.GetProperty("recordsSkipped").GetInt32());
        }

        var preview = await adminClient.GetStringAsync(
            $"/HRM/PunchMachineAttendance/Preview?fromDate={punchDate}&toDate={punchDate}&employeeId={employeeId}");
        Assert.Contains(employeeNo, preview);
        Assert.Contains("Skip (already present)", preview);

        // Monitoring endpoints reflect the generated Present record.
        var dashboard = await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/DashboardData?date={punchDate}");
        Assert.Contains(employeeNo, await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/PresentEmployeesList?date={punchDate}&employeeId={employeeId}"));
        Assert.Contains("Present", dashboard);
        Assert.Contains("departments", dashboard);

        var rangeDashboard = await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/DashboardData?fromDate={punchDate}&toDate={punchDate}");
        Assert.Contains("\"fromDate\"", rangeDashboard);
        Assert.Contains(employeeNo, await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/PresentEmployeesList?fromDate={punchDate}&toDate={punchDate}&employeeIds={employeeId}&employeeIds={Guid.NewGuid()}"));

        var monitoringLookups = await adminClient.GetStringAsync("/HRM/AttendanceMonitoring/Lookups");
        Assert.Contains("\"branches\"", monitoringLookups);
        Assert.Contains("\"departments\"", monitoringLookups);
        Assert.Contains("\"sections\"", monitoringLookups);

        var history = await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/HistoryData?employeeId={employeeId}&fromDate={punchDate}&toDate={punchDate}");
        Assert.Contains(employeeNo, history);
        Assert.Contains("\"presentDays\":1", history);

        var multiEmployeeHistory = await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/HistoryData?fromDate={punchDate}&toDate={punchDate}&employeeIds={employeeId}&employeeIds={Guid.NewGuid()}");
        Assert.Contains(employeeNo, multiEmployeeHistory);
        Assert.Contains("\"presentDays\":1", multiEmployeeHistory);

        var live = await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/LiveData?date={punchDate}");
        Assert.Contains(employeeNo, live);
        Assert.Contains("\"totalPunches\":2", live);

        var late = await adminClient.GetAsync(
            $"/HRM/AttendanceMonitoring/LateEmployeesList?date={punchDate}&employeeId={employeeId}");
        Assert.Equal(HttpStatusCode.OK, late.StatusCode);
        var missingPunch = await adminClient.GetAsync(
            $"/HRM/AttendanceMonitoring/MissingPunchList?date={punchDate}&employeeId={employeeId}");
        Assert.Equal(HttpStatusCode.OK, missingPunch.StatusCode);

        // OutOfOffice is an accepted attendance status and surfaces in monitoring.
        const string oooDate = "2032-06-02";
        var manualToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/ManualAttendanceEntry");
        var oooCreate = await adminClient.PostAsync("/HRM/ManualAttendanceEntry/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["AttendanceDate"] = oooDate,
                ["Status"] = "OutOfOffice",
                ["Source"] = "Manual",
                ["Remarks"] = "Client visit",
                ["__RequestVerificationToken"] = manualToken
            }));
        Assert.Equal(HttpStatusCode.OK, oooCreate.StatusCode);
        var oooList = await adminClient.GetStringAsync(
            $"/HRM/AttendanceMonitoring/OutOfOfficeList?date={oooDate}&employeeId={employeeId}");
        Assert.Contains(employeeNo, oooList);
        Assert.Contains("OutOfOffice", oooList);

        // Standard user can read monitoring pages but cannot process punch machine attendance.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");
        Assert.Equal(HttpStatusCode.OK,
            (await userClient.GetAsync($"/HRM/AttendanceMonitoring/PresentEmployeesList?date={punchDate}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await userClient.GetAsync("/HRM/PunchMachineAttendance/Preview?fromDate=2032-06-01&toDate=2032-06-01")).StatusCode);
        var userPunchToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/PunchMachineAttendance");
        var forbidden = await userClient.PostAsync("/HRM/PunchMachineAttendance/Process",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = punchDate,
                ["ToDate"] = punchDate,
                ["EmployeeId"] = employeeId.ToString(),
                ["ProcessPendingLogs"] = "false",
                ["__RequestVerificationToken"] = userPunchToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Tenant_admin_can_ingest_biometric_device_punches_process_queue_and_monitor_devices()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var employeeNo = $"BM-{tag}";
        var biometricId = $"BIO-{tag}";
        var unknownBiometric = $"UNK-{tag}";
        const string punchDate = "2033-07-10";
        const string nextDate = "2033-07-11";

        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = employeeNo,
                ["FirstName"] = "Biometric",
                ["LastName"] = $"Machine {tag}",
                ["Email"] = $"biometric.machine.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var employeeJson = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = employeeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // Biometric mapping CRUD / duplicate guard.
        var mappingToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeBiometricMapping");
        var mappingCreate = await adminClient.PostAsync("/HRM/EmployeeBiometricMapping/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BiometricId"] = biometricId,
                ["Remarks"] = "Enrolled at main gate",
                ["__RequestVerificationToken"] = mappingToken
            }));
        Assert.Equal(HttpStatusCode.OK, mappingCreate.StatusCode);
        Guid mappingId;
        using (var mappingJson = JsonDocument.Parse(await mappingCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(mappingJson.RootElement.GetProperty("success").GetBoolean());
            var data = mappingJson.RootElement.GetProperty("data");
            mappingId = data.GetProperty("id").GetGuid();
            Assert.Equal(employeeId, data.GetProperty("employeeId").GetGuid());
            Assert.Equal(employeeNo, data.GetProperty("employeeNo").GetString());
            Assert.Equal(biometricId, data.GetProperty("biometricId").GetString());
        }

        var duplicateMapping = await adminClient.PostAsync("/HRM/EmployeeBiometricMapping/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BiometricId"] = biometricId.ToLowerInvariant(),
                ["__RequestVerificationToken"] = mappingToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicateMapping.StatusCode);
        Assert.Contains("already mapped", await duplicateMapping.Content.ReadAsStringAsync());

        var mappingListRaw = await adminClient.GetStringAsync(
            $"/HRM/EmployeeBiometricMapping/List?search={Uri.EscapeDataString(biometricId)}");
        Assert.Contains(biometricId, mappingListRaw);
        Assert.Contains(employeeNo, mappingListRaw);
        Assert.Contains("Enrolled at main gate", mappingListRaw);
        var mappingRows = await ReadJsonArrayAsync(adminClient,
            $"/HRM/EmployeeBiometricMapping/List?search={Uri.EscapeDataString(biometricId)}");
        Assert.Contains(mappingRows, x => x.GetProperty("id").GetGuid() == mappingId);

        // Attendance device and one-time connection code.
        var deviceName = $"Biometric Gate {tag}";
        var deviceCode = $"BG{tag}";
        var serial = $"SN-BM-{tag}";
        var deviceToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceDeviceSetup");
        var deviceCreate = await adminClient.PostAsync("/HRM/AttendanceDeviceSetup/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = deviceName,
                ["Code"] = deviceCode,
                ["DeviceType"] = "Biometric",
                ["SerialNumber"] = serial,
                ["Location"] = "Main Gate",
                ["Description"] = "Biometric ingress test device",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = deviceToken
            }));
        Assert.Equal(HttpStatusCode.OK, deviceCreate.StatusCode);
        Guid deviceId;
        using (var deviceJson = JsonDocument.Parse(await deviceCreate.Content.ReadAsStringAsync()))
        {
            deviceId = deviceJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var connectionToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/DeviceConnectionCodes");
        var generate = await adminClient.PostAsync("/HRM/DeviceConnectionCodes/Generate",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["deviceId"] = deviceId.ToString(),
                ["__RequestVerificationToken"] = connectionToken
            }));
        Assert.Equal(HttpStatusCode.OK, generate.StatusCode);
        string connectionCode;
        string connectionPrefix;
        using (var generateJson = JsonDocument.Parse(await generate.Content.ReadAsStringAsync()))
        {
            Assert.True(generateJson.RootElement.GetProperty("success").GetBoolean());
            var data = generateJson.RootElement.GetProperty("data");
            connectionCode = data.GetProperty("connectionCode").GetString()!;
            connectionPrefix = data.GetProperty("connectionCodePrefix").GetString()!;
            Assert.StartsWith("dev_", connectionCode);
            Assert.StartsWith("dev_", connectionPrefix);
            Assert.Equal(12, connectionPrefix.Length);
            Assert.Equal(deviceId, data.GetProperty("deviceId").GetGuid());
            Assert.Equal(deviceName, data.GetProperty("deviceName").GetString());
            Assert.Equal("X-Device-Code", data.GetProperty("headerName").GetString());
            Assert.Equal("/api/attendance/device/punches", data.GetProperty("punchEndpoint").GetString());
            Assert.Equal("/api/attendance/device/heartbeat", data.GetProperty("heartbeatEndpoint").GetString());
        }

        var connectionListRaw = await adminClient.GetStringAsync("/HRM/DeviceConnectionCodes/List");
        Assert.DoesNotContain(connectionCode, connectionListRaw);
        var connectionRows = await ReadJsonArrayAsync(adminClient, "/HRM/DeviceConnectionCodes/List");
        var connectionRow = Assert.Single(connectionRows, x => x.GetProperty("deviceId").GetGuid() == deviceId);
        Assert.True(connectionRow.GetProperty("hasConnectionCode").GetBoolean());
        Assert.Equal(connectionPrefix, connectionRow.GetProperty("connectionCodePrefix").GetString());
        Assert.Equal(deviceName, connectionRow.GetProperty("deviceName").GetString());

        static HttpRequestMessage DeviceJsonPost(string url, string? code, object body)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            if (code is not null)
            {
                request.Headers.Add("X-Device-Code", code);
            }

            return request;
        }

        static HttpRequestMessage HeartbeatPost(string? code)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/attendance/device/heartbeat");
            if (code is not null)
            {
                request.Headers.Add("X-Device-Code", code);
            }

            return request;
        }

        static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.Clone();
        }

        static JsonElement FindDeviceRow(JsonElement overview, Guid deviceId) =>
            overview.GetProperty("devices").EnumerateArray()
                .Single(x => x.GetProperty("deviceId").GetGuid() == deviceId);

        // Before any machine traffic the configured device has never connected.
        var overviewBefore = await ReadJsonAsync(await adminClient.GetAsync("/HRM/DeviceSyncStatus/Overview"));
        var rowBefore = FindDeviceRow(overviewBefore, deviceId);
        Assert.True(rowBefore.GetProperty("hasConnectionCode").GetBoolean());
        Assert.False(rowBefore.GetProperty("isOnline").GetBoolean());
        Assert.Equal("Never Connected", rowBefore.GetProperty("connectionState").GetString());
        Assert.Equal(0, rowBefore.GetProperty("totalLogs").GetInt32());

        using var deviceClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // The device ingress is anonymous but requires a valid connection code.
        var missingCode = await deviceClient.SendAsync(DeviceJsonPost(
            "/api/attendance/device/punches",
            null,
            new
            {
                punches = new object[]
                {
                    new { biometricId, punchTime = punchDate + "T09:00:00Z", punchType = "CheckIn" }
                }
            }));
        Assert.Equal(HttpStatusCode.Unauthorized, missingCode.StatusCode);
        var missingCodeJson = await ReadJsonAsync(missingCode);
        Assert.False(missingCodeJson.GetProperty("success").GetBoolean());
        Assert.Equal("Unauthorized", missingCodeJson.GetProperty("status").GetString());
        Assert.Contains("X-Device-Code", missingCodeJson.GetProperty("message").GetString());

        var invalidCode = await deviceClient.SendAsync(DeviceJsonPost(
            "/api/attendance/device/punches",
            "dev_not_a_real_device_code",
            new
            {
                punches = new object[]
                {
                    new { biometricId, punchTime = punchDate + "T09:00:00Z", punchType = "CheckIn" }
                }
            }));
        Assert.Equal(HttpStatusCode.Unauthorized, invalidCode.StatusCode);
        Assert.Equal("Unauthorized", (await ReadJsonAsync(invalidCode)).GetProperty("status").GetString());

        var heartbeat = await deviceClient.SendAsync(HeartbeatPost(connectionCode));
        Assert.Equal(HttpStatusCode.OK, heartbeat.StatusCode);
        var heartbeatJson = await ReadJsonAsync(heartbeat);
        Assert.True(heartbeatJson.GetProperty("success").GetBoolean());
        Assert.Equal("Accepted", heartbeatJson.GetProperty("status").GetString());
        Assert.Equal(deviceId, heartbeatJson.GetProperty("deviceId").GetGuid());
        Assert.Equal(deviceName, heartbeatJson.GetProperty("deviceName").GetString());
        Assert.NotEqual(JsonValueKind.Null, heartbeatJson.GetProperty("lastSeenAtUtc").ValueKind);

        var overviewOnline = await ReadJsonAsync(await adminClient.GetAsync("/HRM/DeviceSyncStatus/Overview"));
        var rowOnline = FindDeviceRow(overviewOnline, deviceId);
        Assert.True(rowOnline.GetProperty("isOnline").GetBoolean());
        Assert.Equal("Online", rowOnline.GetProperty("connectionState").GetString());

        // Batch: mapping match, in-batch duplicate, UserId alias match, EmployeeNo
        // fallback match, unmatched biometric and one invalid payload.
        var batchResponse = await deviceClient.SendAsync(DeviceJsonPost(
            "/api/attendance/device/punches",
            connectionCode,
            new
            {
                punches = new object[]
                {
                    new { biometricId, punchTime = punchDate + "T09:00:00Z", punchType = "CheckIn" },
                    new { biometricId, punchTime = punchDate + "T09:00:00Z", punchType = "CheckIn" },
                    new { userId = biometricId, punchTime = punchDate + "T18:00:00Z", punchType = "CheckOut" },
                    new { employeeNo, punchTime = punchDate + "T09:05:00Z", punchType = "CheckIn" },
                    new { biometricId = unknownBiometric, punchTime = punchDate + "T10:00:00Z", punchType = "CheckIn" },
                    new { punchTime = punchDate + "T12:00:00Z", punchType = "CheckIn" }
                }
            }));
        Assert.Equal(HttpStatusCode.OK, batchResponse.StatusCode);
        var batchJson = await ReadJsonAsync(batchResponse);
        Assert.True(batchJson.GetProperty("success").GetBoolean());
        Assert.Equal("Accepted", batchJson.GetProperty("status").GetString());
        Assert.Equal(deviceId, batchJson.GetProperty("deviceId").GetGuid());
        Assert.Equal(6, batchJson.GetProperty("received").GetInt32());
        Assert.Equal(4, batchJson.GetProperty("accepted").GetInt32());
        Assert.Equal(1, batchJson.GetProperty("duplicates").GetInt32());
        Assert.Equal(1, batchJson.GetProperty("invalid").GetInt32());
        Assert.Equal(3, batchJson.GetProperty("matched").GetInt32());
        Assert.Equal(1, batchJson.GetProperty("unmatched").GetInt32());
        Assert.Equal(1, batchJson.GetProperty("errors").GetArrayLength());
        Assert.Contains("Punch 6:", batchJson.GetProperty("errors")[0].GetString());

        var logRows = await ReadJsonArrayAsync(adminClient,
            $"/HRM/AttendanceDeviceLogs/List?deviceId={deviceId}&fromDate={punchDate}&toDate={punchDate}");
        Assert.Equal(4, logRows.Count);
        var unknownLogRow = Assert.Single(logRows, x =>
            x.GetProperty("biometricId").GetString() == unknownBiometric);
        var unknownLogId = unknownLogRow.GetProperty("id").GetGuid();
        Assert.Equal(JsonValueKind.Null, unknownLogRow.GetProperty("employeeId").ValueKind);
        Assert.Equal("Pending", unknownLogRow.GetProperty("processStatus").GetString());
        var mappedCheckInRow = Assert.Single(logRows, x =>
            x.GetProperty("biometricId").GetString() == biometricId &&
            x.GetProperty("punchType").GetString() == "CheckIn");
        Assert.Equal(employeeId, mappedCheckInRow.GetProperty("employeeId").GetGuid());
        Assert.Equal(employeeNo, mappedCheckInRow.GetProperty("employeeNo").GetString());
        var fallbackRow = Assert.Single(logRows, x =>
            x.GetProperty("biometricId").ValueKind == JsonValueKind.Null &&
            x.GetProperty("punchType").GetString() == "CheckIn");
        Assert.Equal(employeeId, fallbackRow.GetProperty("employeeId").GetGuid());
        Assert.Equal(employeeNo, fallbackRow.GetProperty("employeeNo").GetString());

        // Only the unmatched pending punch is in the queue; matched pending logs are not.
        var queueBeforeProcess = await ReadJsonArrayAsync(adminClient,
            $"/HRM/UnmatchedPunches/List?deviceId={deviceId}&fromDate={punchDate}&toDate={punchDate}");
        var queueUnmatchedRow = Assert.Single(queueBeforeProcess);
        Assert.Equal(unknownLogId, queueUnmatchedRow.GetProperty("id").GetGuid());
        Assert.Equal("Unmatched", queueUnmatchedRow.GetProperty("queueReason").GetString());
        Assert.Equal("Pending", queueUnmatchedRow.GetProperty("processStatus").GetString());
        Assert.Equal(unknownBiometric, queueUnmatchedRow.GetProperty("biometricId").GetString());
        Assert.Equal(deviceName, queueUnmatchedRow.GetProperty("deviceName").GetString());

        // Standard processing converts matched logs into punches and attendance.
        var deviceLogToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/AttendanceDeviceLogs");
        var process = await adminClient.PostAsync("/HRM/AttendanceDeviceLogs/Process",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = punchDate,
                ["ToDate"] = punchDate,
                ["DeviceId"] = deviceId.ToString(),
                ["__RequestVerificationToken"] = deviceLogToken
            }));
        Assert.Equal(HttpStatusCode.OK, process.StatusCode);
        var processJson = await ReadJsonAsync(process);
        Assert.True(processJson.GetProperty("success").GetBoolean());
        var processData = processJson.GetProperty("data");
        Assert.Equal(4, processData.GetProperty("totalLogs").GetInt32());
        Assert.Equal(3, processData.GetProperty("processed").GetInt32());
        Assert.Equal(1, processData.GetProperty("failed").GetInt32());
        Assert.Equal(0, processData.GetProperty("skipped").GetInt32());

        var queueAfterFailure = await ReadJsonArrayAsync(adminClient,
            $"/HRM/UnmatchedPunches/List?deviceId={deviceId}&fromDate={punchDate}&toDate={punchDate}");
        var failedQueueRow = Assert.Single(queueAfterFailure);
        Assert.Equal(unknownLogId, failedQueueRow.GetProperty("id").GetGuid());
        Assert.Equal("Failed", failedQueueRow.GetProperty("queueReason").GetString());
        Assert.Equal("Failed", failedQueueRow.GetProperty("processStatus").GetString());
        Assert.Contains("matched", failedQueueRow.GetProperty("errorMessage").GetString());

        var dailyBeforeAssign = await ReadJsonArrayAsync(adminClient,
            $"/HRM/DailyAttendance/List?fromDate={punchDate}&toDate={punchDate}&employeeId={employeeId}");
        var recordBeforeAssign = Assert.Single(dailyBeforeAssign);
        Assert.Equal(employeeNo, recordBeforeAssign.GetProperty("employeeNo").GetString());
        Assert.Equal("Present", recordBeforeAssign.GetProperty("status").GetString());
        Assert.Equal("DeviceLog", recordBeforeAssign.GetProperty("source").GetString());

        // Assign the failed punch, save the unknown biometric ID as a mapping, and reprocess it.
        var assignToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/UnmatchedPunches");
        var assign = await adminClient.PostAsync($"/HRM/UnmatchedPunches/Assign/{unknownLogId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["SaveBiometricMapping"] = "true",
                ["__RequestVerificationToken"] = assignToken
            }));
        Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        var assignJson = await ReadJsonAsync(assign);
        Assert.True(assignJson.GetProperty("success").GetBoolean());
        var assignData = assignJson.GetProperty("data");
        Assert.Equal(unknownLogId, assignData.GetProperty("logId").GetGuid());
        Assert.Equal(employeeId, assignData.GetProperty("employeeId").GetGuid());
        Assert.Equal(employeeNo, assignData.GetProperty("employeeNo").GetString());
        Assert.Equal("Processed", assignData.GetProperty("processStatus").GetString());
        Assert.True(assignData.GetProperty("processed").GetBoolean());
        Assert.True(assignData.GetProperty("mappingSaved").GetBoolean());
        Assert.Contains("processed", assignData.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);

        Assert.Empty(await ReadJsonArrayAsync(adminClient,
            $"/HRM/UnmatchedPunches/List?deviceId={deviceId}&fromDate={punchDate}&toDate={punchDate}"));

        var savedMappings = await ReadJsonArrayAsync(adminClient,
            $"/HRM/EmployeeBiometricMapping/List?search={Uri.EscapeDataString(unknownBiometric)}");
        var savedMapping = Assert.Single(savedMappings);
        Assert.Equal(employeeId, savedMapping.GetProperty("employeeId").GetGuid());
        Assert.Equal(unknownBiometric, savedMapping.GetProperty("biometricId").GetString());
        Assert.Equal("Saved from unmatched punch queue.", savedMapping.GetProperty("remarks").GetString());

        var logsAfterAssign = await ReadJsonArrayAsync(adminClient,
            $"/HRM/AttendanceDeviceLogs/List?deviceId={deviceId}&fromDate={punchDate}&toDate={punchDate}");
        Assert.Equal(4, logsAfterAssign.Count);
        Assert.All(logsAfterAssign, row =>
        {
            Assert.Equal("Processed", row.GetProperty("processStatus").GetString());
            Assert.True(row.GetProperty("isProcessed").GetBoolean());
        });

        // A single punch endpoint call next day matches the queue-saved mapping, and retries dedupe.
        var singlePayload = new
        {
            biometricId = unknownBiometric,
            punchTime = nextDate + "T09:00:00Z",
            punchType = "CheckIn",
            remarks = "Single punch from saved mapping"
        };
        var single = await deviceClient.SendAsync(DeviceJsonPost(
            "/api/attendance/device/punch", connectionCode, singlePayload));
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
        var singleJson = await ReadJsonAsync(single);
        Assert.True(singleJson.GetProperty("success").GetBoolean());
        Assert.Equal(1, singleJson.GetProperty("received").GetInt32());
        Assert.Equal(1, singleJson.GetProperty("accepted").GetInt32());
        Assert.Equal(0, singleJson.GetProperty("duplicates").GetInt32());
        Assert.Equal(0, singleJson.GetProperty("invalid").GetInt32());
        Assert.Equal(1, singleJson.GetProperty("matched").GetInt32());
        Assert.Equal(0, singleJson.GetProperty("unmatched").GetInt32());

        var duplicateSingle = await deviceClient.SendAsync(DeviceJsonPost(
            "/api/attendance/device/punch", connectionCode, singlePayload));
        Assert.Equal(HttpStatusCode.OK, duplicateSingle.StatusCode);
        var duplicateSingleJson = await ReadJsonAsync(duplicateSingle);
        Assert.Equal(0, duplicateSingleJson.GetProperty("accepted").GetInt32());
        Assert.Equal(1, duplicateSingleJson.GetProperty("duplicates").GetInt32());
        Assert.Equal(0, duplicateSingleJson.GetProperty("matched").GetInt32());

        var processNext = await adminClient.PostAsync("/HRM/AttendanceDeviceLogs/Process",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = nextDate,
                ["ToDate"] = nextDate,
                ["DeviceId"] = deviceId.ToString(),
                ["__RequestVerificationToken"] = deviceLogToken
            }));
        Assert.Equal(HttpStatusCode.OK, processNext.StatusCode);
        var processNextJson = await ReadJsonAsync(processNext);
        var processNextData = processNextJson.GetProperty("data");
        Assert.Equal(1, processNextData.GetProperty("totalLogs").GetInt32());
        Assert.Equal(1, processNextData.GetProperty("processed").GetInt32());
        Assert.Equal(0, processNextData.GetProperty("failed").GetInt32());

        var dailyNext = await ReadJsonArrayAsync(adminClient,
            $"/HRM/DailyAttendance/List?fromDate={nextDate}&toDate={nextDate}&employeeId={employeeId}");
        var nextRecord = Assert.Single(dailyNext);
        // Only the check-in arrived for this date; the attendance engine marks it missing check-out.
        Assert.Equal("MissingCheckOut", nextRecord.GetProperty("status").GetString());
        Assert.Equal("DeviceLog", nextRecord.GetProperty("source").GetString());

        // Sync overview: online, queue counts cleared, totals aggregated consistently.
        var overviewAfter = await ReadJsonAsync(await adminClient.GetAsync("/HRM/DeviceSyncStatus/Overview"));
        var rowAfter = FindDeviceRow(overviewAfter, deviceId);
        Assert.True(rowAfter.GetProperty("isActive").GetBoolean());
        Assert.True(rowAfter.GetProperty("isOnline").GetBoolean());
        Assert.Equal("Online", rowAfter.GetProperty("connectionState").GetString());
        Assert.True(rowAfter.GetProperty("hasConnectionCode").GetBoolean());
        Assert.Equal(connectionPrefix, rowAfter.GetProperty("connectionCodePrefix").GetString());
        Assert.Equal(5, rowAfter.GetProperty("totalLogs").GetInt32());
        Assert.Equal(0, rowAfter.GetProperty("pendingLogs").GetInt32());
        Assert.Equal(0, rowAfter.GetProperty("failedLogs").GetInt32());
        Assert.Equal(5, rowAfter.GetProperty("processedLogs").GetInt32());
        Assert.Equal(0, rowAfter.GetProperty("skippedLogs").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, rowAfter.GetProperty("lastSeenAtUtc").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, rowAfter.GetProperty("lastDataReceivedAtUtc").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, rowAfter.GetProperty("lastPunchAtUtc").ValueKind);

        var overviewRows = overviewAfter.GetProperty("devices").EnumerateArray().ToList();
        Assert.Equal(overviewRows.Count, overviewAfter.GetProperty("totalDevices").GetInt32());
        Assert.Equal(
            overviewRows.Count(x => x.GetProperty("isActive").GetBoolean()),
            overviewAfter.GetProperty("activeDevices").GetInt32());
        Assert.Equal(
            overviewRows.Count(x => x.GetProperty("isOnline").GetBoolean()),
            overviewAfter.GetProperty("onlineDevices").GetInt32());
        Assert.Equal(
            overviewRows.Count(x => x.GetProperty("isActive").GetBoolean() &&
                                     !x.GetProperty("isOnline").GetBoolean()),
            overviewAfter.GetProperty("offlineDevices").GetInt32());
        Assert.Equal(
            overviewRows.Count(x => x.GetProperty("isActive").GetBoolean() &&
                                     !x.GetProperty("isOnline").GetBoolean() &&
                                     x.GetProperty("lastSeenAtUtc").ValueKind == JsonValueKind.Null &&
                                     x.GetProperty("lastDataReceivedAtUtc").ValueKind == JsonValueKind.Null),
            overviewAfter.GetProperty("neverConnectedDevices").GetInt32());
        Assert.Equal(
            overviewRows.Sum(x => x.GetProperty("pendingLogs").GetInt32()),
            overviewAfter.GetProperty("pendingPunches").GetInt32());
        Assert.Equal(
            overviewRows.Sum(x => x.GetProperty("failedLogs").GetInt32()),
            overviewAfter.GetProperty("failedPunches").GetInt32());

        // Inactive devices are rejected with 403 and appear as Inactive.
        var deactivate = await adminClient.PostAsync($"/HRM/AttendanceDeviceSetup/Update/{deviceId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = deviceName,
                ["Code"] = deviceCode,
                ["DeviceType"] = "Biometric",
                ["SerialNumber"] = serial,
                ["Location"] = "Main Gate",
                ["Description"] = "Biometric ingress test device",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = deviceToken
            }));
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var overviewInactive = await ReadJsonAsync(await adminClient.GetAsync("/HRM/DeviceSyncStatus/Overview"));
        var rowInactive = FindDeviceRow(overviewInactive, deviceId);
        Assert.False(rowInactive.GetProperty("isActive").GetBoolean());
        Assert.False(rowInactive.GetProperty("isOnline").GetBoolean());
        Assert.Equal("Inactive", rowInactive.GetProperty("connectionState").GetString());

        var inactiveHeartbeat = await deviceClient.SendAsync(HeartbeatPost(connectionCode));
        Assert.Equal(HttpStatusCode.Forbidden, inactiveHeartbeat.StatusCode);
        var inactiveHeartbeatJson = await ReadJsonAsync(inactiveHeartbeat);
        Assert.Equal("Disabled", inactiveHeartbeatJson.GetProperty("status").GetString());
        Assert.Contains("inactive", inactiveHeartbeatJson.GetProperty("message").GetString(),
            StringComparison.OrdinalIgnoreCase);

        // Revoking clears the stored hash and invalidates the old code immediately.
        var revoke = await adminClient.PostAsync("/HRM/DeviceConnectionCodes/Revoke",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["deviceId"] = deviceId.ToString(),
                ["__RequestVerificationToken"] = connectionToken
            }));
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);
        var revokedRows = await ReadJsonArrayAsync(adminClient, "/HRM/DeviceConnectionCodes/List");
        var revokedRow = Assert.Single(revokedRows, x => x.GetProperty("deviceId").GetGuid() == deviceId);
        Assert.False(revokedRow.GetProperty("hasConnectionCode").GetBoolean());
        Assert.Equal(JsonValueKind.Null, revokedRow.GetProperty("connectionCodePrefix").ValueKind);

        var revokedHeartbeat = await deviceClient.SendAsync(HeartbeatPost(connectionCode));
        Assert.Equal(HttpStatusCode.Unauthorized, revokedHeartbeat.StatusCode);
        var revokedHeartbeatJson = await ReadJsonAsync(revokedHeartbeat);
        Assert.False(revokedHeartbeatJson.GetProperty("success").GetBoolean());
        Assert.Equal("Unauthorized", revokedHeartbeatJson.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Attendance_machine_pages_and_device_api_are_tenant_isolated_and_read_only_for_standard_user()
    {
        using var acmeAdmin = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeLoginToken = await GetAntiforgeryTokenAsync(acmeAdmin, "/Account/Login");
        await PostLoginAsync(acmeAdmin, acmeLoginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        using var globexAdmin = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLoginToken = await GetAntiforgeryTokenAsync(globexAdmin, "/Account/Login");
        await PostLoginAsync(globexAdmin, globexLoginToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var sharedBiometric = $"SHARED-{tag}";
        const string isolationDate = "2033-08-15";

        async Task<(Guid Id, string EmployeeNo)> CreateEmployeeAsync(
            HttpClient client,
            string employeeNo,
            string emailDomain,
            string firstName,
            string lastName)
        {
            var token = await GetAntiforgeryTokenAsync(client, "/HRM/EmployeeEntry");
            var response = await client.PostAsync("/HRM/EmployeeInformation/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["EmployeeNo"] = employeeNo,
                    ["FirstName"] = firstName,
                    ["LastName"] = lastName,
                    ["Email"] = $"employee.{tag.ToLowerInvariant()}.{firstName.ToLowerInvariant()}@{emailDomain}",
                    ["JoinedOn"] = "2025-01-01",
                    ["EmploymentStatus"] = "Active",
                    ["IsActive"] = "true",
                    ["__RequestVerificationToken"] = token
                }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return (json.RootElement.GetProperty("data").GetProperty("id").GetGuid(), employeeNo);
        }

        async Task<Guid> CreateDeviceAsync(HttpClient client, string name, string code, string serial)
        {
            var token = await GetAntiforgeryTokenAsync(client, "/HRM/AttendanceDeviceSetup");
            var response = await client.PostAsync("/HRM/AttendanceDeviceSetup/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Name"] = name,
                    ["Code"] = code,
                    ["DeviceType"] = "Biometric",
                    ["SerialNumber"] = serial,
                    ["Location"] = name,
                    ["IsActive"] = "true",
                    ["__RequestVerificationToken"] = token
                }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        async Task<Guid> CreateMappingAsync(HttpClient client, Guid employeeId, string biometricId)
        {
            var token = await GetAntiforgeryTokenAsync(client, "/HRM/EmployeeBiometricMapping");
            var response = await client.PostAsync("/HRM/EmployeeBiometricMapping/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["EmployeeId"] = employeeId.ToString(),
                    ["BiometricId"] = biometricId,
                    ["Remarks"] = "Tenant isolation mapping",
                    ["__RequestVerificationToken"] = token
                }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        async Task<string> GenerateCodeAsync(HttpClient client, Guid deviceId)
        {
            var token = await GetAntiforgeryTokenAsync(client, "/HRM/DeviceConnectionCodes");
            var response = await client.PostAsync("/HRM/DeviceConnectionCodes/Generate",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["deviceId"] = deviceId.ToString(),
                    ["__RequestVerificationToken"] = token
                }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return json.RootElement.GetProperty("data").GetProperty("connectionCode").GetString()!;
        }

        var acmeEmployeeNo = $"BMA-{tag}";
        var acmeEmployeeId = (await CreateEmployeeAsync(
            acmeAdmin, acmeEmployeeNo, "acme.example", "Acme", $"Machine {tag}")).Id;
        var acmeDeviceName = $"Acme Gate {tag}";
        var acmeDeviceId = await CreateDeviceAsync(
            acmeAdmin, acmeDeviceName, $"AG{tag}", $"SN-AG-{tag}");
        var acmeMappingId = await CreateMappingAsync(acmeAdmin, acmeEmployeeId, sharedBiometric);
        var acmeCode = await GenerateCodeAsync(acmeAdmin, acmeDeviceId);

        var globexEmployeeNo = $"BMG-{tag}";
        var globexEmployeeId = (await CreateEmployeeAsync(
            globexAdmin, globexEmployeeNo, "globex.example", "Globex", $"Machine {tag}")).Id;
        var globexDeviceName = $"Globex Gate {tag}";
        var globexDeviceId = await CreateDeviceAsync(
            globexAdmin, globexDeviceName, $"GG{tag}", $"SN-GG-{tag}");
        var globexMappingId = await CreateMappingAsync(globexAdmin, globexEmployeeId, sharedBiometric);
        var globexCode = await GenerateCodeAsync(globexAdmin, globexDeviceId);

        // Lists stay tenant scoped even though both tenants use the same biometric ID.
        var acmeMappings = await ReadJsonArrayAsync(acmeAdmin, "/HRM/EmployeeBiometricMapping/List");
        var acmeMappingRow = Assert.Single(acmeMappings, x => x.GetProperty("id").GetGuid() == acmeMappingId);
        Assert.Equal(acmeEmployeeId, acmeMappingRow.GetProperty("employeeId").GetGuid());
        Assert.Equal(acmeEmployeeNo, acmeMappingRow.GetProperty("employeeNo").GetString());
        Assert.DoesNotContain(acmeMappings, x => x.GetProperty("id").GetGuid() == globexMappingId);

        var globexMappings = await ReadJsonArrayAsync(globexAdmin, "/HRM/EmployeeBiometricMapping/List");
        var globexMappingRow = Assert.Single(globexMappings, x => x.GetProperty("id").GetGuid() == globexMappingId);
        Assert.Equal(globexEmployeeId, globexMappingRow.GetProperty("employeeId").GetGuid());
        Assert.Equal(globexEmployeeNo, globexMappingRow.GetProperty("employeeNo").GetString());
        Assert.Equal(sharedBiometric, globexMappingRow.GetProperty("biometricId").GetString());
        Assert.DoesNotContain(globexMappings, x => x.GetProperty("id").GetGuid() == acmeMappingId);

        var acmeConnections = await ReadJsonArrayAsync(acmeAdmin, "/HRM/DeviceConnectionCodes/List");
        Assert.Contains(acmeConnections, x => x.GetProperty("deviceId").GetGuid() == acmeDeviceId);
        Assert.DoesNotContain(acmeConnections, x => x.GetProperty("deviceId").GetGuid() == globexDeviceId);
        var globexConnections = await ReadJsonArrayAsync(globexAdmin, "/HRM/DeviceConnectionCodes/List");
        Assert.Contains(globexConnections, x => x.GetProperty("deviceId").GetGuid() == globexDeviceId);
        Assert.DoesNotContain(globexConnections, x => x.GetProperty("deviceId").GetGuid() == acmeDeviceId);

        // Cross-tenant device mutations are denied as not found.
        var globexConnectionToken = await GetAntiforgeryTokenAsync(globexAdmin, "/HRM/DeviceConnectionCodes");
        var crossGenerate = await globexAdmin.PostAsync("/HRM/DeviceConnectionCodes/Generate",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["deviceId"] = acmeDeviceId.ToString(),
                ["__RequestVerificationToken"] = globexConnectionToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, crossGenerate.StatusCode);
        Assert.Contains("was not found", await crossGenerate.Content.ReadAsStringAsync());
        var crossRevoke = await globexAdmin.PostAsync("/HRM/DeviceConnectionCodes/Revoke",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["deviceId"] = acmeDeviceId.ToString(),
                ["__RequestVerificationToken"] = globexConnectionToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, crossRevoke.StatusCode);
        Assert.Contains("was not found", await crossRevoke.Content.ReadAsStringAsync());

        using var deviceClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        using (var crossBatchRequest = new HttpRequestMessage(
                   HttpMethod.Post, "/api/attendance/device/punches"))
        {
            crossBatchRequest.Headers.Add("X-Device-Code", globexCode);
            crossBatchRequest.Content = new StringContent(
                JsonSerializer.Serialize(new
                {
                    punches = new object[]
                    {
                        new
                        {
                            biometricId = sharedBiometric,
                            punchTime = isolationDate + "T09:00:00Z",
                            punchType = "CheckIn"
                        },
                        new
                        {
                            employeeNo = acmeEmployeeNo,
                            punchTime = isolationDate + "T09:05:00Z",
                            punchType = "CheckIn"
                        }
                    }
                }),
                Encoding.UTF8,
                "application/json");
            var crossBatch = await deviceClient.SendAsync(crossBatchRequest);
            Assert.Equal(HttpStatusCode.OK, crossBatch.StatusCode);
            using var crossBatchJson = JsonDocument.Parse(await crossBatch.Content.ReadAsStringAsync());
            var root = crossBatchJson.RootElement;
            Assert.True(root.GetProperty("success").GetBoolean());
            Assert.Equal(2, root.GetProperty("accepted").GetInt32());
            Assert.Equal(1, root.GetProperty("matched").GetInt32());
            Assert.Equal(1, root.GetProperty("unmatched").GetInt32());
            Assert.Equal(0, root.GetProperty("duplicates").GetInt32());
            Assert.Equal(0, root.GetProperty("invalid").GetInt32());
        }

        // Globex's code resolves Globex's mapping and employee numbers, never Acme's.
        var globexLogs = await ReadJsonArrayAsync(globexAdmin,
            $"/HRM/AttendanceDeviceLogs/List?deviceId={globexDeviceId}&fromDate={isolationDate}&toDate={isolationDate}");
        Assert.Equal(2, globexLogs.Count);
        var globexMatchedLog = Assert.Single(globexLogs, x =>
            x.GetProperty("biometricId").GetString() == sharedBiometric);
        Assert.Equal(globexEmployeeId, globexMatchedLog.GetProperty("employeeId").GetGuid());
        Assert.Equal(globexEmployeeNo, globexMatchedLog.GetProperty("employeeNo").GetString());
        Assert.NotEqual(acmeEmployeeId, globexMatchedLog.GetProperty("employeeId").GetGuid());
        var globexUnmatchedLog = Assert.Single(globexLogs, x =>
            x.GetProperty("biometricId").ValueKind == JsonValueKind.Null);
        Assert.Equal(acmeEmployeeNo, globexUnmatchedLog.GetProperty("employeeNo").GetString());
        Assert.Equal(JsonValueKind.Null, globexUnmatchedLog.GetProperty("employeeId").ValueKind);

        Assert.Empty(await ReadJsonArrayAsync(acmeAdmin,
            $"/HRM/AttendanceDeviceLogs/List?fromDate={isolationDate}&toDate={isolationDate}"));
        Assert.Empty(await ReadJsonArrayAsync(acmeAdmin,
            $"/HRM/AttendanceDeviceLogs/List?deviceId={globexDeviceId}&fromDate={isolationDate}&toDate={isolationDate}"));

        var globexQueue = await ReadJsonArrayAsync(globexAdmin,
            $"/HRM/UnmatchedPunches/List?deviceId={globexDeviceId}&fromDate={isolationDate}&toDate={isolationDate}");
        var globexQueueRow = Assert.Single(globexQueue);
        Assert.Equal(acmeEmployeeNo, globexQueueRow.GetProperty("employeeNo").GetString());
        Assert.Equal("Unmatched", globexQueueRow.GetProperty("queueReason").GetString());
        Assert.Equal(globexDeviceName, globexQueueRow.GetProperty("deviceName").GetString());
        Assert.Empty(await ReadJsonArrayAsync(acmeAdmin,
            $"/HRM/UnmatchedPunches/List?fromDate={isolationDate}&toDate={isolationDate}"));

        var acmeOverviewResponse = await acmeAdmin.GetAsync("/HRM/DeviceSyncStatus/Overview");
        Assert.Equal(HttpStatusCode.OK, acmeOverviewResponse.StatusCode);
        JsonElement acmeOverview;
        using (var doc = JsonDocument.Parse(await acmeOverviewResponse.Content.ReadAsStringAsync()))
        {
            acmeOverview = doc.RootElement.Clone();
        }

        var acmeOverviewIds = acmeOverview.GetProperty("devices").EnumerateArray()
            .Select(x => x.GetProperty("deviceId").GetGuid()).ToList();
        Assert.Contains(acmeDeviceId, acmeOverviewIds);
        Assert.DoesNotContain(globexDeviceId, acmeOverviewIds);

        var globexOverviewResponse = await globexAdmin.GetAsync("/HRM/DeviceSyncStatus/Overview");
        Assert.Equal(HttpStatusCode.OK, globexOverviewResponse.StatusCode);
        JsonElement globexOverview;
        using (var doc = JsonDocument.Parse(await globexOverviewResponse.Content.ReadAsStringAsync()))
        {
            globexOverview = doc.RootElement.Clone();
        }

        var globexOverviewIds = globexOverview.GetProperty("devices").EnumerateArray()
            .Select(x => x.GetProperty("deviceId").GetGuid()).ToList();
        Assert.Contains(globexDeviceId, globexOverviewIds);
        Assert.DoesNotContain(acmeDeviceId, globexOverviewIds);
        var globexDeviceRow = globexOverview.GetProperty("devices").EnumerateArray()
            .Single(x => x.GetProperty("deviceId").GetGuid() == globexDeviceId);
        Assert.True(globexDeviceRow.GetProperty("isOnline").GetBoolean());
        Assert.Equal("Online", globexDeviceRow.GetProperty("connectionState").GetString());
        Assert.Equal(2, globexDeviceRow.GetProperty("totalLogs").GetInt32());
        Assert.Equal(2, globexDeviceRow.GetProperty("pendingLogs").GetInt32());

        // Standard user can read all four pages and endpoints but cannot mutate.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var mappingPage = await userClient.GetAsync("/HRM/EmployeeBiometricMapping");
        Assert.Equal(HttpStatusCode.OK, mappingPage.StatusCode);
        var mappingHtml = await mappingPage.Content.ReadAsStringAsync();
        Assert.Contains("EmployeeBiometricMappingGrid", mappingHtml);
        Assert.Contains("data-can-create=\"false\"", mappingHtml);
        Assert.Contains("data-can-update=\"false\"", mappingHtml);
        Assert.Contains("data-can-delete=\"false\"", mappingHtml);

        var queuePage = await userClient.GetAsync("/HRM/UnmatchedPunches");
        Assert.Equal(HttpStatusCode.OK, queuePage.StatusCode);
        var queueHtml = await queuePage.Content.ReadAsStringAsync();
        Assert.Contains("unmatchedPunchesPage", queueHtml);
        Assert.Contains("data-can-update=\"false\"", queueHtml);

        var codesPage = await userClient.GetAsync("/HRM/DeviceConnectionCodes");
        Assert.Equal(HttpStatusCode.OK, codesPage.StatusCode);
        var codesHtml = await codesPage.Content.ReadAsStringAsync();
        Assert.Contains("DeviceConnectionCodesGrid", codesHtml);
        Assert.Contains("data-can-update=\"false\"", codesHtml);

        var statusPage = await userClient.GetAsync("/HRM/DeviceSyncStatus");
        Assert.Equal(HttpStatusCode.OK, statusPage.StatusCode);
        Assert.Contains("deviceSyncStatusPage", await statusPage.Content.ReadAsStringAsync());

        var userMappings = await ReadJsonArrayAsync(userClient, "/HRM/EmployeeBiometricMapping/List");
        Assert.Contains(userMappings, x => x.GetProperty("id").GetGuid() == acmeMappingId);
        Assert.DoesNotContain(userMappings, x => x.GetProperty("id").GetGuid() == globexMappingId);
        var userConnections = await ReadJsonArrayAsync(userClient, "/HRM/DeviceConnectionCodes/List");
        Assert.Contains(userConnections, x => x.GetProperty("deviceId").GetGuid() == acmeDeviceId);
        Assert.DoesNotContain(userConnections, x => x.GetProperty("deviceId").GetGuid() == globexDeviceId);
        Assert.Equal(HttpStatusCode.OK,
            (await userClient.GetAsync($"/HRM/UnmatchedPunches/List?fromDate={isolationDate}&toDate={isolationDate}")).StatusCode);
        var userOverview = await userClient.GetAsync("/HRM/DeviceSyncStatus/Overview");
        Assert.Equal(HttpStatusCode.OK, userOverview.StatusCode);
        using (var overviewDoc = JsonDocument.Parse(await userOverview.Content.ReadAsStringAsync()))
        {
            var ids = overviewDoc.RootElement.GetProperty("devices").EnumerateArray()
                .Select(x => x.GetProperty("deviceId").GetGuid()).ToList();
            Assert.Contains(acmeDeviceId, ids);
            Assert.DoesNotContain(globexDeviceId, ids);
        }

        var userCodesToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/DeviceConnectionCodes");
        var forbiddenGenerate = await userClient.PostAsync("/HRM/DeviceConnectionCodes/Generate",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["deviceId"] = acmeDeviceId.ToString(),
                ["__RequestVerificationToken"] = userCodesToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenGenerate.StatusCode);
        Assert.Contains("AccessDenied", forbiddenGenerate.Headers.Location?.OriginalString ?? string.Empty);

        var userMappingToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/EmployeeBiometricMapping");
        var forbiddenMapping = await userClient.PostAsync("/HRM/EmployeeBiometricMapping/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = acmeEmployeeId.ToString(),
                ["BiometricId"] = $"RO-{tag}",
                ["__RequestVerificationToken"] = userMappingToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenMapping.StatusCode);
        Assert.Contains("AccessDenied", forbiddenMapping.Headers.Location?.OriginalString ?? string.Empty);

        var userQueueToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/UnmatchedPunches");
        var forbiddenAssign = await userClient.PostAsync(
            $"/HRM/UnmatchedPunches/Assign/{globexQueueRow.GetProperty("id").GetGuid()}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = acmeEmployeeId.ToString(),
                ["SaveBiometricMapping"] = "false",
                ["__RequestVerificationToken"] = userQueueToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenAssign.StatusCode);
        Assert.Contains("AccessDenied", forbiddenAssign.Headers.Location?.OriginalString ?? string.Empty);

        var forbiddenReprocess = await userClient.PostAsync("/HRM/UnmatchedPunches/Reprocess",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = isolationDate,
                ["ToDate"] = isolationDate,
                ["__RequestVerificationToken"] = userQueueToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenReprocess.StatusCode);
        Assert.Contains("AccessDenied", forbiddenReprocess.Headers.Location?.OriginalString ?? string.Empty);

        // Ensure the user could not use the code generation endpoint through the API either:
        // the valid Globex code still works, and the Acme code remains separate.
        Assert.StartsWith("dev_", acmeCode);
        Assert.StartsWith("dev_", globexCode);
        Assert.NotEqual(acmeCode, globexCode);
    }

    [Fact]
    public async Task Tenant_admin_can_run_overtime_request_approval_calculation_summary_and_adjustment_workflow()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var employeeNo = $"OT-{tag}";
        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = employeeNo,
                ["FirstName"] = "Overtime",
                ["LastName"] = $"Tester {tag}",
                ["Email"] = $"overtime.tester.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var employeeJson = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = employeeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // Policy: 30 minute minimum, 15 minute rounding, 1.5 multiplier, max 300 per day.
        var policyToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OvertimePolicy");
        var policyCreate = await adminClient.PostAsync("/HRM/OvertimePolicy/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Weekday Overtime {tag}",
                ["Code"] = $"OW{tag}",
                ["OvertimeType"] = "Weekday",
                ["MinimumMinutes"] = "30",
                ["RoundingMinutes"] = "15",
                ["RateMultiplier"] = "1.5",
                ["MaxMinutesPerDay"] = "300",
                ["RequireApproval"] = "true",
                ["IsDefault"] = "true",
                ["EffectiveFrom"] = "2020-01-01",
                ["Description"] = "Overtime workflow policy",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = policyToken
            }));
        Assert.Equal(HttpStatusCode.OK, policyCreate.StatusCode);

        // Request 1: 95 minutes on 2032-07-01 -> approved -> creates an overtime entry.
        var requestToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OvertimeRequest");
        var requestCreate = await adminClient.PostAsync("/HRM/OvertimeRequest/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["OvertimeDate"] = "2032-07-01",
                ["OvertimeType"] = "Weekday",
                ["RequestedMinutes"] = "95",
                ["Reason"] = "Month-end closing",
                ["__RequestVerificationToken"] = requestToken
            }));
        Assert.Equal(HttpStatusCode.OK, requestCreate.StatusCode);
        Guid requestId;
        using (var requestJson = JsonDocument.Parse(await requestCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(requestJson.RootElement.GetProperty("success").GetBoolean());
            var data = requestJson.RootElement.GetProperty("data");
            requestId = data.GetProperty("id").GetGuid();
            Assert.Equal("Pending", data.GetProperty("status").GetString());
            Assert.Equal(95, data.GetProperty("requestedMinutes").GetInt32());
        }

        // Duplicate pending request for the same employee/date is rejected.
        var duplicateRequest = await adminClient.PostAsync("/HRM/OvertimeRequest/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["OvertimeDate"] = "2032-07-01",
                ["OvertimeType"] = "Weekday",
                ["RequestedMinutes"] = "30",
                ["Reason"] = "Duplicate",
                ["__RequestVerificationToken"] = requestToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicateRequest.StatusCode);

        var pendingList = await adminClient.GetStringAsync(
            $"/HRM/OvertimeRequest/List?status=Pending&employeeId={employeeId}");
        Assert.Contains(employeeNo, pendingList);
        Assert.Contains("Month-end closing", pendingList);

        // Approval creates the linked entry.
        var approvalToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OvertimeApproval");
        var approve = await adminClient.PostAsync($"/HRM/OvertimeApproval/Approve?id={requestId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Approved for payroll",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        var approvedList = await adminClient.GetStringAsync(
            $"/HRM/OvertimeApproval/List?status=Approved&employeeId={employeeId}");
        Assert.Contains("Approved", approvedList);
        Assert.Contains("Approved for payroll", approvedList);

        // Second request gets rejected and must not create an entry.
        var request2 = await adminClient.PostAsync("/HRM/OvertimeRequest/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["OvertimeDate"] = "2032-07-02",
                ["OvertimeType"] = "Holiday",
                ["RequestedMinutes"] = "120",
                ["Reason"] = "Holiday work",
                ["__RequestVerificationToken"] = requestToken
            }));
        Assert.Equal(HttpStatusCode.OK, request2.StatusCode);
        Guid request2Id;
        using (var request2Json = JsonDocument.Parse(await request2.Content.ReadAsStringAsync()))
        {
            request2Id = request2Json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var reject = await adminClient.PostAsync($"/HRM/OvertimeApproval/Reject?id={request2Id}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Not required",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);

        // Manual entry of 50 minutes on 2032-07-03.
        var entryToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OvertimeEntry");
        var entryCreate = await adminClient.PostAsync("/HRM/OvertimeEntry/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["OvertimeDate"] = "2032-07-03",
                ["OvertimeType"] = "Weekday",
                ["Minutes"] = "50",
                ["Remarks"] = "Stock take",
                ["__RequestVerificationToken"] = entryToken
            }));
        Assert.Equal(HttpStatusCode.OK, entryCreate.StatusCode);
        Guid manualEntryId;
        using (var entryJson = JsonDocument.Parse(await entryCreate.Content.ReadAsStringAsync()))
        {
            manualEntryId = entryJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var entriesList = await adminClient.GetStringAsync(
            $"/HRM/OvertimeEntry/List?fromDate=2032-07-01&toDate=2032-07-03&employeeId={employeeId}");
        Assert.Contains("\"source\":\"Request\"", entriesList);
        Assert.Contains("\"source\":\"Manual\"", entriesList);
        Assert.DoesNotContain("\"overtimeDate\":\"2032-07-02", entriesList);

        // Duplicate manual entry is rejected.
        var duplicateEntry = await adminClient.PostAsync("/HRM/OvertimeEntry/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["OvertimeDate"] = "2032-07-03",
                ["OvertimeType"] = "Weekday",
                ["Minutes"] = "20",
                ["__RequestVerificationToken"] = entryToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicateEntry.StatusCode);

        // Calculation: 95 -> 90, 50 -> 45, total payable 135 (2.25 h) out of 145 raw minutes.
        var calculationToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OvertimeCalculation");
        var calculate = await adminClient.PostAsync("/HRM/OvertimeCalculation/Calculate",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = "2032-07-01",
                ["ToDate"] = "2032-07-03",
                ["EmployeeId"] = employeeId.ToString(),
                ["__RequestVerificationToken"] = calculationToken
            }));
        Assert.Equal(HttpStatusCode.OK, calculate.StatusCode);
        using (var calcJson = JsonDocument.Parse(await calculate.Content.ReadAsStringAsync()))
        {
            Assert.True(calcJson.RootElement.GetProperty("success").GetBoolean());
            var data = calcJson.RootElement.GetProperty("data");
            Assert.Equal(2, data.GetProperty("entriesProcessed").GetInt32());
            Assert.Equal(2, data.GetProperty("entriesUpdated").GetInt32());
            Assert.Equal(145, data.GetProperty("totalMinutes").GetInt32());
            Assert.Equal(135, data.GetProperty("totalPayableMinutes").GetInt32());
            Assert.Equal(2.25m, data.GetProperty("totalPayableHours").GetDecimal());
        }

        using (var calcList = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/OvertimeCalculation/List?fromDate=2032-07-01&toDate=2032-07-03&employeeId={employeeId}")))
        {
            var rows = calcList.RootElement.EnumerateArray().ToList();
            Assert.Equal(2, rows.Count);
            Assert.All(rows, row => Assert.True(row.GetProperty("isCalculated").GetBoolean()));
            Assert.Contains(rows, row =>
                row.GetProperty("overtimeDate").GetString()!.StartsWith("2032-07-01") &&
                row.GetProperty("payableMinutes").GetInt32() == 90 &&
                row.GetProperty("rateMultiplier").GetDecimal() == 1.5m);
            Assert.Contains(rows, row =>
                row.GetProperty("overtimeDate").GetString()!.StartsWith("2032-07-03") &&
                row.GetProperty("payableMinutes").GetInt32() == 45);
        }

        // Summary before adjustment.
        using (var summaryJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/OvertimeSummary/List?fromDate=2032-07-01&toDate=2032-07-03&employeeId={employeeId}")))
        {
            var summary = Assert.Single(summaryJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(employeeNo, summary.GetProperty("employeeNo").GetString());
            Assert.Equal(2, summary.GetProperty("entryCount").GetInt32());
            Assert.Equal(145, summary.GetProperty("totalMinutes").GetInt32());
            Assert.Equal(0, summary.GetProperty("totalAdjustmentMinutes").GetInt32());
            Assert.Equal(135, summary.GetProperty("totalPayableMinutes").GetInt32());
            Assert.Equal(2.25m, summary.GetProperty("totalPayableHours").GetDecimal());
            Assert.Equal(0, summary.GetProperty("uncalculatedCount").GetInt32());
        }

        // Adjustment: -10 minutes on the manual entry resets its calculation state.
        var adjustmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/OvertimeAdjustment");
        var adjustmentEntries = await adminClient.GetStringAsync(
            $"/HRM/OvertimeAdjustment/Entries?fromDate=2032-07-01&toDate=2032-07-03&employeeId={employeeId}");
        Assert.Contains(manualEntryId.ToString(), adjustmentEntries);

        var adjustmentCreate = await adminClient.PostAsync("/HRM/OvertimeAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["OvertimeEntryId"] = manualEntryId.ToString(),
                ["AdjustmentMinutes"] = "-10",
                ["Reason"] = "Overstated duration",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, adjustmentCreate.StatusCode);
        Guid adjustmentId;
        using (var adjustmentJson = JsonDocument.Parse(await adjustmentCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(adjustmentJson.RootElement.GetProperty("success").GetBoolean());
            var data = adjustmentJson.RootElement.GetProperty("data");
            adjustmentId = data.GetProperty("id").GetGuid();
            Assert.Equal(-10, data.GetProperty("adjustmentMinutes").GetInt32());
            Assert.Equal(50, data.GetProperty("previousMinutes").GetInt32());
            Assert.Equal(40, data.GetProperty("newMinutes").GetInt32());
        }

        var adjustmentList = await adminClient.GetStringAsync(
            $"/HRM/OvertimeAdjustment/List?fromDate=2032-07-01&toDate=2032-07-03&employeeId={employeeId}");
        Assert.Contains("Overstated duration", adjustmentList);

        using (var summaryAfter = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/OvertimeSummary/List?fromDate=2032-07-01&toDate=2032-07-03&employeeId={employeeId}")))
        {
            var summary = Assert.Single(summaryAfter.RootElement.EnumerateArray().ToList());
            Assert.Equal(135, summary.GetProperty("totalMinutes").GetInt32());
            Assert.Equal(-10, summary.GetProperty("totalAdjustmentMinutes").GetInt32());
            Assert.Equal(90, summary.GetProperty("totalPayableMinutes").GetInt32());
            Assert.Equal(1, summary.GetProperty("uncalculatedCount").GetInt32());
        }

        // Zero adjustment is rejected.
        var invalidAdjustment = await adminClient.PostAsync("/HRM/OvertimeAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["OvertimeEntryId"] = manualEntryId.ToString(),
                ["AdjustmentMinutes"] = "0",
                ["Reason"] = "Nothing",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, invalidAdjustment.StatusCode);

        // Reversing the adjustment restores the entry to 50 minutes and recalculates cleanly.
        var reverse = await adminClient.PostAsync($"/HRM/OvertimeAdjustment/Delete/{adjustmentId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, reverse.StatusCode);
        Assert.DoesNotContain("Overstated duration", await adminClient.GetStringAsync(
            $"/HRM/OvertimeAdjustment/List?fromDate=2032-07-01&toDate=2032-07-03&employeeId={employeeId}"));

        var recalc = await adminClient.PostAsync("/HRM/OvertimeCalculation/Calculate",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FromDate"] = "2032-07-03",
                ["ToDate"] = "2032-07-03",
                ["EmployeeId"] = employeeId.ToString(),
                ["__RequestVerificationToken"] = calculationToken
            }));
        Assert.Equal(HttpStatusCode.OK, recalc.StatusCode);
        using (var calcAgain = JsonDocument.Parse(await recalc.Content.ReadAsStringAsync()))
        {
            var data = calcAgain.RootElement.GetProperty("data");
            Assert.Equal(1, data.GetProperty("entriesProcessed").GetInt32());
            Assert.Equal(45, data.GetProperty("totalPayableMinutes").GetInt32());
        }

        // Standard user can read overtime pages but cannot create requests.
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");
        Assert.Equal(HttpStatusCode.OK,
            (await userClient.GetAsync("/HRM/OvertimeSummary")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await userClient.GetAsync($"/HRM/OvertimeEntry/List?employeeId={employeeId}")).StatusCode);
        var userRequestToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/OvertimeRequest");
        var forbidden = await userClient.PostAsync("/HRM/OvertimeRequest/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["OvertimeDate"] = "2032-07-04",
                ["OvertimeType"] = "Weekday",
                ["RequestedMinutes"] = "30",
                ["Reason"] = "Not allowed",
                ["__RequestVerificationToken"] = userRequestToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Tenant_admin_can_run_leave_setup_application_approval_balance_adjustment_and_history_workflow()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var employeeNo = $"LV-{tag}";
        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = employeeNo,
                ["FirstName"] = "Leave",
                ["LastName"] = $"Tester {tag}",
                ["Email"] = $"leave.tester.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var employeeJson = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = employeeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // --- Leave Setup: type, policy, carry-forward/encashment rules ---
        var setupToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveSetup");
        var typeCreate = await adminClient.PostAsync("/HRM/LeaveSetup/CreateType",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Medical Leave {tag}",
                ["Code"] = $"ML{tag}",
                ["Description"] = "Medical leave requiring a supporting document",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "true",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = setupToken
            }));
        Assert.Equal(HttpStatusCode.OK, typeCreate.StatusCode);
        Guid leaveTypeId;
        using (var typeJson = JsonDocument.Parse(await typeCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(typeJson.RootElement.GetProperty("success").GetBoolean());
            var data = typeJson.RootElement.GetProperty("data");
            leaveTypeId = data.GetProperty("id").GetGuid();
            Assert.Equal($"ML{tag}", data.GetProperty("code").GetString());
            Assert.True(data.GetProperty("requiresDocument").GetBoolean());
        }

        var policyCreate = await adminClient.PostAsync("/HRM/LeaveSetup/CreatePolicy",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Medical Policy {tag}",
                ["Code"] = $"MP{tag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["EffectiveFrom"] = "2032-01-01",
                ["AnnualEntitlementDays"] = "10",
                ["MaxConsecutiveDays"] = "3",
                ["AllowsHalfDay"] = "true",
                ["RequiresDocument"] = "false",
                ["ApprovalLevels"] = "2",
                ["CarryForwardEnabled"] = "true",
                ["MaxCarryForwardDays"] = "5",
                ["CarryForwardExpiryMonths"] = "6",
                ["EncashmentEnabled"] = "true",
                ["MaxEncashmentDays"] = "4",
                ["MinimumBalanceAfterEncashment"] = "2",
                ["IsDefault"] = "true",
                ["IsActive"] = "true",
                ["Description"] = "Two-level medical leave policy",
                ["__RequestVerificationToken"] = setupToken
            }));
        Assert.Equal(HttpStatusCode.OK, policyCreate.StatusCode);
        Guid policyId;
        using (var policyJson = JsonDocument.Parse(await policyCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(policyJson.RootElement.GetProperty("success").GetBoolean());
            var data = policyJson.RootElement.GetProperty("data");
            policyId = data.GetProperty("id").GetGuid();
            Assert.Equal(2, data.GetProperty("approvalLevels").GetInt32());
            Assert.Equal(3, data.GetProperty("maxConsecutiveDays").GetInt32());
            Assert.True(data.GetProperty("carryForwardEnabled").GetBoolean());
            Assert.True(data.GetProperty("encashmentEnabled").GetBoolean());
        }

        Assert.Contains(leaveTypeId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveSetup/ListTypes"));
        var policiesJson = await adminClient.GetStringAsync("/HRM/LeaveSetup/ListPolicies");
        Assert.Contains(policyId.ToString(), policiesJson);
        var carryForwardJson = await adminClient.GetStringAsync("/HRM/LeaveSetup/ListCarryForwardRules");
        Assert.Contains(policyId.ToString(), carryForwardJson);
        Assert.Contains("\"carryForwardEnabled\":true", carryForwardJson);
        var encashmentJson = await adminClient.GetStringAsync("/HRM/LeaveSetup/ListEncashmentRules");
        Assert.Contains(policyId.ToString(), encashmentJson);
        Assert.Contains("\"encashmentEnabled\":true", encashmentJson);

        // --- Opening balance: create, update, duplicate guard, matrix cap ---
        var leaveYearToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveYearSelection");
        await EnsureLeaveYearAsync(adminClient, leaveYearToken, 2032, "Y-2032");
        await EnsureLeaveYearAsync(adminClient, leaveYearToken, 2033, "Y-2033");
        var leaveYearLookups = await adminClient.GetStringAsync("/HRM/LeaveOpeningBalance/Lookups");
        using (var lookupsJson = JsonDocument.Parse(leaveYearLookups))
        {
            var years = lookupsJson.RootElement.GetProperty("years").EnumerateArray()
                .Select(x => x.GetInt32()).ToList();
            Assert.Contains(2032, years);
            Assert.Contains(2033, years);
            Assert.DoesNotContain(years, y => y < 2000 || y > 2100);
            Assert.All(years, y => Assert.Contains(y, new[] { 2032, 2033, 2041, 2045, DateTime.UtcNow.Year }));
        }

        var openingToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveOpeningBalance");
        var openingCreate = await adminClient.PostAsync("/HRM/LeaveOpeningBalance/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2032",
                ["OpeningDays"] = "2",
                ["Remarks"] = "Opening carry",
                ["__RequestVerificationToken"] = openingToken
            }));
        Assert.Equal(HttpStatusCode.OK, openingCreate.StatusCode);
        Guid openingId;
        using (var openingJson = JsonDocument.Parse(await openingCreate.Content.ReadAsStringAsync()))
        {
            openingId = openingJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var openingUpdate = await adminClient.PostAsync($"/HRM/LeaveOpeningBalance/Update/{openingId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2032",
                ["OpeningDays"] = "3",
                ["Remarks"] = "Corrected opening carry",
                ["__RequestVerificationToken"] = openingToken
            }));
        Assert.Equal(HttpStatusCode.OK, openingUpdate.StatusCode);
        Assert.Contains("\"openingDays\":3", await adminClient.GetStringAsync(
            $"/HRM/LeaveOpeningBalance/List?leaveYear=2032&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));

        var duplicateOpening = await adminClient.PostAsync("/HRM/LeaveOpeningBalance/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2032",
                ["OpeningDays"] = "1",
                ["__RequestVerificationToken"] = openingToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicateOpening.StatusCode);

        var openingOverCap = await adminClient.PostAsync($"/HRM/LeaveOpeningBalance/Update/{openingId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2032",
                ["OpeningDays"] = "11",
                ["__RequestVerificationToken"] = openingToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, openingOverCap.StatusCode);

        // --- Opening balance matrix: employee x leave type columns, policy cap and batch save ---
        async Task<HttpResponseMessage> SaveMatrixAsync(
            int year,
            IEnumerable<(Guid EmployeeId, Guid LeaveTypeId, decimal OpeningDays)> cells)
        {
            var payload = JsonSerializer.Serialize(new
            {
                LeaveYear = year,
                Cells = cells.Select(cell => new
                {
                    cell.EmployeeId,
                    cell.LeaveTypeId,
                    cell.OpeningDays
                }).ToList()
            });
            using var request = new HttpRequestMessage(HttpMethod.Post, "/HRM/LeaveOpeningBalance/SaveMatrix");
            request.Headers.Add("RequestVerificationToken", openingToken);
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            return await adminClient.SendAsync(request);
        }

        using (var matrixJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveOpeningBalance/Matrix?leaveYear=2032&leaveTypeId={leaveTypeId}&employeeIds={employeeId}")))
        {
            var root = matrixJson.RootElement;
            Assert.Equal(2032, root.GetProperty("leaveYear").GetInt32());
            var column = Assert.Single(root.GetProperty("leaveTypes").EnumerateArray().ToList());
            Assert.Equal(leaveTypeId, column.GetProperty("leaveTypeId").GetGuid());
            var row = Assert.Single(root.GetProperty("employees").EnumerateArray().ToList());
            Assert.Equal(employeeId, row.GetProperty("employeeId").GetGuid());
            var cell = Assert.Single(row.GetProperty("cells").EnumerateArray().ToList());
            Assert.Equal(3m, cell.GetProperty("openingDays").GetDecimal());
            Assert.Equal(10m, cell.GetProperty("entitledDays").GetDecimal());
            Assert.True(cell.GetProperty("id").ValueKind != JsonValueKind.Null);
        }

        var matrixOverCap = await SaveMatrixAsync(
            2032,
            [(employeeId, leaveTypeId, 11m)]);
        Assert.Equal(HttpStatusCode.BadRequest, matrixOverCap.StatusCode);

        var matrixSave = await SaveMatrixAsync(
            2032,
            [(employeeId, leaveTypeId, 3m)]);
        Assert.Equal(HttpStatusCode.OK, matrixSave.StatusCode);
        Assert.Contains("\"openingDays\":3", await adminClient.GetStringAsync(
            $"/HRM/LeaveOpeningBalance/List?leaveYear=2032&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));

        var secondTypeCreate = await adminClient.PostAsync("/HRM/LeaveSetup/CreateType",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Matrix Leave {tag}",
                ["Code"] = $"MX{tag}",
                ["Description"] = "Second leave type for matrix creation",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = setupToken
            }));
        Assert.Equal(HttpStatusCode.OK, secondTypeCreate.StatusCode);
        Guid secondLeaveTypeId;
        using (var json = JsonDocument.Parse(await secondTypeCreate.Content.ReadAsStringAsync()))
        {
            secondLeaveTypeId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var secondPolicyCreate = await adminClient.PostAsync("/HRM/LeaveSetup/CreatePolicy",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Matrix Policy {tag}",
                ["Code"] = $"MXP{tag}",
                ["LeaveTypeId"] = secondLeaveTypeId.ToString(),
                ["EffectiveFrom"] = "2032-01-01",
                ["AnnualEntitlementDays"] = "5",
                ["MaxConsecutiveDays"] = "0",
                ["ApprovalLevels"] = "1",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = setupToken
            }));
        Assert.Equal(HttpStatusCode.OK, secondPolicyCreate.StatusCode);

        var matrixOverSecondCap = await SaveMatrixAsync(
            2032,
            [(employeeId, secondLeaveTypeId, 6m)]);
        Assert.Equal(HttpStatusCode.BadRequest, matrixOverSecondCap.StatusCode);

        var matrixCreate = await SaveMatrixAsync(
            2032,
            [(employeeId, secondLeaveTypeId, 5m)]);
        Assert.Equal(HttpStatusCode.OK, matrixCreate.StatusCode);
        using (var createdMatrix = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveOpeningBalance/Matrix?leaveYear=2032&leaveTypeId={secondLeaveTypeId}&employeeIds={employeeId}")))
        {
            var cell = Assert.Single(Assert.Single(
                createdMatrix.RootElement.GetProperty("employees").EnumerateArray().ToList())
                .GetProperty("cells").EnumerateArray().ToList());
            Assert.Equal(5m, cell.GetProperty("openingDays").GetDecimal());
            Assert.Equal(5m, cell.GetProperty("entitledDays").GetDecimal());
            Assert.True(cell.GetProperty("id").ValueKind != JsonValueKind.Null);
        }

        // --- Opening balance matrix: copy one leave year to the next ---
        async Task<HttpResponseMessage> CopyToNextYearAsync(object payload)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/HRM/LeaveOpeningBalance/CopyToNextYear");
            request.Headers.Add("RequestVerificationToken", openingToken);
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");
            return await adminClient.SendAsync(request);
        }

        var copyInvalidTarget = await CopyToNextYearAsync(new
        {
            SourceYear = 2032,
            TargetYear = 2034,
            EmployeeIds = new[] { employeeId }
        });
        Assert.Equal(HttpStatusCode.BadRequest, copyInvalidTarget.StatusCode);

        var copyToNextYear = await CopyToNextYearAsync(new
        {
            SourceYear = 2032,
            TargetYear = 2033,
            EmployeeIds = new[] { employeeId }
        });
        Assert.Equal(HttpStatusCode.OK, copyToNextYear.StatusCode);
        using (var copyJson = JsonDocument.Parse(await copyToNextYear.Content.ReadAsStringAsync()))
        {
            Assert.True(copyJson.RootElement.GetProperty("success").GetBoolean());
            var data = copyJson.RootElement.GetProperty("data");
            Assert.Equal(2032, data.GetProperty("sourceYear").GetInt32());
            Assert.Equal(2033, data.GetProperty("targetYear").GetInt32());
            Assert.Equal(2, data.GetProperty("sourceCount").GetInt32());
            Assert.Equal(2, data.GetProperty("copiedCount").GetInt32());
            Assert.Equal(2, data.GetProperty("createdCount").GetInt32());
            Assert.Equal(0, data.GetProperty("updatedCount").GetInt32());
        }

        using (var copiedMatrix = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveOpeningBalance/Matrix?leaveYear=2033&employeeIds={employeeId}")))
        {
            var rows = copiedMatrix.RootElement.GetProperty("employees").EnumerateArray().ToList();
            var row = Assert.Single(rows);
            Assert.Equal(2, row.GetProperty("cells").GetArrayLength());
            var copiedCells = row.GetProperty("cells").EnumerateArray().ToList();
            Assert.Contains(copiedCells, cell =>
                cell.GetProperty("leaveTypeId").GetGuid() == leaveTypeId &&
                cell.GetProperty("openingDays").GetDecimal() == 3m);
            Assert.Contains(copiedCells, cell =>
                cell.GetProperty("leaveTypeId").GetGuid() == secondLeaveTypeId &&
                cell.GetProperty("openingDays").GetDecimal() == 5m);
        }

        var copyAgain = await CopyToNextYearAsync(new
        {
            SourceYear = 2032,
            TargetYear = 2033,
            EmployeeIds = new[] { employeeId }
        });
        Assert.Equal(HttpStatusCode.OK, copyAgain.StatusCode);
        using (var copyAgainJson = JsonDocument.Parse(await copyAgain.Content.ReadAsStringAsync()))
        {
            var data = copyAgainJson.RootElement.GetProperty("data");
            Assert.Equal(0, data.GetProperty("copiedCount").GetInt32());
            Assert.Equal(2, data.GetProperty("skippedCount").GetInt32());
        }

        // --- Leave Application: document required, overlap and max consecutive guards ---
        var leaveToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApplication");

        static MultipartFormDataContent BuildLeaveForm(
            Guid employeeId,
            Guid leaveTypeId,
            string fromDate,
            string toDate,
            bool isHalfDay,
            string? halfDaySession,
            string reason,
            string token,
            string? fileName = null,
            string? fileText = null)
        {
            var form = new MultipartFormDataContent();
            form.Add(new StringContent(employeeId.ToString()), "EmployeeId");
            form.Add(new StringContent(leaveTypeId.ToString()), "LeaveTypeId");
            form.Add(new StringContent(fromDate), "FromDate");
            form.Add(new StringContent(toDate), "ToDate");
            form.Add(new StringContent(isHalfDay ? "true" : "false"), "IsHalfDay");
            if (!string.IsNullOrWhiteSpace(halfDaySession))
            {
                form.Add(new StringContent(halfDaySession), "HalfDaySession");
            }
            form.Add(new StringContent(reason), "Reason");
            form.Add(new StringContent(token), "__RequestVerificationToken");
            if (fileName is not null)
            {
                var fileContent = new ByteArrayContent(
                    System.Text.Encoding.UTF8.GetBytes(fileText ?? "supporting document"));
                fileContent.Headers.ContentType =
                    new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
                form.Add(fileContent, "supportingDocument", fileName);
            }

            return form;
        }

        var missingDocument = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-10", "2032-03-12", false, null,
                "Medical treatment", leaveToken));
        Assert.Equal(HttpStatusCode.BadRequest, missingDocument.StatusCode);
        Assert.Contains("supporting document", await missingDocument.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);

        var applicationCreate = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-10", "2032-03-12", false, null,
                "Medical treatment", leaveToken, "medical-note.txt", "Medical certificate for integration test"));
        Assert.Equal(HttpStatusCode.OK, applicationCreate.StatusCode);
        Guid applicationId;
        using (var applicationJson = JsonDocument.Parse(await applicationCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(applicationJson.RootElement.GetProperty("success").GetBoolean());
            var data = applicationJson.RootElement.GetProperty("data");
            applicationId = data.GetProperty("id").GetGuid();
            Assert.Equal("Pending", data.GetProperty("status").GetString());
            Assert.Equal(3m, data.GetProperty("totalDays").GetDecimal());
            Assert.Equal(2, data.GetProperty("requiredApprovalLevels").GetInt32());
            Assert.Equal(0, data.GetProperty("currentApprovalLevel").GetInt32());
            Assert.Equal("medical-note.txt", data.GetProperty("supportingDocumentName").GetString());
            Assert.Equal($"Medical Policy {tag}", data.GetProperty("leavePolicyName").GetString());
        }

        var download = await adminClient.GetAsync($"/HRM/LeaveApplication/DownloadDocument/{applicationId}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("Medical certificate for integration test", await download.Content.ReadAsStringAsync());
        Assert.Equal("medical-note.txt", download.Content.Headers.ContentDisposition?.FileName?.Trim('"'));

        var applicationList = await adminClient.GetStringAsync(
            $"/HRM/LeaveApplication/List?employeeId={employeeId}&status=Pending");
        Assert.Contains(employeeNo, applicationList);
        Assert.Contains("medical-note.txt", applicationList);
        Assert.Contains("\"status\":\"Pending\"", applicationList);

        var tooLong = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-15", "2032-03-18", false, null,
                "Too many consecutive days", leaveToken, "long.txt", "Long leave"));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Contains("at most 3", await tooLong.Content.ReadAsStringAsync());

        var overlap = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-11", "2032-03-11", false, null,
                "Overlapping leave", leaveToken, "overlap.txt", "Overlap"));
        Assert.Equal(HttpStatusCode.BadRequest, overlap.StatusCode);
        Assert.Contains("overlapping", await overlap.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);

        // Half-day application with session.
        var halfDayCreate = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-20", "2032-03-20", true, "SecondHalf",
                "Medical check-up", leaveToken, "half-day.txt", "Half day note"));
        Assert.Equal(HttpStatusCode.OK, halfDayCreate.StatusCode);
        Guid halfDayId;
        using (var halfDayJson = JsonDocument.Parse(await halfDayCreate.Content.ReadAsStringAsync()))
        {
            var data = halfDayJson.RootElement.GetProperty("data");
            halfDayId = data.GetProperty("id").GetGuid();
            Assert.True(data.GetProperty("isHalfDay").GetBoolean());
            Assert.Equal("SecondHalf", data.GetProperty("halfDaySession").GetString());
            Assert.Equal(0.5m, data.GetProperty("totalDays").GetDecimal());
        }

        // --- Leave Approval: two-level approval, rejection, processed guard ---
        var approvalToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApproval");
        var firstApprove = await adminClient.PostAsync($"/HRM/LeaveApproval/Approve?id={applicationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "First level approved",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.OK, firstApprove.StatusCode);
        using (var firstJson = JsonDocument.Parse(await firstApprove.Content.ReadAsStringAsync()))
        {
            var data = firstJson.RootElement.GetProperty("data");
            Assert.Equal("Pending", data.GetProperty("status").GetString());
            Assert.Equal(1, data.GetProperty("currentApprovalLevel").GetInt32());
            Assert.Equal(1, data.GetProperty("approvals").GetArrayLength());
            Assert.Equal("Approved", data.GetProperty("approvals")[0].GetProperty("decision").GetString());
        }

        var secondApprove = await adminClient.PostAsync($"/HRM/LeaveApproval/Approve?id={applicationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Second level approved",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.OK, secondApprove.StatusCode);
        using (var secondJson = JsonDocument.Parse(await secondApprove.Content.ReadAsStringAsync()))
        {
            var data = secondJson.RootElement.GetProperty("data");
            Assert.Equal("Approved", data.GetProperty("status").GetString());
            Assert.Equal(2, data.GetProperty("currentApprovalLevel").GetInt32());
            Assert.Equal(2, data.GetProperty("approvals").GetArrayLength());
            Assert.Equal("Approved", data.GetProperty("approvals")[1].GetProperty("decision").GetString());
            Assert.Equal("Second level approved", data.GetProperty("approverRemarks").GetString());
        }

        var approveAgain = await adminClient.PostAsync($"/HRM/LeaveApproval/Approve?id={applicationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Already processed",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, approveAgain.StatusCode);

        // --- Leave application balance preview uses opening balance and leave year ---
        using (var previewJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveApplication/BalancePreview?employeeId={employeeId}&leaveTypeId={leaveTypeId}&fromDate=2032-03-10")))
        {
            var preview = previewJson.RootElement;
            Assert.Equal(2032, preview.GetProperty("leaveYear").GetInt32());
            Assert.Equal(10m, preview.GetProperty("entitlementDays").GetDecimal());
            Assert.Equal(3m, preview.GetProperty("openingDays").GetDecimal());
            Assert.Equal(0m, preview.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(3m, preview.GetProperty("availedDays").GetDecimal());
            Assert.Equal(10m, preview.GetProperty("remainingDays").GetDecimal());
            Assert.Equal($"Medical Policy {tag}", preview.GetProperty("leavePolicyName").GetString());
        }

        var reject = await adminClient.PostAsync($"/HRM/LeaveApproval/Reject?id={halfDayId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Insufficient notice",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        using (var rejectJson = JsonDocument.Parse(await reject.Content.ReadAsStringAsync()))
        {
            var data = rejectJson.RootElement.GetProperty("data");
            Assert.Equal("Rejected", data.GetProperty("status").GetString());
            Assert.Equal(1, data.GetProperty("approvals").GetArrayLength());
            Assert.Equal("Rejected", data.GetProperty("approvals")[0].GetProperty("decision").GetString());
        }

        var approvalList = await adminClient.GetStringAsync(
            $"/HRM/LeaveApproval/List?employeeId={employeeId}");
        Assert.Contains("\"status\":\"Approved\"", approvalList);
        Assert.Contains("\"status\":\"Rejected\"", approvalList);
        Assert.Contains("First level approved", approvalList);
        Assert.Contains("Insufficient notice", approvalList);

        // --- Application update/delete/cancel lifecycle ---
        var editableCreate = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-27", "2032-03-27", false, null,
                "Editable leave", leaveToken, "editable.txt", "Editable note"));
        Assert.Equal(HttpStatusCode.OK, editableCreate.StatusCode);
        Guid editableId;
        using (var editableJson = JsonDocument.Parse(await editableCreate.Content.ReadAsStringAsync()))
        {
            editableId = editableJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var updateResponse = await adminClient.PostAsync($"/HRM/LeaveApplication/Update/{editableId}",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-28", "2032-03-28", false, null,
                "Edited leave reason", leaveToken));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var pendingList = await adminClient.GetStringAsync(
            $"/HRM/LeaveApplication/List?employeeId={employeeId}&status=Pending");
        Assert.Contains("Edited leave reason", pendingList);
        Assert.Contains("editable.txt", pendingList);

        var deleteResponse = await adminClient.PostAsync($"/HRM/LeaveApplication/Delete/{editableId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = leaveToken
            }));
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        Assert.DoesNotContain("Edited leave reason", await adminClient.GetStringAsync(
            $"/HRM/LeaveApplication/List?employeeId={employeeId}"));

        var cancellableCreate = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            BuildLeaveForm(employeeId, leaveTypeId, "2032-03-25", "2032-03-25", false, null,
                "Leave to cancel", leaveToken, "cancel.txt", "Cancel note"));
        Assert.Equal(HttpStatusCode.OK, cancellableCreate.StatusCode);
        Guid cancellableId;
        using (var cancellableJson = JsonDocument.Parse(await cancellableCreate.Content.ReadAsStringAsync()))
        {
            cancellableId = cancellableJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var cancelResponse = await adminClient.PostAsync($"/HRM/LeaveApplication/Cancel/{cancellableId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = leaveToken
            }));
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        var cancelledList = await adminClient.GetStringAsync(
            $"/HRM/LeaveApplication/List?employeeId={employeeId}&status=Cancelled");
        Assert.Contains(cancellableId.ToString(), cancelledList);
        Assert.Contains("Leave to cancel", cancelledList);

        var cancelAgain = await adminClient.PostAsync($"/HRM/LeaveApplication/Cancel/{cancellableId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = leaveToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, cancelAgain.StatusCode);

        // --- Leave Balance before adjustments: 10 entitlement + 3 opening - 3 approved = 10 ---
        using (var balanceJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveBalance/List?leaveYear=2032&employeeId={employeeId}&leaveTypeId={leaveTypeId}")))
        {
            var balance = Assert.Single(balanceJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(employeeNo, balance.GetProperty("employeeNo").GetString());
            Assert.Equal(2032, balance.GetProperty("leaveYear").GetInt32());
            Assert.Equal(13m, balance.GetProperty("allocatedDays").GetDecimal());
            Assert.Equal(3m, balance.GetProperty("availedDays").GetDecimal());
            Assert.Equal(0m, balance.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(10m, balance.GetProperty("remainingDays").GetDecimal());
        }

        // --- Leave Adjustment: add, deduct, insufficient guard, reversal ---
        var adjustmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveAdjustment");
        var creditCreate = await adminClient.PostAsync("/HRM/LeaveAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2032",
                ["AdjustmentDays"] = "1.5",
                ["Reason"] = "Manual correction credit",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, creditCreate.StatusCode);
        using (var creditJson = JsonDocument.Parse(await creditCreate.Content.ReadAsStringAsync()))
        {
            var data = creditJson.RootElement.GetProperty("data");
            Assert.Equal(1.5m, data.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(10m, data.GetProperty("previousBalance").GetDecimal());
            Assert.Equal(11.5m, data.GetProperty("newBalance").GetDecimal());
        }

        var debitCreate = await adminClient.PostAsync("/HRM/LeaveAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2032",
                ["AdjustmentDays"] = "-0.5",
                ["Reason"] = "Manual correction debit",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, debitCreate.StatusCode);
        Guid debitId;
        using (var debitJson = JsonDocument.Parse(await debitCreate.Content.ReadAsStringAsync()))
        {
            var data = debitJson.RootElement.GetProperty("data");
            debitId = data.GetProperty("id").GetGuid();
            Assert.Equal(-0.5m, data.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(11.5m, data.GetProperty("previousBalance").GetDecimal());
            Assert.Equal(11m, data.GetProperty("newBalance").GetDecimal());
        }

        var excessiveDebit = await adminClient.PostAsync("/HRM/LeaveAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2032",
                ["AdjustmentDays"] = "-100",
                ["Reason"] = "Excessive deduction",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, excessiveDebit.StatusCode);

        var adjustmentList = await adminClient.GetStringAsync(
            $"/HRM/LeaveAdjustment/List?leaveYear=2032&employeeId={employeeId}&leaveTypeId={leaveTypeId}");
        Assert.Contains("Manual correction credit", adjustmentList);
        Assert.Contains("Manual correction debit", adjustmentList);

        using (var afterAdjustJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveBalance/List?leaveYear=2032&employeeId={employeeId}&leaveTypeId={leaveTypeId}")))
        {
            var balance = Assert.Single(afterAdjustJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(13m, balance.GetProperty("allocatedDays").GetDecimal());
            Assert.Equal(3m, balance.GetProperty("availedDays").GetDecimal());
            Assert.Equal(1m, balance.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(11m, balance.GetProperty("remainingDays").GetDecimal());
        }

        var reverseDebit = await adminClient.PostAsync($"/HRM/LeaveAdjustment/Delete/{debitId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, reverseDebit.StatusCode);
        Assert.DoesNotContain("Manual correction debit", await adminClient.GetStringAsync(
            $"/HRM/LeaveAdjustment/List?leaveYear=2032&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));

        using (var restoredJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveBalance/List?leaveYear=2032&employeeId={employeeId}&leaveTypeId={leaveTypeId}")))
        {
            var balance = Assert.Single(restoredJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(1.5m, balance.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(11.5m, balance.GetProperty("remainingDays").GetDecimal());
        }

        // --- Leave History: all statuses and filtered records ---
        using (var historyJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveHistory/List?employeeId={employeeId}")))
        {
            var history = historyJson.RootElement.EnumerateArray().ToList();
            Assert.Contains(history, row =>
                row.GetProperty("id").GetGuid() == applicationId &&
                row.GetProperty("status").GetString() == "Approved" &&
                row.GetProperty("approvals").GetArrayLength() == 2);
            Assert.Contains(history, row =>
                row.GetProperty("id").GetGuid() == halfDayId &&
                row.GetProperty("status").GetString() == "Rejected");
            Assert.Contains(history, row =>
                row.GetProperty("id").GetGuid() == cancellableId &&
                row.GetProperty("status").GetString() == "Cancelled");
            Assert.DoesNotContain(history, row => row.GetProperty("id").GetGuid() == editableId);
        }

        using (var approvedHistory = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveHistory/List?employeeId={employeeId}&status=Approved")))
        {
            var history = approvedHistory.RootElement.EnumerateArray().ToList();
            var approvedRow = Assert.Single(history);
            Assert.Equal(applicationId, approvedRow.GetProperty("id").GetGuid());
            Assert.Equal("Approved", approvedRow.GetProperty("status").GetString());
        }

        // --- Standard user: all leave pages are readable but mutations are forbidden ---
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var leavePage in new[]
                 {
                     "/HRM/LeaveType",
                     "/HRM/LeavePolicy",
                     "/HRM/LeaveCarryForwardRule",
                     "/HRM/LeaveEncashmentRule",
                     "/HRM/LeaveOpeningBalance",
                     "/HRM/LeaveYearSelection",
                     "/HRM/LeaveApplication",
                     "/HRM/LeaveHalfDayFullDay",
                     "/HRM/LeaveReason",
                     "/HRM/LeaveSupportingDocument",
                     "/HRM/LeavePendingApplication",
                     "/HRM/LeaveApproveReject",
                     "/HRM/LeaveApprovalLevel",
                     "/HRM/LeaveBalanceAdjustment",
                     "/HRM/LeaveManualCorrection",
                     "/HRM/LeaveAdjustmentReason",
                     "/HRM/LeaveSetup",
                     "/HRM/LeaveApproval",
                     "/HRM/LeaveAdjustment",
                     "/HRM/LeaveBalance",
                     "/HRM/LeaveHistory"
                 })
        {
            Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync(leavePage)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync("/HRM/LeaveBalance/List?leaveYear=2032")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync(
            $"/HRM/LeaveHistory/List?employeeId={employeeId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync("/HRM/LeaveBalanceAdjustment/List")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync("/HRM/LeaveManualCorrection/List")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync("/HRM/LeaveAdjustmentReason/List")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync(
            $"/HRM/LeaveOpeningBalance/Matrix?leaveYear=2032&leaveTypeId={leaveTypeId}&employeeIds={employeeId}")).StatusCode);

        var userOpeningToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/LeaveOpeningBalance");
        using (var forbiddenMatrixRequest = new HttpRequestMessage(HttpMethod.Post, "/HRM/LeaveOpeningBalance/SaveMatrix"))
        {
            forbiddenMatrixRequest.Headers.Add("RequestVerificationToken", userOpeningToken);
            forbiddenMatrixRequest.Content = new StringContent(
                JsonSerializer.Serialize(new { LeaveYear = 2032, Cells = Array.Empty<object>() }),
                Encoding.UTF8,
                "application/json");
            var forbiddenMatrix = await userClient.SendAsync(forbiddenMatrixRequest);
            Assert.Equal(HttpStatusCode.Redirect, forbiddenMatrix.StatusCode);
            Assert.Contains("AccessDenied", forbiddenMatrix.Headers.Location?.OriginalString ?? string.Empty);
        }

        using (var forbiddenCopyRequest = new HttpRequestMessage(HttpMethod.Post, "/HRM/LeaveOpeningBalance/CopyToNextYear"))
        {
            forbiddenCopyRequest.Headers.Add("RequestVerificationToken", userOpeningToken);
            forbiddenCopyRequest.Content = new StringContent(
                JsonSerializer.Serialize(new { SourceYear = 2032, TargetYear = 2033 }),
                Encoding.UTF8,
                "application/json");
            var forbiddenCopy = await userClient.SendAsync(forbiddenCopyRequest);
            Assert.Equal(HttpStatusCode.Redirect, forbiddenCopy.StatusCode);
            Assert.Contains("AccessDenied", forbiddenCopy.Headers.Location?.OriginalString ?? string.Empty);
        }

        var userAdjustmentReasonToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/LeaveAdjustmentReason");
        var forbiddenAdjustmentReason = await userClient.PostAsync("/HRM/LeaveAdjustmentReason/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Forbidden Reason {tag}",
                ["Code"] = $"FR{tag}",
                ["AdjustmentType"] = "Both",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = userAdjustmentReasonToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenAdjustmentReason.StatusCode);
        Assert.Contains("AccessDenied", forbiddenAdjustmentReason.Headers.Location?.OriginalString ?? string.Empty);

        var userSetupToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/LeaveSetup");
        var forbiddenType = await userClient.PostAsync("/HRM/LeaveSetup/CreateType",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Forbidden Leave {tag}",
                ["Code"] = $"FL{tag}",
                ["__RequestVerificationToken"] = userSetupToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenType.StatusCode);
        Assert.Contains("AccessDenied", forbiddenType.Headers.Location?.OriginalString ?? string.Empty);

        var userLeaveToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/LeaveApplication");
        var forbiddenApplication = await userClient.PostAsync("/HRM/LeaveApplication/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["FromDate"] = "2032-04-01",
                ["ToDate"] = "2032-04-01",
                ["Reason"] = "Not allowed",
                ["__RequestVerificationToken"] = userLeaveToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbiddenApplication.StatusCode);
        Assert.Contains("AccessDenied", forbiddenApplication.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Tenant_admin_can_manage_standalone_leave_management_pages_and_approval_workflow()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        // Employee used across the standalone leave pages.
        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = $"SL-{tag}",
                ["FirstName"] = "Standalone",
                ["LastName"] = $"Leave {tag}",
                ["Email"] = $"standalone.leave.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var employeeJson = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = employeeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // --- Sub Menu 1: Leave Setup pages ---
        var typeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveType");
        var typeCreate = await adminClient.PostAsync("/HRM/LeaveType/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Standalone Leave {tag}",
                ["Code"] = $"SL{tag}",
                ["Description"] = "Leave type created from standalone page",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "true",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = typeToken
            }));
        Assert.Equal(HttpStatusCode.OK, typeCreate.StatusCode);
        Guid leaveTypeId;
        using (var json = JsonDocument.Parse(await typeCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            leaveTypeId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var typeUpdate = await adminClient.PostAsync($"/HRM/LeaveType/Update/{leaveTypeId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Standalone Leave {tag} Updated",
                ["Code"] = $"SL{tag}",
                ["Description"] = "Updated leave type",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = typeToken
            }));
        Assert.Equal(HttpStatusCode.OK, typeUpdate.StatusCode);
        var typeList = await adminClient.GetStringAsync("/HRM/LeaveType/List");
        Assert.Contains(leaveTypeId.ToString(), typeList);
        Assert.Contains("Updated", typeList);

        var policyToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeavePolicy");
        var policyCreate = await adminClient.PostAsync("/HRM/LeavePolicy/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Standalone Policy {tag}",
                ["Code"] = $"SP{tag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["EffectiveFrom"] = "2030-01-01",
                ["AnnualEntitlementDays"] = "15",
                ["MaxConsecutiveDays"] = "5",
                ["AllowsHalfDay"] = "true",
                ["RequiresDocument"] = "false",
                ["ApprovalLevels"] = "2",
                ["CarryForwardEnabled"] = "true",
                ["MaxCarryForwardDays"] = "4",
                ["CarryForwardExpiryMonths"] = "3",
                ["EncashmentEnabled"] = "true",
                ["MaxEncashmentDays"] = "2",
                ["MinimumBalanceAfterEncashment"] = "1",
                ["IsDefault"] = "false",
                ["IsActive"] = "true",
                ["Description"] = "Standalone two-level policy",
                ["__RequestVerificationToken"] = policyToken
            }));
        Assert.Equal(HttpStatusCode.OK, policyCreate.StatusCode);
        Guid policyId;
        using (var json = JsonDocument.Parse(await policyCreate.Content.ReadAsStringAsync()))
        {
            policyId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }
        Assert.Contains(leaveTypeId.ToString(), await adminClient.GetStringAsync("/HRM/LeavePolicy/Lookups"));
        Assert.Contains(policyId.ToString(), await adminClient.GetStringAsync("/HRM/LeavePolicy/List"));

        var carryToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveCarryForwardRule");
        var carryCreate = await adminClient.PostAsync("/HRM/LeaveCarryForwardRule/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Carry Rule {tag}",
                ["Code"] = $"CF{tag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["MaxCarryForwardDays"] = "4",
                ["ExpiryMonths"] = "3",
                ["IsActive"] = "true",
                ["Description"] = "Carry rule from standalone page",
                ["__RequestVerificationToken"] = carryToken
            }));
        Assert.Equal(HttpStatusCode.OK, carryCreate.StatusCode);
        using (var json = JsonDocument.Parse(await carryCreate.Content.ReadAsStringAsync()))
        {
            Assert.Contains(json.RootElement.GetProperty("data").GetProperty("id").GetGuid().ToString(),
                await adminClient.GetStringAsync("/HRM/LeaveCarryForwardRule/List"));
        }

        var encashToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveEncashmentRule");
        var encashCreate = await adminClient.PostAsync("/HRM/LeaveEncashmentRule/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Encash Rule {tag}",
                ["Code"] = $"EN{tag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["MaxEncashmentDays"] = "2",
                ["MinimumBalanceAfterEncashment"] = "1",
                ["IsActive"] = "true",
                ["Description"] = "Encashment rule from standalone page",
                ["__RequestVerificationToken"] = encashToken
            }));
        Assert.Equal(HttpStatusCode.OK, encashCreate.StatusCode);

        // Multi-level approval configuration.
        var levelToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApprovalLevel");
        var levelCreate = await adminClient.PostAsync("/HRM/LeaveApprovalLevel/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["LeavePolicyId"] = policyId.ToString(),
                ["LevelNumber"] = "1",
                ["ApproverRole"] = "HR Manager",
                ["IsMandatory"] = "true",
                ["IsActive"] = "true",
                ["Description"] = "First approval level",
                ["__RequestVerificationToken"] = levelToken
            }));
        Assert.Equal(HttpStatusCode.OK, levelCreate.StatusCode);
        using (var json = JsonDocument.Parse(await levelCreate.Content.ReadAsStringAsync()))
        {
            Assert.Contains(json.RootElement.GetProperty("data").GetProperty("id").GetGuid().ToString(),
                await adminClient.GetStringAsync("/HRM/LeaveApprovalLevel/List"));
        }

        // --- Sub Menu 2: Leave Opening Balance pages ---
        var yearToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveYearSelection");
        var yearCreate = await adminClient.PostAsync("/HRM/LeaveYearSelection/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Year"] = "2041",
                ["Name"] = "Leave Year 2041",
                ["StartDate"] = "2041-01-01",
                ["EndDate"] = "2041-12-31",
                ["IsCurrent"] = "true",
                ["IsClosed"] = "false",
                ["IsActive"] = "true",
                ["Description"] = "Standalone leave year",
                ["__RequestVerificationToken"] = yearToken
            }));
        Assert.Equal(HttpStatusCode.OK, yearCreate.StatusCode);
        using (var json = JsonDocument.Parse(await yearCreate.Content.ReadAsStringAsync()))
        {
            Assert.Contains("Leave Year 2041", await adminClient.GetStringAsync("/HRM/LeaveYearSelection/List"));
            Assert.Equal(2041, json.RootElement.GetProperty("data").GetProperty("year").GetInt32());
        }

        var openingToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveOpeningBalance");
        var openingCreate = await adminClient.PostAsync("/HRM/LeaveOpeningBalance/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2041",
                ["OpeningDays"] = "3",
                ["Remarks"] = "Standalone opening balance",
                ["__RequestVerificationToken"] = openingToken
            }));
        Assert.Equal(HttpStatusCode.OK, openingCreate.StatusCode);
        using (var json = JsonDocument.Parse(await openingCreate.Content.ReadAsStringAsync()))
        {
            Assert.Contains(json.RootElement.GetProperty("data").GetProperty("id").GetGuid().ToString(),
                await adminClient.GetStringAsync(
                    $"/HRM/LeaveOpeningBalance/List?leaveYear=2041&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));
        }

        // --- Sub Menu 3: Leave Application pages ---
        var dayToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveHalfDayFullDay");
        var dayCreate = await adminClient.PostAsync("/HRM/LeaveHalfDayFullDay/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Half Day AM {tag}",
                ["Code"] = $"HD{tag}",
                ["IsHalfDay"] = "true",
                ["Session"] = "FirstHalf",
                ["DayValue"] = "0.5",
                ["IsActive"] = "true",
                ["Description"] = "Standalone half-day option",
                ["__RequestVerificationToken"] = dayToken
            }));
        Assert.Equal(HttpStatusCode.OK, dayCreate.StatusCode);
        Assert.Contains($"HD{tag}", await adminClient.GetStringAsync("/HRM/LeaveHalfDayFullDay/List"));

        var reasonToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveReason");
        var reasonCreate = await adminClient.PostAsync("/HRM/LeaveReason/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Medical Reason {tag}",
                ["Code"] = $"MR{tag}",
                ["RequiresDetails"] = "true",
                ["IsActive"] = "true",
                ["Description"] = "Standalone leave reason",
                ["__RequestVerificationToken"] = reasonToken
            }));
        Assert.Equal(HttpStatusCode.OK, reasonCreate.StatusCode);
        Guid reasonId;
        using (var json = JsonDocument.Parse(await reasonCreate.Content.ReadAsStringAsync()))
        {
            reasonId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
            Assert.Contains(reasonId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveReason/List"));
        }

        // Supporting document upload, download and delete.
        var documentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveSupportingDocument");
        var fileBytes = System.Text.Encoding.UTF8.GetBytes("standalone supporting document");
        using (var multipart = new MultipartFormDataContent())
        {
            multipart.Add(new StringContent(documentToken), "__RequestVerificationToken");
            multipart.Add(new StringContent("Uploaded from standalone page"), "Notes");
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
            multipart.Add(fileContent, "documentFile", "leave-proof.pdf");

            var documentCreate = await adminClient.PostAsync("/HRM/LeaveSupportingDocument/Create", multipart);
            Assert.Equal(HttpStatusCode.OK, documentCreate.StatusCode);
            Guid documentId;
            using (var json = JsonDocument.Parse(await documentCreate.Content.ReadAsStringAsync()))
            {
                Assert.True(json.RootElement.GetProperty("success").GetBoolean());
                documentId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
            }

            Assert.Contains(documentId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveSupportingDocument/List"));
            var download = await adminClient.GetAsync(
                $"/HRM/LeaveSupportingDocument/DownloadDocument?id={documentId}");
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal(fileBytes, await download.Content.ReadAsByteArrayAsync());

            var documentDelete = await adminClient.PostAsync($"/HRM/LeaveSupportingDocument/Delete/{documentId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = documentToken
                }));
            Assert.Equal(HttpStatusCode.OK, documentDelete.StatusCode);
            Assert.DoesNotContain(documentId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveSupportingDocument/List"));
        }

        var applicationToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApplication");
        var applicationCreate = await adminClient.PostAsync("/HRM/LeaveApplication/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeavePolicyId"] = policyId.ToString(),
                ["FromDate"] = "2041-04-01",
                ["ToDate"] = "2041-04-02",
                ["Reason"] = "Standalone leave application",
                ["__RequestVerificationToken"] = applicationToken
            }));
        Assert.Equal(HttpStatusCode.OK, applicationCreate.StatusCode);
        Guid applicationId;
        using (var json = JsonDocument.Parse(await applicationCreate.Content.ReadAsStringAsync()))
        {
            applicationId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // --- Sub Menu 4: Leave Approval pages ---
        var pendingList = await adminClient.GetStringAsync(
            $"/HRM/LeavePendingApplication/List?employeeId={employeeId}");
        Assert.Contains(applicationId.ToString(), pendingList);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync(
            $"/HRM/LeavePendingApplication/Get?id={applicationId}")).StatusCode);

        var decisionToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApproveReject");
        var firstApprove = await adminClient.PostAsync($"/HRM/LeaveApproveReject/Approve?id={applicationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Level one approved",
                ["__RequestVerificationToken"] = decisionToken
            }));
        Assert.Equal(HttpStatusCode.OK, firstApprove.StatusCode);
        using (var json = JsonDocument.Parse(await firstApprove.Content.ReadAsStringAsync()))
        {
            var data = json.RootElement.GetProperty("data");
            Assert.Equal("Pending", data.GetProperty("status").GetString());
            Assert.Equal(1, data.GetProperty("currentApprovalLevel").GetInt32());
            Assert.Equal(2, data.GetProperty("requiredApprovalLevels").GetInt32());
        }

        var secondApprove = await adminClient.PostAsync($"/HRM/LeaveApproveReject/Approve?id={applicationId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Level two approved",
                ["__RequestVerificationToken"] = decisionToken
            }));
        Assert.Equal(HttpStatusCode.OK, secondApprove.StatusCode);
        using (var json = JsonDocument.Parse(await secondApprove.Content.ReadAsStringAsync()))
        {
            Assert.Equal("Approved", json.RootElement.GetProperty("data").GetProperty("status").GetString());
        }

        Assert.Contains(applicationId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/LeaveApproveReject/List?status=Approved&employeeId={employeeId}"));

        var reasonDelete = await adminClient.PostAsync($"/HRM/LeaveReason/Delete/{reasonId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = reasonToken
            }));
        Assert.Equal(HttpStatusCode.OK, reasonDelete.StatusCode);
        Assert.DoesNotContain(reasonId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveReason/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_manage_leave_adjustment_pages_and_balances()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        const int leaveYear = 2039;

        // Employee and leave type with an entitlement used to verify balance effects.
        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = $"ADJ-{tag}",
                ["FirstName"] = "Adjustment",
                ["LastName"] = $"Leave {tag}",
                ["Email"] = $"adjustment.leave.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var json = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var typeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveType");
        var typeCreate = await adminClient.PostAsync("/HRM/LeaveType/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Adjustment Leave {tag}",
                ["Code"] = $"AJ{tag}",
                ["Description"] = "Leave type for adjustment tests",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = typeToken
            }));
        Assert.Equal(HttpStatusCode.OK, typeCreate.StatusCode);
        Guid leaveTypeId;
        using (var json = JsonDocument.Parse(await typeCreate.Content.ReadAsStringAsync()))
        {
            leaveTypeId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var adjustmentPolicyToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeavePolicy");
        var adjustmentPolicyCreate = await adminClient.PostAsync("/HRM/LeavePolicy/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Adjustment Policy {tag}",
                ["Code"] = $"AP{tag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["EffectiveFrom"] = "2039-01-01",
                ["AnnualEntitlementDays"] = "10",
                ["MaxConsecutiveDays"] = "0",
                ["ApprovalLevels"] = "1",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = adjustmentPolicyToken
            }));
        Assert.Equal(HttpStatusCode.OK, adjustmentPolicyCreate.StatusCode);

        async Task AssertBalanceAsync(decimal expectedRemaining, decimal expectedAdjustment)
        {
            using var json = JsonDocument.Parse(await adminClient.GetStringAsync(
                $"/HRM/LeaveBalance/List?leaveYear={leaveYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));
            var balance = Assert.Single(json.RootElement.EnumerateArray().ToList());
            Assert.Equal(expectedAdjustment, balance.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(expectedRemaining, balance.GetProperty("remainingDays").GetDecimal());
        }

        // --- Adjustment Reason master CRUD ---
        var reasonToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveAdjustmentReason");
        var reasonCreate = await adminClient.PostAsync("/HRM/LeaveAdjustmentReason/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Adjustment Reason {tag}",
                ["Code"] = $"AR{tag}",
                ["AdjustmentType"] = "Both",
                ["RequiresDetails"] = "true",
                ["IsActive"] = "true",
                ["Description"] = "Reusable adjustment reason",
                ["__RequestVerificationToken"] = reasonToken
            }));
        Assert.Equal(HttpStatusCode.OK, reasonCreate.StatusCode);
        Guid reasonId;
        using (var json = JsonDocument.Parse(await reasonCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            reasonId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }
        Assert.Contains(reasonId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveAdjustmentReason/List"));

        var reasonUpdate = await adminClient.PostAsync($"/HRM/LeaveAdjustmentReason/Update/{reasonId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Adjustment Reason {tag} Updated",
                ["Code"] = $"AR{tag}",
                ["AdjustmentType"] = "Deduct",
                ["RequiresDetails"] = "false",
                ["IsActive"] = "true",
                ["Description"] = "Updated adjustment reason",
                ["__RequestVerificationToken"] = reasonToken
            }));
        Assert.Equal(HttpStatusCode.OK, reasonUpdate.StatusCode);
        var reasonList = await adminClient.GetStringAsync("/HRM/LeaveAdjustmentReason/List");
        Assert.Contains(reasonId.ToString(), reasonList);
        Assert.Contains("Updated", reasonList);

        // --- Add / Deduct Leave Balance CRUD and balance effects ---
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/HRM/LeaveBalanceAdjustment/Lookups")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/HRM/LeaveManualCorrection/Lookups")).StatusCode);
        Assert.Contains(employeeId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveBalanceAdjustment/Lookups"));
        Assert.Contains(leaveTypeId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveManualCorrection/Lookups"));

        var adjustmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveBalanceAdjustment");
        var adjustmentCreate = await adminClient.PostAsync("/HRM/LeaveBalanceAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = leaveYear.ToString(),
                ["AdjustmentType"] = "Add",
                ["Days"] = "2",
                ["AdjustmentDate"] = "2039-02-01",
                ["Reason"] = "Credit adjustment",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, adjustmentCreate.StatusCode);
        Guid adjustmentId;
        using (var json = JsonDocument.Parse(await adjustmentCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            adjustmentId = data.GetProperty("id").GetGuid();
            Assert.Equal(10m, data.GetProperty("previousBalance").GetDecimal());
            Assert.Equal(12m, data.GetProperty("newBalance").GetDecimal());
        }
        Assert.Contains(adjustmentId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/LeaveBalanceAdjustment/List?leaveYear={leaveYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}&adjustmentType=Add"));
        await AssertBalanceAsync(12m, 2m);

        var adjustmentUpdate = await adminClient.PostAsync($"/HRM/LeaveBalanceAdjustment/Update/{adjustmentId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = leaveYear.ToString(),
                ["AdjustmentType"] = "Deduct",
                ["Days"] = "1",
                ["AdjustmentDate"] = "2039-02-02",
                ["Reason"] = "Corrected to a deduction",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, adjustmentUpdate.StatusCode);
        await AssertBalanceAsync(9m, -1m);

        var excessiveDeduction = await adminClient.PostAsync("/HRM/LeaveBalanceAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = leaveYear.ToString(),
                ["AdjustmentType"] = "Deduct",
                ["Days"] = "50",
                ["AdjustmentDate"] = "2039-02-03",
                ["Reason"] = "Excessive deduction",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, excessiveDeduction.StatusCode);
        await AssertBalanceAsync(9m, -1m);

        var adjustmentDelete = await adminClient.PostAsync($"/HRM/LeaveBalanceAdjustment/Delete/{adjustmentId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, adjustmentDelete.StatusCode);
        await AssertBalanceAsync(10m, 0m);
        Assert.DoesNotContain(adjustmentId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/LeaveBalanceAdjustment/List?leaveYear={leaveYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));

        // --- Manual Correction CRUD and balance effects ---
        var correctionToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveManualCorrection");
        var correctionCreate = await adminClient.PostAsync("/HRM/LeaveManualCorrection/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = leaveYear.ToString(),
                ["CorrectedBalance"] = "8",
                ["CorrectionDate"] = "2039-03-01",
                ["Reason"] = "Manual balance correction",
                ["__RequestVerificationToken"] = correctionToken
            }));
        Assert.Equal(HttpStatusCode.OK, correctionCreate.StatusCode);
        Guid correctionId;
        using (var json = JsonDocument.Parse(await correctionCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            correctionId = data.GetProperty("id").GetGuid();
            Assert.Equal(10m, data.GetProperty("previousBalance").GetDecimal());
            Assert.Equal(8m, data.GetProperty("correctedBalance").GetDecimal());
            Assert.Equal(-2m, data.GetProperty("adjustmentDays").GetDecimal());
        }
        Assert.Contains(correctionId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/LeaveManualCorrection/List?leaveYear={leaveYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));
        await AssertBalanceAsync(8m, -2m);

        var correctionUpdate = await adminClient.PostAsync($"/HRM/LeaveManualCorrection/Update/{correctionId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = leaveYear.ToString(),
                ["CorrectedBalance"] = "11",
                ["CorrectionDate"] = "2039-03-02",
                ["Reason"] = "Updated manual correction",
                ["__RequestVerificationToken"] = correctionToken
            }));
        Assert.Equal(HttpStatusCode.OK, correctionUpdate.StatusCode);
        using (var json = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveManualCorrection/List?leaveYear={leaveYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}")))
        {
            var row = Assert.Single(json.RootElement.EnumerateArray().ToList());
            Assert.Equal(correctionId, row.GetProperty("id").GetGuid());
            Assert.Equal(10m, row.GetProperty("previousBalance").GetDecimal());
            Assert.Equal(11m, row.GetProperty("correctedBalance").GetDecimal());
            Assert.Equal(1m, row.GetProperty("adjustmentDays").GetDecimal());
        }
        await AssertBalanceAsync(11m, 1m);

        var unchangedCorrection = await adminClient.PostAsync($"/HRM/LeaveManualCorrection/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = leaveYear.ToString(),
                ["CorrectedBalance"] = "11",
                ["CorrectionDate"] = "2039-03-03",
                ["Reason"] = "No change correction",
                ["__RequestVerificationToken"] = correctionToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, unchangedCorrection.StatusCode);

        var correctionDelete = await adminClient.PostAsync($"/HRM/LeaveManualCorrection/Delete/{correctionId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = correctionToken
            }));
        Assert.Equal(HttpStatusCode.OK, correctionDelete.StatusCode);
        await AssertBalanceAsync(10m, 0m);
        Assert.DoesNotContain(correctionId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/LeaveManualCorrection/List?leaveYear={leaveYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}"));

        var reasonDelete = await adminClient.PostAsync($"/HRM/LeaveAdjustmentReason/Delete/{reasonId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = reasonToken
            }));
        Assert.Equal(HttpStatusCode.OK, reasonDelete.StatusCode);
        Assert.DoesNotContain(reasonId.ToString(), await adminClient.GetStringAsync("/HRM/LeaveAdjustmentReason/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_view_leave_balance_and_history_pages_and_standard_user_is_read_only()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var currentYear = DateTime.UtcNow.Year;
        var previousYear = currentYear - 1;
        var branchName = $"Balance Branch {tag}";
        var departmentName = $"Balance Department {tag}";

        static async Task<Guid> ReadDataIdAsync(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, body);
            using var json = JsonDocument.Parse(body);
            Assert.True(json.RootElement.GetProperty("success").GetBoolean(), body);
            return json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // Dedicated company / branch and department so company-department filters isolate this test's employee.
        var branchToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/BranchSetup");
        var branchCreate = await adminClient.PostAsync("/HRM/BranchSetup/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = branchName,
                ["Code"] = $"BB{tag}",
                ["IsHeadOffice"] = "false",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = branchToken
            }));
        var branchId = await ReadDataIdAsync(branchCreate);

        var departmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/DepartmentSetup");
        var departmentCreate = await adminClient.PostAsync("/HRM/DepartmentSetup/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = departmentName,
                ["Code"] = $"BD{tag}",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = departmentToken
            }));
        var departmentId = await ReadDataIdAsync(departmentCreate);

        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeNo = $"LB-{tag}";
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = employeeNo,
                ["FirstName"] = "Balance",
                ["LastName"] = $"History {tag}",
                ["Email"] = $"balance.history.{tag.ToLowerInvariant()}@acme.example",
                ["DepartmentId"] = departmentId.ToString(),
                ["BranchId"] = branchId.ToString(),
                ["JoinedOn"] = $"{previousYear}-01-01",
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        var employeeId = await ReadDataIdAsync(employeeCreate);

        var typeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveType");
        var typeCreate = await adminClient.PostAsync("/HRM/LeaveType/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Balance History Leave {tag}",
                ["Code"] = $"BH{tag}",
                ["Description"] = "Leave type for balance and history tests",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = typeToken
            }));
        var leaveTypeId = await ReadDataIdAsync(typeCreate);

        var balancePolicyToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeavePolicy");
        var balancePolicyCreate = await adminClient.PostAsync("/HRM/LeavePolicy/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Balance Policy {tag}",
                ["Code"] = $"BP{tag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["EffectiveFrom"] = $"{previousYear}-01-01",
                ["AnnualEntitlementDays"] = "10",
                ["MaxConsecutiveDays"] = "0",
                ["ApprovalLevels"] = "1",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = balancePolicyToken
            }));
        Assert.Equal(HttpStatusCode.OK, balancePolicyCreate.StatusCode);

        var leaveYearToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveYearSelection");
        await EnsureLeaveYearAsync(adminClient, leaveYearToken, currentYear, $"Y-{currentYear}", isCurrent: true);

        var openingToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveOpeningBalance");
        var openingCreate = await adminClient.PostAsync("/HRM/LeaveOpeningBalance/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = currentYear.ToString(),
                ["OpeningDays"] = "2",
                ["Remarks"] = "Opening balance for balance page",
                ["__RequestVerificationToken"] = openingToken
            }));
        Assert.Equal(HttpStatusCode.OK, openingCreate.StatusCode);

        var adjustmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveBalanceAdjustment");
        var adjustmentCreate = await adminClient.PostAsync("/HRM/LeaveBalanceAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = currentYear.ToString(),
                ["AdjustmentType"] = "Add",
                ["Days"] = "2",
                ["AdjustmentDate"] = $"{currentYear}-01-15",
                ["Reason"] = "Balance page adjustment",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, adjustmentCreate.StatusCode);

        var leaveToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApplication");
        var approvalToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApproval");

        async Task<Guid> CreateLeaveAsync(string fromDate, string toDate, string reason)
        {
            var form = new MultipartFormDataContent();
            form.Add(new StringContent(employeeId.ToString()), "EmployeeId");
            form.Add(new StringContent(leaveTypeId.ToString()), "LeaveTypeId");
            form.Add(new StringContent(fromDate), "FromDate");
            form.Add(new StringContent(toDate), "ToDate");
            form.Add(new StringContent("false"), "IsHalfDay");
            form.Add(new StringContent(reason), "Reason");
            form.Add(new StringContent(leaveToken), "__RequestVerificationToken");
            var response = await adminClient.PostAsync("/HRM/LeaveApplication/Create", form);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await ReadDataIdAsync(response);
        }

        async Task DecideLeaveAsync(string action, Guid applicationId)
        {
            var response = await adminClient.PostAsync($"/HRM/LeaveApproval/{action}?id={applicationId}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Remarks"] = $"{action} from balance/history test",
                    ["__RequestVerificationToken"] = approvalToken
                }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        // Current-year approved (2 days), rejected (1 day), cancelled (1 day), plus previous-year approved (1 day).
        var approvedId = await CreateLeaveAsync(
            $"{currentYear}-02-02", $"{currentYear}-02-03", "Current approved leave");
        await DecideLeaveAsync("Approve", approvedId);

        var rejectedId = await CreateLeaveAsync(
            $"{currentYear}-02-10", $"{currentYear}-02-10", "Current rejected leave");
        await DecideLeaveAsync("Reject", rejectedId);

        var cancelledId = await CreateLeaveAsync(
            $"{currentYear}-02-15", $"{currentYear}-02-15", "Current cancelled leave");
        var cancelResponse = await adminClient.PostAsync($"/HRM/LeaveApplication/Cancel/{cancelledId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = leaveToken
            }));
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var previousApprovedId = await CreateLeaveAsync(
            $"{previousYear}-06-02", $"{previousYear}-06-02", "Previous year approved leave");
        await DecideLeaveAsync("Approve", previousApprovedId);

        // --- Page shells render with their page-specific grid and script ---
        foreach (var (page, marker) in new[]
                 {
                     ("/HRM/LeaveEmployeeBalance", "LeaveEmployeeBalanceGrid"),
                     ("/HRM/LeaveBalanceSummary", "LeaveBalanceSummaryGrid"),
                     ("/HRM/LeaveCompanyDepartmentBalance", "LeaveCompanyDepartmentBalanceGrid"),
                     ("/HRM/LeaveEmployeeHistory", "LeaveEmployeeHistoryGrid"),
                     ("/HRM/LeaveHistoryStatus", "LeaveHistoryStatusGrid"),
                     ("/HRM/LeavePreviousRecords", "LeavePreviousRecordsGrid")
                 })
        {
            var html = await adminClient.GetStringAsync(page);
            Assert.Contains(marker, html);
            Assert.Contains("js/HRM/", html);
        }

        // --- Employee-wise Leave Balance ---
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync(
            $"/HRM/LeaveEmployeeBalance/List?leaveYear={currentYear}&employeeId={employeeId}")).StatusCode);
        using (var balanceJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveEmployeeBalance/List?leaveYear={currentYear}&employeeId={employeeId}&departmentId={departmentId}&branchId={branchId}")))
        {
            var row = Assert.Single(balanceJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(employeeId, row.GetProperty("employeeId").GetGuid());
            Assert.Equal(employeeNo, row.GetProperty("employeeNo").GetString());
            Assert.Contains("Balance", row.GetProperty("employeeName").GetString());
            Assert.Equal(departmentName, row.GetProperty("departmentName").GetString());
            Assert.Equal(branchName, row.GetProperty("branchName").GetString());
            Assert.Equal(currentYear, row.GetProperty("leaveYear").GetInt32());
            Assert.Equal(1, row.GetProperty("leaveTypeCount").GetInt32());
            Assert.Equal(12m, row.GetProperty("allocatedDays").GetDecimal());
            Assert.Equal(2m, row.GetProperty("availedDays").GetDecimal());
            Assert.Equal(2m, row.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(12m, row.GetProperty("remainingDays").GetDecimal());
        }

        Guid otherBranchId;
        Guid otherDepartmentId;
        Guid otherLeaveTypeId;
        using (var lookupsJson = JsonDocument.Parse(await adminClient.GetStringAsync("/HRM/LeaveEmployeeBalance/Lookups")))
        {
            var root = lookupsJson.RootElement;
            Assert.Contains(root.GetProperty("employees").EnumerateArray().ToList(),
                x => x.GetProperty("id").GetGuid() == employeeId);
            Assert.Contains(root.GetProperty("leaveTypes").EnumerateArray().ToList(),
                x => x.GetProperty("id").GetGuid() == leaveTypeId);
            Assert.Contains(root.GetProperty("departments").EnumerateArray().ToList(),
                x => x.GetProperty("id").GetGuid() == departmentId);
            Assert.Contains(root.GetProperty("branches").EnumerateArray().ToList(),
                x => x.GetProperty("id").GetGuid() == branchId);
            Assert.Contains(root.GetProperty("years").EnumerateArray().ToList(),
                x => x.GetInt32() == currentYear);
            otherBranchId = root.GetProperty("branches").EnumerateArray()
                .Select(x => x.GetProperty("id").GetGuid())
                .First(x => x != branchId);
            otherDepartmentId = root.GetProperty("departments").EnumerateArray()
                .Select(x => x.GetProperty("id").GetGuid())
                .First(x => x != departmentId);
            otherLeaveTypeId = Guid.NewGuid();
        }

        using (var excludedJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveEmployeeBalance/List?leaveYear={currentYear}&employeeId={employeeId}&departmentId={otherDepartmentId}")))
        {
            Assert.Empty(excludedJson.RootElement.EnumerateArray());
        }
        using (var excludedJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveEmployeeBalance/List?leaveYear={currentYear}&employeeId={employeeId}&branchId={otherBranchId}")))
        {
            Assert.Empty(excludedJson.RootElement.EnumerateArray());
        }

        // --- Allocated / Availed / Remaining ---
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/HRM/LeaveBalanceSummary/Lookups")).StatusCode);
        using (var summaryRowsJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveBalanceSummary/List?leaveYear={currentYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}&departmentId={departmentId}&branchId={branchId}")))
        {
            var row = Assert.Single(summaryRowsJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(employeeNo, row.GetProperty("employeeNo").GetString());
            Assert.Equal(leaveTypeId, row.GetProperty("leaveTypeId").GetGuid());
            Assert.Equal(12m, row.GetProperty("allocatedDays").GetDecimal());
            Assert.Equal(2m, row.GetProperty("availedDays").GetDecimal());
            Assert.Equal(2m, row.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(12m, row.GetProperty("remainingDays").GetDecimal());
        }
        using (var totalsJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveBalanceSummary/Summary?leaveYear={currentYear}&employeeId={employeeId}&leaveTypeId={leaveTypeId}&departmentId={departmentId}&branchId={branchId}")))
        {
            var totals = totalsJson.RootElement;
            Assert.Equal(1, totals.GetProperty("employeeCount").GetInt32());
            Assert.Equal(1, totals.GetProperty("rowCount").GetInt32());
            Assert.Equal(12m, totals.GetProperty("allocatedDays").GetDecimal());
            Assert.Equal(2m, totals.GetProperty("availedDays").GetDecimal());
            Assert.Equal(2m, totals.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(12m, totals.GetProperty("remainingDays").GetDecimal());
        }
        using (var emptyTotalsJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveBalanceSummary/Summary?leaveYear={currentYear}&employeeId={employeeId}&leaveTypeId={otherLeaveTypeId}")))
        {
            Assert.Equal(0, emptyTotalsJson.RootElement.GetProperty("rowCount").GetInt32());
            Assert.Equal(0m, emptyTotalsJson.RootElement.GetProperty("remainingDays").GetDecimal());
        }

        // --- Company / Department-wise Filter ---
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/HRM/LeaveCompanyDepartmentBalance/Lookups")).StatusCode);
        using (var companyJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveCompanyDepartmentBalance/List?leaveYear={currentYear}&branchId={branchId}&departmentId={departmentId}&leaveTypeId={leaveTypeId}")))
        {
            var row = Assert.Single(companyJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(branchName, row.GetProperty("companyName").GetString());
            Assert.Equal(departmentName, row.GetProperty("departmentName").GetString());
            Assert.Equal(1, row.GetProperty("employeeCount").GetInt32());
            Assert.Equal(1, row.GetProperty("leaveTypeCount").GetInt32());
            Assert.Equal(12m, row.GetProperty("allocatedDays").GetDecimal());
            Assert.Equal(2m, row.GetProperty("availedDays").GetDecimal());
            Assert.Equal(2m, row.GetProperty("adjustmentDays").GetDecimal());
            Assert.Equal(12m, row.GetProperty("remainingDays").GetDecimal());
        }
        using (var excludedCompanyJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveCompanyDepartmentBalance/List?leaveYear={currentYear}&branchId={otherBranchId}&departmentId={departmentId}")))
        {
            Assert.Empty(excludedCompanyJson.RootElement.EnumerateArray());
        }

        // --- Employee-wise Leave History ---
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/HRM/LeaveEmployeeHistory/Lookups")).StatusCode);
        using (var historyJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveEmployeeHistory/List?employeeId={employeeId}&leaveTypeId={leaveTypeId}&fromDate={currentYear}-01-01&toDate={currentYear}-12-31")))
        {
            var rows = historyJson.RootElement.EnumerateArray().ToList();
            Assert.Equal(3, rows.Count);
            Assert.Contains(rows, x => x.GetProperty("id").GetGuid() == approvedId && x.GetProperty("status").GetString() == "Approved");
            Assert.Contains(rows, x => x.GetProperty("id").GetGuid() == rejectedId && x.GetProperty("status").GetString() == "Rejected");
            Assert.Contains(rows, x => x.GetProperty("id").GetGuid() == cancelledId && x.GetProperty("status").GetString() == "Cancelled");
            Assert.DoesNotContain(rows, x => x.GetProperty("id").GetGuid() == previousApprovedId);
        }
        using (var rejectedJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveEmployeeHistory/List?employeeId={employeeId}&status=Rejected")))
        {
            var row = Assert.Single(rejectedJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(rejectedId, row.GetProperty("id").GetGuid());
        }
        using (var dateJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveEmployeeHistory/List?employeeId={employeeId}&fromDate={currentYear}-02-02&toDate={currentYear}-02-03")))
        {
            var row = Assert.Single(dateJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(approvedId, row.GetProperty("id").GetGuid());
        }

        // --- Approved / Rejected / Cancelled ---
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/HRM/LeaveHistoryStatus/Lookups")).StatusCode);
        using (var allClosedJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveHistoryStatus/List?employeeId={employeeId}")))
        {
            var rows = allClosedJson.RootElement.EnumerateArray().ToList();
            Assert.Equal(4, rows.Count);
            Assert.Contains(rows, x => x.GetProperty("id").GetGuid() == approvedId);
            Assert.Contains(rows, x => x.GetProperty("id").GetGuid() == rejectedId);
            Assert.Contains(rows, x => x.GetProperty("id").GetGuid() == cancelledId);
            Assert.Contains(rows, x => x.GetProperty("id").GetGuid() == previousApprovedId);
        }
        using (var approvedHistoryJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveHistoryStatus/List?employeeId={employeeId}&status=Approved")))
        {
            var rows = approvedHistoryJson.RootElement.EnumerateArray().ToList();
            Assert.Equal(2, rows.Count);
            Assert.All(rows, x => Assert.Equal("Approved", x.GetProperty("status").GetString()));
        }
        using (var pendingHistoryJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveHistoryStatus/List?employeeId={employeeId}&status=Pending")))
        {
            Assert.Empty(pendingHistoryJson.RootElement.EnumerateArray());
        }
        using (var summaryJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeaveHistoryStatus/Summary?employeeId={employeeId}&fromDate={currentYear}-01-01&toDate={currentYear}-12-31")))
        {
            var summary = summaryJson.RootElement;
            Assert.Equal(1, summary.GetProperty("approvedCount").GetInt32());
            Assert.Equal(2m, summary.GetProperty("approvedDays").GetDecimal());
            Assert.Equal(1, summary.GetProperty("rejectedCount").GetInt32());
            Assert.Equal(1m, summary.GetProperty("rejectedDays").GetDecimal());
            Assert.Equal(1, summary.GetProperty("cancelledCount").GetInt32());
            Assert.Equal(1m, summary.GetProperty("cancelledDays").GetDecimal());
        }

        // --- Previous Leave Records ---
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/HRM/LeavePreviousRecords/Lookups")).StatusCode);
        using (var previousJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeavePreviousRecords/List?employeeId={employeeId}")))
        {
            var row = Assert.Single(previousJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(previousApprovedId, row.GetProperty("id").GetGuid());
            Assert.Equal(previousYear, row.GetProperty("fromDate").GetDateTime().Year);
        }
        using (var previousYearJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeavePreviousRecords/List?employeeId={employeeId}&leaveYear={previousYear}&status=Approved&leaveTypeId={leaveTypeId}")))
        {
            var row = Assert.Single(previousYearJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(previousApprovedId, row.GetProperty("id").GetGuid());
        }
        using (var currentYearPreviousJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/LeavePreviousRecords/List?employeeId={employeeId}&leaveYear={currentYear}&status=Cancelled")))
        {
            var row = Assert.Single(currentYearPreviousJson.RootElement.EnumerateArray().ToList());
            Assert.Equal(cancelledId, row.GetProperty("id").GetGuid());
        }

        // --- Standard user keeps read-only access to all new pages and list endpoints ---
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var page in new[]
                 {
                     "/HRM/LeaveEmployeeBalance",
                     "/HRM/LeaveBalanceSummary",
                     "/HRM/LeaveCompanyDepartmentBalance",
                     "/HRM/LeaveEmployeeHistory",
                     "/HRM/LeaveHistoryStatus",
                     "/HRM/LeavePreviousRecords"
                 })
        {
            var pageResponse = await userClient.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
            var pageHtml = await pageResponse.Content.ReadAsStringAsync();
            Assert.DoesNotContain("data-can-create", pageHtml);
            Assert.DoesNotContain("data-can-update", pageHtml);
            Assert.DoesNotContain("data-can-delete", pageHtml);
        }

        foreach (var readUrl in new[]
                 {
                     $"/HRM/LeaveEmployeeBalance/List?leaveYear={currentYear}&employeeId={employeeId}",
                     $"/HRM/LeaveEmployeeBalance/Lookups",
                     $"/HRM/LeaveBalanceSummary/List?leaveYear={currentYear}&employeeId={employeeId}",
                     $"/HRM/LeaveBalanceSummary/Summary?leaveYear={currentYear}&employeeId={employeeId}",
                     $"/HRM/LeaveBalanceSummary/Lookups",
                     $"/HRM/LeaveCompanyDepartmentBalance/List?leaveYear={currentYear}&branchId={branchId}",
                     $"/HRM/LeaveCompanyDepartmentBalance/Lookups",
                     $"/HRM/LeaveEmployeeHistory/List?employeeId={employeeId}",
                     $"/HRM/LeaveEmployeeHistory/Lookups",
                     $"/HRM/LeaveHistoryStatus/List?employeeId={employeeId}",
                     $"/HRM/LeaveHistoryStatus/Summary?employeeId={employeeId}",
                     $"/HRM/LeaveHistoryStatus/Lookups",
                     $"/HRM/LeavePreviousRecords/List?employeeId={employeeId}",
                     $"/HRM/LeavePreviousRecords/Lookups"
                 })
        {
            Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync(readUrl)).StatusCode);
        }

        Assert.Contains(employeeNo, await userClient.GetStringAsync(
            $"/HRM/LeaveEmployeeBalance/List?leaveYear={currentYear}&employeeId={employeeId}"));
        Assert.Contains("Current approved leave", await userClient.GetStringAsync(
            $"/HRM/LeaveEmployeeHistory/List?employeeId={employeeId}"));
        Assert.Contains("Previous year approved leave", await userClient.GetStringAsync(
            $"/HRM/LeavePreviousRecords/List?employeeId={employeeId}"));
    }

    [Fact]
    public async Task Leave_management_persists_org_scope_and_filters_grids_and_reports_by_multiple_org_units()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        static async Task<Guid> ReadDataIdAsync(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, body);
            using var json = JsonDocument.Parse(body);
            Assert.True(json.RootElement.GetProperty("success").GetBoolean(), body);
            return json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        static async Task<JsonElement> GetJsonAsync(HttpClient client, string url)
        {
            using var document = JsonDocument.Parse(await client.GetStringAsync(url));
            return document.RootElement.Clone();
        }

        static List<JsonElement> PageItems(JsonElement page) =>
            page.GetProperty("items").EnumerateArray().Select(x => x.Clone()).ToList();

        static JsonElement SingleMetric(JsonElement metrics, string key) =>
            Assert.Single(metrics.EnumerateArray(), metric =>
                string.Equals(metric.GetProperty("key").GetString(), key, StringComparison.Ordinal));

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var year = 2045;

        var branchToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/BranchSetup");
        async Task<Guid> CreateBranchAsync(string suffix) =>
            await ReadDataIdAsync(await adminClient.PostAsync("/HRM/BranchSetup/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Name"] = $"Leave Scope Branch {tag} {suffix}",
                    ["Code"] = $"LSB{suffix}{tag}",
                    ["IsHeadOffice"] = "false",
                    ["IsActive"] = "true",
                    ["__RequestVerificationToken"] = branchToken
                })));
        var branchAId = await CreateBranchAsync("A");
        var branchBId = await CreateBranchAsync("B");

        var departmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/DepartmentSetup");
        async Task<Guid> CreateDepartmentAsync(string suffix) =>
            await ReadDataIdAsync(await adminClient.PostAsync("/HRM/DepartmentSetup/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Name"] = $"Leave Scope Department {tag} {suffix}",
                    ["Code"] = $"LSD{suffix}{tag}",
                    ["IsActive"] = "true",
                    ["__RequestVerificationToken"] = departmentToken
                })));
        var departmentAId = await CreateDepartmentAsync("A");
        var departmentBId = await CreateDepartmentAsync("B");

        var sectionToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/SectionSetup");
        async Task<Guid> CreateSectionAsync(string suffix, Guid departmentId) =>
            await ReadDataIdAsync(await adminClient.PostAsync("/HRM/SectionSetup/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["DepartmentId"] = departmentId.ToString(),
                    ["Name"] = $"Leave Scope Section {tag} {suffix}",
                    ["Code"] = $"LSS{suffix}{tag}",
                    ["IsActive"] = "true",
                    ["__RequestVerificationToken"] = sectionToken
                })));
        var sectionAId = await CreateSectionAsync("A", departmentAId);
        var sectionBId = await CreateSectionAsync("B", departmentBId);

        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        async Task<(Guid Id, string No)> CreateEmployeeAsync(
            string suffix, Guid branchId, Guid departmentId, Guid sectionId)
        {
            var no = $"LS-{tag}-{suffix}";
            var response = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["EmployeeNo"] = no,
                    ["FirstName"] = "LeaveScope",
                    ["LastName"] = $"{suffix} {tag}",
                    ["Email"] = $"leave.scope.{tag.ToLowerInvariant()}.{suffix.ToLowerInvariant()}@acme.example",
                    ["BranchId"] = branchId.ToString(),
                    ["DepartmentId"] = departmentId.ToString(),
                    ["SectionId"] = sectionId.ToString(),
                    ["JoinedOn"] = $"{year - 1}-01-01",
                    ["EmploymentStatus"] = "Active",
                    ["IsActive"] = "true",
                    ["__RequestVerificationToken"] = employeeToken
                }));
            return (await ReadDataIdAsync(response), no);
        }

        var (employeeAId, employeeANo) = await CreateEmployeeAsync("A", branchAId, departmentAId, sectionAId);
        var (employeeBId, employeeBNo) = await CreateEmployeeAsync("B", branchBId, departmentBId, sectionBId);

        // Leave setup persists explicit org scope on create and update.
        var setupToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveSetup");
        var typeCreate = await adminClient.PostAsync("/HRM/LeaveSetup/CreateType",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Leave Scope Type {tag}",
                ["Code"] = $"LST{tag}",
                ["Description"] = "Org scope leave type",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["BranchId"] = branchAId.ToString(),
                ["DepartmentId"] = departmentAId.ToString(),
                ["SectionId"] = sectionAId.ToString(),
                ["__RequestVerificationToken"] = setupToken
            }));
        var leaveTypeId = await ReadDataIdAsync(typeCreate);

        var typesInScopeA = await GetJsonAsync(adminClient,
            $"/HRM/LeaveSetup/ListTypes?branchIds={branchAId}&branchIds={branchBId}&departmentIds={departmentAId}&departmentIds={departmentBId}&sectionIds={sectionAId}&sectionIds={sectionBId}");
        Assert.Contains(typesInScopeA.EnumerateArray(), x => x.GetProperty("id").GetGuid() == leaveTypeId);
        var typesInSectionB = await GetJsonAsync(adminClient, $"/HRM/LeaveSetup/ListTypes?sectionIds={sectionBId}");
        Assert.DoesNotContain(typesInSectionB.EnumerateArray(), x => x.GetProperty("id").GetGuid() == leaveTypeId);

        var typeUpdate = await adminClient.PostAsync($"/HRM/LeaveSetup/UpdateType/{leaveTypeId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Leave Scope Type {tag}",
                ["Code"] = $"LST{tag}",
                ["Description"] = "Org scope leave type updated",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["BranchId"] = branchBId.ToString(),
                ["DepartmentId"] = departmentBId.ToString(),
                ["SectionId"] = sectionBId.ToString(),
                ["__RequestVerificationToken"] = setupToken
            }));
        Assert.Equal(HttpStatusCode.OK, typeUpdate.StatusCode);
        var typesInSectionBAfter = await GetJsonAsync(adminClient,
            $"/HRM/LeaveSetup/ListTypes?sectionIds={sectionBId}");
        Assert.Contains(typesInSectionBAfter.EnumerateArray(), x => x.GetProperty("id").GetGuid() == leaveTypeId);
        var typesInSectionAAfter = await GetJsonAsync(adminClient,
            $"/HRM/LeaveSetup/ListTypes?sectionIds={sectionAId}");
        Assert.DoesNotContain(typesInSectionAAfter.EnumerateArray(), x => x.GetProperty("id").GetGuid() == leaveTypeId);

        // Leave Setup records can be saved for "All" organization units and
        // later switched back and forth between concrete and global scope.
        var globalTypeCreate = await adminClient.PostAsync("/HRM/LeaveSetup/CreateType",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Leave Scope Global {tag}",
                ["Code"] = $"LSG{tag}",
                ["Description"] = "Global leave type",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["BranchId"] = "",
                ["DepartmentId"] = "",
                ["SectionId"] = "",
                ["AllBranches"] = "true",
                ["AllDepartments"] = "true",
                ["AllSections"] = "true",
                ["__RequestVerificationToken"] = setupToken
            }));
        var globalTypeBody = await globalTypeCreate.Content.ReadAsStringAsync();
        Guid globalTypeId;
        using (var json = JsonDocument.Parse(globalTypeBody))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var created = json.RootElement.GetProperty("data");
            globalTypeId = created.GetProperty("id").GetGuid();
            Assert.Equal(JsonValueKind.Null, created.GetProperty("branchId").ValueKind);
            Assert.Equal(JsonValueKind.Null, created.GetProperty("departmentId").ValueKind);
            Assert.Equal(JsonValueKind.Null, created.GetProperty("sectionId").ValueKind);
        }
        var globalTypesInSectionB = await GetJsonAsync(adminClient, $"/HRM/LeaveSetup/ListTypes?sectionIds={sectionBId}");
        Assert.Contains(globalTypesInSectionB.EnumerateArray(), x =>
            x.GetProperty("id").GetGuid() == globalTypeId &&
            x.GetProperty("branchId").ValueKind == JsonValueKind.Null);

        var globalTypeToConcrete = await adminClient.PostAsync($"/HRM/LeaveSetup/UpdateType/{globalTypeId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Leave Scope Global {tag}",
                ["Code"] = $"LSG{tag}",
                ["Description"] = "Concrete leave type",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["BranchId"] = branchAId.ToString(),
                ["DepartmentId"] = departmentAId.ToString(),
                ["SectionId"] = sectionAId.ToString(),
                ["__RequestVerificationToken"] = setupToken
            }));
        Assert.Equal(HttpStatusCode.OK, globalTypeToConcrete.StatusCode);
        var concreteTypesInSectionB = await GetJsonAsync(adminClient, $"/HRM/LeaveSetup/ListTypes?sectionIds={sectionBId}");
        Assert.DoesNotContain(concreteTypesInSectionB.EnumerateArray(), x => x.GetProperty("id").GetGuid() == globalTypeId);

        var globalTypeClear = await adminClient.PostAsync($"/HRM/LeaveSetup/UpdateType/{globalTypeId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Leave Scope Global {tag}",
                ["Code"] = $"LSG{tag}",
                ["Description"] = "Back to all scope",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["BranchId"] = "",
                ["DepartmentId"] = "",
                ["SectionId"] = "",
                ["AllBranches"] = "true",
                ["AllDepartments"] = "true",
                ["AllSections"] = "true",
                ["__RequestVerificationToken"] = setupToken
            }));
        Assert.Equal(HttpStatusCode.OK, globalTypeClear.StatusCode);
        foreach (var sectionId in new[] { sectionAId, sectionBId })
        {
            var clearedTypes = await GetJsonAsync(adminClient,
                $"/HRM/LeaveSetup/ListTypes?sectionIds={sectionId}");
            var cleared = Assert.Single(clearedTypes.EnumerateArray(), x => x.GetProperty("id").GetGuid() == globalTypeId);
            Assert.Equal(JsonValueKind.Null, cleared.GetProperty("branchId").ValueKind);
            Assert.Equal(JsonValueKind.Null, cleared.GetProperty("departmentId").ValueKind);
            Assert.Equal(JsonValueKind.Null, cleared.GetProperty("sectionId").ValueKind);
        }

        // A global leave policy keeps null scope and applies to every organization filter.
        var policyToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeavePolicy");
        var globalPolicyCreate = await adminClient.PostAsync("/HRM/LeavePolicy/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Leave Scope Policy {tag}",
                ["Code"] = $"LSP{tag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["EffectiveFrom"] = $"{year}-01-01",
                ["AnnualEntitlementDays"] = "10",
                ["MaxConsecutiveDays"] = "0",
                ["ApprovalLevels"] = "1",
                ["IsActive"] = "true",
                ["BranchId"] = "",
                ["DepartmentId"] = "",
                ["SectionId"] = "",
                ["AllBranches"] = "true",
                ["AllDepartments"] = "true",
                ["AllSections"] = "true",
                ["__RequestVerificationToken"] = policyToken
            }));
        var globalPolicyBody = await globalPolicyCreate.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, globalPolicyCreate.StatusCode);
        Guid policyId;
        using (var json = JsonDocument.Parse(globalPolicyBody))
        {
            var created = json.RootElement.GetProperty("data");
            policyId = created.GetProperty("id").GetGuid();
            Assert.Equal(JsonValueKind.Null, created.GetProperty("branchId").ValueKind);
            Assert.Equal(JsonValueKind.Null, created.GetProperty("departmentId").ValueKind);
            Assert.Equal(JsonValueKind.Null, created.GetProperty("sectionId").ValueKind);
        }
        var globalPoliciesInSectionB = await GetJsonAsync(adminClient,
            $"/HRM/LeavePolicy/List?sectionIds={sectionBId}");
        Assert.Contains(globalPoliciesInSectionB.EnumerateArray(), x => x.GetProperty("id").GetGuid() == policyId);

        // Opening balances snapshot each employee's org assignment and respect filters.
        var leaveYearToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveYearSelection");
        await EnsureLeaveYearAsync(adminClient, leaveYearToken, year, $"Y-{year}");
        var openingToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveOpeningBalance");
        foreach (var employeeId in new[] { employeeAId, employeeBId })
        {
            var response = await adminClient.PostAsync("/HRM/LeaveOpeningBalance/Create",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["EmployeeId"] = employeeId.ToString(),
                    ["LeaveTypeId"] = leaveTypeId.ToString(),
                    ["LeaveYear"] = year.ToString(),
                    ["OpeningDays"] = "1",
                    ["Remarks"] = "Org scope opening balance",
                    ["__RequestVerificationToken"] = openingToken
                }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var openingFilter = $"leaveYear={year}&leaveTypeId={leaveTypeId}";
        var openingMulti = await GetJsonAsync(adminClient,
            $"/HRM/LeaveOpeningBalance/List?{openingFilter}&branchIds={branchAId}&branchIds={branchBId}&departmentIds={departmentAId}&departmentIds={departmentBId}&sectionIds={sectionAId}&sectionIds={sectionBId}&employeeIds={employeeAId}&employeeIds={employeeBId}");
        var openingRows = openingMulti.EnumerateArray().ToList();
        Assert.Equal(2, openingRows.Count);
        Assert.Contains(openingRows, x => x.GetProperty("employeeId").GetGuid() == employeeAId);
        Assert.Contains(openingRows, x => x.GetProperty("employeeId").GetGuid() == employeeBId);

        var openingSectionA = await GetJsonAsync(adminClient,
            $"/HRM/LeaveOpeningBalance/List?{openingFilter}&sectionIds={sectionAId}");
        Assert.Equal(employeeAId, Assert.Single(openingSectionA.EnumerateArray().ToList())
            .GetProperty("employeeId").GetGuid());

        var openingBranchB = await GetJsonAsync(adminClient,
            $"/HRM/LeaveOpeningBalance/List?{openingFilter}&branchIds={branchBId}&departmentIds={departmentBId}&sectionIds={sectionBId}&employeeIds={employeeBId}");
        Assert.Equal(employeeBId, Assert.Single(openingBranchB.EnumerateArray().ToList())
            .GetProperty("employeeId").GetGuid());

        var matrixSectionA = await GetJsonAsync(adminClient,
            $"/HRM/LeaveOpeningBalance/Matrix?leaveYear={year}&leaveTypeId={leaveTypeId}&sectionIds={sectionAId}");
        var matrixEmployees = matrixSectionA.GetProperty("employees").EnumerateArray().ToList();
        var matrixEmployeeA = Assert.Single(matrixEmployees, x => x.GetProperty("employeeId").GetGuid() == employeeAId);
        var matrixCellA = Assert.Single(matrixEmployeeA.GetProperty("cells").EnumerateArray().ToList());
        Assert.Equal(1m, matrixCellA.GetProperty("openingDays").GetDecimal());
        Assert.Equal(10m, matrixCellA.GetProperty("entitledDays").GetDecimal());

        // Leave application create/update persists explicit org scope and snapshots employee scope when omitted.
        var leaveApplicationToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/LeaveApplication");
        async Task<Guid> CreateLeaveApplicationAsync(
            Guid employeeId, string reason, Guid? branchId, Guid? departmentId, Guid? sectionId)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(employeeId.ToString()), "EmployeeId");
            form.Add(new StringContent(leaveTypeId.ToString()), "LeaveTypeId");
            form.Add(new StringContent($"{year}-07-10"), "FromDate");
            form.Add(new StringContent($"{year}-07-10"), "ToDate");
            form.Add(new StringContent("false"), "IsHalfDay");
            form.Add(new StringContent(reason), "Reason");
            if (branchId.HasValue)
            {
                form.Add(new StringContent(branchId.Value.ToString()), "BranchId");
            }
            if (departmentId.HasValue)
            {
                form.Add(new StringContent(departmentId.Value.ToString()), "DepartmentId");
            }
            if (sectionId.HasValue)
            {
                form.Add(new StringContent(sectionId.Value.ToString()), "SectionId");
            }
            form.Add(new StringContent(leaveApplicationToken), "__RequestVerificationToken");
            var response = await adminClient.PostAsync("/HRM/LeaveApplication/Create", form);
            return await ReadDataIdAsync(response);
        }

        var applicationAId = await CreateLeaveApplicationAsync(employeeAId, "Scope leave A", null, null, null);
        var applicationBId = await CreateLeaveApplicationAsync(
            employeeBId, "Scope leave B", branchAId, departmentAId, sectionAId);

        var applicationRange = $"fromDate={year}-01-01&toDate={year}-12-31";
        var applicationsInSectionA = await GetJsonAsync(adminClient,
            $"/HRM/LeaveApplication/List?{applicationRange}&sectionIds={sectionAId}");
        var sectionAApplications = applicationsInSectionA.EnumerateArray().ToList();
        Assert.Equal(2, sectionAApplications.Count);
        Assert.Contains(sectionAApplications, x => x.GetProperty("id").GetGuid() == applicationAId);
        Assert.Contains(sectionAApplications, x => x.GetProperty("id").GetGuid() == applicationBId);
        var applicationsInSectionB = await GetJsonAsync(adminClient,
            $"/HRM/LeaveApplication/List?{applicationRange}&sectionIds={sectionBId}");
        Assert.DoesNotContain(applicationsInSectionB.EnumerateArray(), x =>
            x.GetProperty("id").GetGuid() == applicationAId ||
            x.GetProperty("id").GetGuid() == applicationBId);

        using (var updateForm = new MultipartFormDataContent())
        {
            updateForm.Add(new StringContent(employeeBId.ToString()), "EmployeeId");
            updateForm.Add(new StringContent(leaveTypeId.ToString()), "LeaveTypeId");
            updateForm.Add(new StringContent($"{year}-07-10"), "FromDate");
            updateForm.Add(new StringContent($"{year}-07-10"), "ToDate");
            updateForm.Add(new StringContent("false"), "IsHalfDay");
            updateForm.Add(new StringContent("Scope leave B updated"), "Reason");
            updateForm.Add(new StringContent(branchBId.ToString()), "BranchId");
            updateForm.Add(new StringContent(departmentBId.ToString()), "DepartmentId");
            updateForm.Add(new StringContent(sectionBId.ToString()), "SectionId");
            updateForm.Add(new StringContent(leaveApplicationToken), "__RequestVerificationToken");
            var updateResponse = await adminClient.PostAsync(
                $"/HRM/LeaveApplication/Update/{applicationBId}", updateForm);
            Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        }

        var applicationsMulti = await GetJsonAsync(adminClient,
            $"/HRM/LeaveApplication/List?{applicationRange}&branchIds={branchAId}&branchIds={branchBId}&departmentIds={departmentAId}&departmentIds={departmentBId}&sectionIds={sectionAId}&sectionIds={sectionBId}&employeeIds={employeeAId}&employeeIds={employeeBId}");
        var multiApplications = applicationsMulti.EnumerateArray().ToList();
        Assert.Equal(2, multiApplications.Count);
        Assert.Contains(multiApplications, x => x.GetProperty("id").GetGuid() == applicationAId);
        Assert.Contains(multiApplications, x => x.GetProperty("id").GetGuid() == applicationBId);

        var applicationsAfterUpdateA = await GetJsonAsync(adminClient,
            $"/HRM/LeaveApplication/List?{applicationRange}&sectionIds={sectionAId}");
        Assert.Equal(applicationAId, Assert.Single(applicationsAfterUpdateA.EnumerateArray().ToList())
            .GetProperty("id").GetGuid());
        var applicationsAfterUpdateB = await GetJsonAsync(adminClient,
            $"/HRM/LeaveApplication/List?{applicationRange}&sectionIds={sectionBId}");
        Assert.Equal(applicationBId, Assert.Single(applicationsAfterUpdateB.EnumerateArray().ToList())
            .GetProperty("id").GetGuid());

        // Employee-based leave grids support multi branch/department/section/employee filters.
        var balanceSummaryMulti = await GetJsonAsync(adminClient,
            $"/HRM/LeaveBalanceSummary/List?leaveYear={year}&leaveTypeId={leaveTypeId}&employeeIds={employeeAId}&employeeIds={employeeBId}&branchIds={branchAId}&branchIds={branchBId}&departmentIds={departmentAId}&departmentIds={departmentBId}&sectionIds={sectionAId}&sectionIds={sectionBId}");
        var balanceSummaryRows = balanceSummaryMulti.EnumerateArray().ToList();
        Assert.Equal(2, balanceSummaryRows.Count);
        Assert.Contains(balanceSummaryRows, x => x.GetProperty("employeeId").GetGuid() == employeeAId);
        Assert.Contains(balanceSummaryRows, x => x.GetProperty("employeeId").GetGuid() == employeeBId);

        var balanceSummarySectionA = await GetJsonAsync(adminClient,
            $"/HRM/LeaveBalanceSummary/List?leaveYear={year}&leaveTypeId={leaveTypeId}&sectionIds={sectionAId}");
        Assert.Equal(employeeAId, Assert.Single(balanceSummarySectionA.EnumerateArray().ToList())
            .GetProperty("employeeId").GetGuid());

        var employeeBalanceSectionB = await GetJsonAsync(adminClient,
            $"/HRM/LeaveEmployeeBalance/List?leaveYear={year}&employeeIds={employeeAId}&employeeIds={employeeBId}&sectionIds={sectionBId}");
        Assert.Equal(employeeBId, Assert.Single(employeeBalanceSectionB.EnumerateArray().ToList())
            .GetProperty("employeeId").GetGuid());

        var leaveApplicationLookups = await GetJsonAsync(adminClient, "/HRM/LeaveApplication/Lookups");
        Assert.Contains(leaveApplicationLookups.GetProperty("sections").EnumerateArray(),
            x => x.GetProperty("id").GetGuid() == sectionAId);
        Assert.Contains(leaveApplicationLookups.GetProperty("sections").EnumerateArray(),
            x => x.GetProperty("id").GetGuid() == sectionBId);

        // Leave analytics reports expose and apply multi branch/department/section/employee filters.
        foreach (var controller in new[]
                 {
                     "LeaveUtilizationReport",
                     "LeaveLiabilityReport",
                     "MonthlyLeaveReport",
                     "LeaveAdjustmentReport"
                 })
        {
            var pageHtml = await adminClient.GetStringAsync($"/HRM/{controller}");
            Assert.Contains("data-filter-key=\"branchIds\"", pageHtml);
            Assert.Contains("data-filter-key=\"departmentIds\"", pageHtml);
            Assert.Contains("data-filter-key=\"sectionIds\"", pageHtml);
            Assert.Contains("data-filter-key=\"employeeIds\"", pageHtml);

            var lookups = await GetJsonAsync(adminClient,
                $"/HRM/{controller}/Lookups?employeeSearch={Uri.EscapeDataString(tag)}&sectionIds={sectionAId}&sectionIds={sectionBId}");
            Assert.Contains(lookups.GetProperty("sections").EnumerateArray(),
                x => x.GetProperty("id").GetGuid() == sectionAId);
            Assert.Contains(lookups.GetProperty("sections").EnumerateArray(),
                x => x.GetProperty("id").GetGuid() == sectionBId);
            var lookupEmployees = lookups.GetProperty("employees").EnumerateArray().ToList();
            Assert.Contains(lookupEmployees, x => x.GetProperty("id").GetGuid() == employeeAId);
            Assert.Contains(lookupEmployees, x => x.GetProperty("id").GetGuid() == employeeBId);

            var sectionLookups = await GetJsonAsync(adminClient,
                $"/HRM/{controller}/Lookups?employeeSearch={Uri.EscapeDataString(tag)}&sectionIds={sectionAId}");
            var sectionLookupEmployees = sectionLookups.GetProperty("employees").EnumerateArray().ToList();
            Assert.Contains(sectionLookupEmployees, x => x.GetProperty("id").GetGuid() == employeeAId);
            Assert.DoesNotContain(sectionLookupEmployees, x => x.GetProperty("id").GetGuid() == employeeBId);
        }

        var leaveReportFilter = $"leaveYear={year}&leaveTypeId={leaveTypeId}";
        var utilizationMulti = await GetJsonAsync(adminClient,
            $"/HRM/LeaveUtilizationReport/List?{leaveReportFilter}&branchIds={branchAId}&branchIds={branchBId}&departmentIds={departmentAId}&departmentIds={departmentBId}&sectionIds={sectionAId}&sectionIds={sectionBId}&employeeIds={employeeAId}&employeeIds={employeeBId}");
        Assert.Equal(2, utilizationMulti.GetProperty("totalCount").GetInt32());
        var utilizationRows = PageItems(utilizationMulti);
        Assert.Equal(2, utilizationRows.Count);
        Assert.Contains(utilizationRows, x => x.GetProperty("employeeNo").GetString() == employeeANo);
        Assert.Contains(utilizationRows, x => x.GetProperty("employeeNo").GetString() == employeeBNo);

        var utilizationSectionA = await GetJsonAsync(adminClient,
            $"/HRM/LeaveUtilizationReport/List?{leaveReportFilter}&sectionIds={sectionAId}");
        Assert.Equal(1, utilizationSectionA.GetProperty("totalCount").GetInt32());
        Assert.Equal(employeeANo, Assert.Single(PageItems(utilizationSectionA))
            .GetProperty("employeeNo").GetString());

        var liabilitySectionB = await GetJsonAsync(adminClient,
            $"/HRM/LeaveLiabilityReport/List?{leaveReportFilter}&sectionIds={sectionBId}");
        Assert.Equal(1, liabilitySectionB.GetProperty("totalCount").GetInt32());
        Assert.Equal(employeeBNo, Assert.Single(PageItems(liabilitySectionB))
            .GetProperty("employeeNo").GetString());

        var legacyEmployeeFilter = await GetJsonAsync(adminClient,
            $"/HRM/LeaveUtilizationReport/List?{leaveReportFilter}&employeeId={employeeAId}");
        Assert.Equal(1, legacyEmployeeFilter.GetProperty("totalCount").GetInt32());
        Assert.Equal(employeeANo, Assert.Single(PageItems(legacyEmployeeFilter))
            .GetProperty("employeeNo").GetString());

        var utilizationSummary = await GetJsonAsync(adminClient,
            $"/HRM/LeaveUtilizationReport/Summary?{leaveReportFilter}&sectionIds={sectionAId}&sectionIds={sectionBId}");
        Assert.Equal(2, SingleMetric(utilizationSummary, "employees").GetProperty("value").GetInt32());

        var multiExportCsv = Encoding.UTF8.GetString(await DownloadReportBytesAsync(
            adminClient,
            "HRM.LeaveUtilizationReport",
            "csv",
            $"{leaveReportFilter}&sectionIds={sectionAId}&sectionIds={sectionBId}&employeeIds={employeeAId}&employeeIds={employeeBId}"));
        Assert.Contains(employeeANo, multiExportCsv);
        Assert.Contains(employeeBNo, multiExportCsv);

        var singleExportCsv = Encoding.UTF8.GetString(await DownloadReportBytesAsync(
            adminClient,
            "HRM.LeaveUtilizationReport",
            "csv",
            $"{leaveReportFilter}&sectionIds={sectionAId}"));
        Assert.Contains(employeeANo, singleExportCsv);
        Assert.DoesNotContain(employeeBNo, singleExportCsv);
    }

    [Fact]
    public async Task Tenant_admin_can_manage_payroll_setup_preparation_processing_and_reports()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        const int payYear = 2028;
        const int payMonth = 6;

        // Isolate this workflow on a dedicated branch so seeded demo employees
        // (which belong to the seeded headquarters branch) are not pulled into
        // the processed run.
        var branchToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/BranchSetup");
        var branchCreate = await adminClient.PostAsync("/HRM/BranchSetup/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Payroll Branch {tag}",
                ["Code"] = $"PB{tag}",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = branchToken
            }));
        Assert.Equal(HttpStatusCode.OK, branchCreate.StatusCode);
        Guid payrollBranchId;
        using (var json = JsonDocument.Parse(await branchCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            payrollBranchId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var employeeToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeEntry");
        var employeeCreate = await adminClient.PostAsync("/HRM/EmployeeInformation/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeNo"] = $"PAY-{tag}",
                ["FirstName"] = "Payroll",
                ["LastName"] = $"Employee {tag}",
                ["Email"] = $"payroll.employee.{tag.ToLowerInvariant()}@acme.example",
                ["JoinedOn"] = "2025-01-01",
                ["BranchId"] = payrollBranchId.ToString(),
                ["EmploymentStatus"] = "Active",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = employeeToken
            }));
        Assert.Equal(HttpStatusCode.OK, employeeCreate.StatusCode);
        Guid employeeId;
        using (var json = JsonDocument.Parse(await employeeCreate.Content.ReadAsStringAsync()))
        {
            employeeId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        // --- Payroll Setup: salary component, structure, assignment, policy ---
        var componentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/SalaryComponent");
        var componentCreate = await adminClient.PostAsync("/HRM/SalaryComponent/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Housing Allowance {tag}",
                ["Code"] = $"HA{tag}",
                ["ComponentType"] = "Earning",
                ["CalculationType"] = "Fixed",
                ["DefaultAmount"] = "100",
                ["Percentage"] = "0",
                ["PercentageBase"] = "Basic",
                ["IsTaxable"] = "true",
                ["IsStatutory"] = "false",
                ["IncludeInGross"] = "true",
                ["DisplayOrder"] = "1",
                ["IsActive"] = "true",
                ["Description"] = "Fixed housing allowance",
                ["__RequestVerificationToken"] = componentToken
            }));
        Assert.Equal(HttpStatusCode.OK, componentCreate.StatusCode);
        Guid componentId;
        using (var json = JsonDocument.Parse(await componentCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            componentId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var structureToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/SalaryStructure");
        var itemsJson = JsonSerializer.Serialize(new[]
        {
            new Dictionary<string, object?>
            {
                ["salaryComponentId"] = componentId,
                ["calculationType"] = "Fixed",
                ["amount"] = 100m,
                ["percentage"] = 0m,
                ["percentageBase"] = "Basic"
            }
        });
        var structureCreate = await adminClient.PostAsync("/HRM/SalaryStructure/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Standard Structure {tag}",
                ["Code"] = $"SS{tag}",
                ["EffectiveFrom"] = "2028-01-01",
                ["PayFrequency"] = "Monthly",
                ["Currency"] = "USD",
                ["IsDefault"] = "true",
                ["IsActive"] = "true",
                ["Description"] = "Payroll test structure",
                ["ItemsJson"] = itemsJson,
                ["__RequestVerificationToken"] = structureToken
            }));
        Assert.Equal(HttpStatusCode.OK, structureCreate.StatusCode);
        Guid structureId;
        using (var json = JsonDocument.Parse(await structureCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            structureId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var assignmentToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeSalaryAssignment");
        var assignmentCreate = await adminClient.PostAsync("/HRM/EmployeeSalaryAssignment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["SalaryStructureId"] = structureId.ToString(),
                ["BranchId"] = payrollBranchId.ToString(),
                ["EffectiveFrom"] = "2028-01-01",
                ["BasicSalary"] = "1000",
                ["Currency"] = "USD",
                ["PayFrequency"] = "Monthly",
                ["PaymentMethod"] = "Bank Transfer",
                ["Status"] = "Active",
                ["Remarks"] = "Initial salary assignment",
                ["__RequestVerificationToken"] = assignmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, assignmentCreate.StatusCode);
        Guid assignmentId;
        using (var json = JsonDocument.Parse(await assignmentCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            assignmentId = data.GetProperty("id").GetGuid();
            Assert.Equal(1100m, data.GetProperty("grossSalary").GetDecimal());
            Assert.Equal(1100m, data.GetProperty("netSalary").GetDecimal());
        }

        var policyToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PayrollPolicyRule");
        var policyCreate = await adminClient.PostAsync("/HRM/PayrollPolicyRule/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Payroll Policy {tag}",
                ["Code"] = $"PP{tag}",
                ["EffectiveFrom"] = "2020-01-01",
                ["WorkingDaysPerMonth"] = "26",
                ["WorkingHoursPerDay"] = "8",
                ["AttendanceIntegrationEnabled"] = "true",
                ["AbsentDeductionEnabled"] = "true",
                ["LateGraceMinutes"] = "10",
                ["AllowedLateCount"] = "3",
                ["LateDeductionEnabled"] = "false",
                ["LateDeductionAmount"] = "0",
                ["OvertimeEnabled"] = "true",
                ["OvertimeRateMultiplier"] = "1.5",
                ["BonusIncluded"] = "true",
                ["TaxEnabled"] = "false",
                ["TaxPercentage"] = "0",
                ["ProvidentFundEnabled"] = "false",
                ["ProvidentFundEmployeePercent"] = "0",
                ["ProvidentFundEmployerPercent"] = "0",
                ["RoundOffMode"] = "None",
                ["IsDefault"] = "true",
                ["IsActive"] = "true",
                ["Description"] = "Payroll test policy",
                ["__RequestVerificationToken"] = policyToken
            }));
        Assert.Equal(HttpStatusCode.OK, policyCreate.StatusCode);

        // --- Payroll Preparation: increment, bonus, deduction, input ---
        var incrementToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/SalaryIncrement");
        var incrementCreate = await adminClient.PostAsync("/HRM/SalaryIncrement/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["EffectiveDate"] = "2028-07-01",
                ["AdjustmentType"] = "Increment",
                ["PreviousBasicSalary"] = "1000",
                ["NewBasicSalary"] = "1100",
                ["Reason"] = "Annual increment",
                ["__RequestVerificationToken"] = incrementToken
            }));
        Assert.Equal(HttpStatusCode.OK, incrementCreate.StatusCode);
        Guid incrementId;
        using (var json = JsonDocument.Parse(await incrementCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            incrementId = data.GetProperty("id").GetGuid();
            Assert.Equal("Recorded", data.GetProperty("status").GetString());
            Assert.Equal(100m, data.GetProperty("incrementAmount").GetDecimal());
        }

        var bonusToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/BonusIncentive");
        var bonusCreate = await adminClient.PostAsync("/HRM/BonusIncentive/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["EntryType"] = "Bonus",
                ["Title"] = "Festival Bonus",
                ["PayYear"] = payYear.ToString(),
                ["PayMonth"] = payMonth.ToString(),
                ["Amount"] = "100",
                ["IsTaxable"] = "true",
                ["Status"] = "Approved",
                ["Remarks"] = "Approved festival bonus",
                ["__RequestVerificationToken"] = bonusToken
            }));
        Assert.Equal(HttpStatusCode.OK, bonusCreate.StatusCode);
        Guid bonusId;
        using (var json = JsonDocument.Parse(await bonusCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            bonusId = data.GetProperty("id").GetGuid();
            Assert.Equal("Approved", data.GetProperty("status").GetString());
        }
        Assert.Contains(bonusId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/BonusIncentive/List?payYear={payYear}&payMonth={payMonth}&employeeId={employeeId}&status=Approved"));

        var deductionToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PayrollDeduction");
        var deductionCreate = await adminClient.PostAsync("/HRM/PayrollDeduction/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["DeductionType"] = "Loan",
                ["Description"] = "Loan installment",
                ["PayYear"] = payYear.ToString(),
                ["PayMonth"] = payMonth.ToString(),
                ["Amount"] = "50",
                ["RecoveryMode"] = "One-time",
                ["Status"] = "Approved",
                ["Remarks"] = "Loan recovery",
                ["__RequestVerificationToken"] = deductionToken
            }));
        Assert.Equal(HttpStatusCode.OK, deductionCreate.StatusCode);
        using (var json = JsonDocument.Parse(await deductionCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal("Approved", json.RootElement.GetProperty("data").GetProperty("status").GetString());
        }

        var inputToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PayrollInput");
        var inputCreate = await adminClient.PostAsync("/HRM/PayrollInput/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["PayYear"] = payYear.ToString(),
                ["PayMonth"] = payMonth.ToString(),
                ["WorkingDays"] = "26",
                ["PresentDays"] = "24",
                ["PaidLeaveDays"] = "0",
                ["AbsentDays"] = "2",
                ["OvertimeHours"] = "10",
                ["LateCount"] = "0",
                ["Remarks"] = "June attendance summary",
                ["__RequestVerificationToken"] = inputToken
            }));
        Assert.Equal(HttpStatusCode.OK, inputCreate.StatusCode);
        using (var json = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/PayrollInput/List?payYear={payYear}&payMonth={payMonth}")))
        {
            var row = json.RootElement.EnumerateArray()
                .Single(x => x.GetProperty("employeeId").GetGuid() == employeeId);
            Assert.Equal(26m, row.GetProperty("workingDays").GetDecimal());
            Assert.Equal(10m, row.GetProperty("overtimeHours").GetDecimal());
        }

        // --- Payroll Processing ---
        var processingToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PayrollProcessing");
        var runCreate = await adminClient.PostAsync("/HRM/PayrollProcessing/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Title"] = $"Monthly Payroll June 2028 {tag}",
                ["PayYear"] = payYear.ToString(),
                ["PayMonth"] = payMonth.ToString(),
                ["PayDate"] = "2028-06-30",
                ["BranchId"] = payrollBranchId.ToString(),
                ["PayFrequency"] = "Monthly",
                ["Notes"] = "Integration workflow run",
                ["__RequestVerificationToken"] = processingToken
            }));
        Assert.Equal(HttpStatusCode.OK, runCreate.StatusCode);
        Guid runId;
        string runNo;
        using (var json = JsonDocument.Parse(await runCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            runId = data.GetProperty("id").GetGuid();
            runNo = data.GetProperty("runNo").GetString() ?? string.Empty;
            Assert.Equal("Draft", data.GetProperty("status").GetString());
        }

        var processResponse = await adminClient.PostAsync($"/HRM/PayrollProcessing/Process?id={runId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = processingToken
            }));
        Assert.Equal(HttpStatusCode.OK, processResponse.StatusCode);
        using (var json = JsonDocument.Parse(await processResponse.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            Assert.Equal("Processed", data.GetProperty("status").GetString());
            Assert.Equal(1272.12m, data.GetProperty("grossTotal").GetDecimal());
            Assert.Equal(126.92m, data.GetProperty("deductionTotal").GetDecimal());
            Assert.Equal(1145.20m, data.GetProperty("netTotal").GetDecimal());
        }

        using (var linesJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/PayrollProcessing/Lines?runId={runId}")))
        {
            var line = linesJson.RootElement.EnumerateArray()
                .Single(x => x.GetProperty("employeeId").GetGuid() == employeeId);
            Assert.Equal(1000m, line.GetProperty("basicSalary").GetDecimal());
            Assert.Equal(1272.12m, line.GetProperty("totalEarnings").GetDecimal());
            Assert.Equal(126.92m, line.GetProperty("totalDeductions").GetDecimal());
            Assert.Equal(1145.20m, line.GetProperty("netPay").GetDecimal());
            Assert.Equal(76.92m, line.GetProperty("lopAmount").GetDecimal());
            Assert.Equal(72.12m, line.GetProperty("overtimeAmount").GetDecimal());
            Assert.Equal(100m, line.GetProperty("bonusAmount").GetDecimal());
            Assert.Equal(50m, line.GetProperty("otherDeductionAmount").GetDecimal());
            Assert.Equal(26m, line.GetProperty("workingDays").GetDecimal());
            Assert.Equal(24m, line.GetProperty("presentDays").GetDecimal());
            Assert.Equal(2m, line.GetProperty("absentDays").GetDecimal());
            Assert.Equal(10m, line.GetProperty("overtimeHours").GetDecimal());
            Assert.False(line.GetProperty("isVerified").GetBoolean());
        }

        // --- Payroll Review & Verification ---
        Assert.Contains(runId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/PayrollReview/List?status=Processed&payYear={payYear}&payMonth={payMonth}"));
        var reviewToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PayrollReview");
        var verifyResponse = await adminClient.PostAsync($"/HRM/PayrollReview/Verify?id={runId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Reviewed and verified",
                ["__RequestVerificationToken"] = reviewToken
            }));
        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);
        using (var json = JsonDocument.Parse(await verifyResponse.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal("Reviewed", json.RootElement.GetProperty("data").GetProperty("status").GetString());
        }
        using (var linesJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/PayrollReview/Lines?runId={runId}")))
        {
            var line = linesJson.RootElement.EnumerateArray()
                .Single(x => x.GetProperty("employeeId").GetGuid() == employeeId);
            Assert.True(line.GetProperty("isVerified").GetBoolean());
        }

        // --- Payroll Approval ---
        Assert.Contains(runId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/PayrollApproval/List?status=Reviewed&payYear={payYear}&payMonth={payMonth}"));
        var approvalToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PayrollApproval");
        var approveResponse = await adminClient.PostAsync($"/HRM/PayrollApproval/Approve?id={runId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Remarks"] = "Approved for payment",
                ["__RequestVerificationToken"] = approvalToken
            }));
        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
        using (var json = JsonDocument.Parse(await approveResponse.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal("Approved", json.RootElement.GetProperty("data").GetProperty("status").GetString());
        }

        // --- Salary Disbursement ---
        Assert.Contains(runId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/PayrollDisbursement/List?status=Approved&payYear={payYear}&payMonth={payMonth}"));
        var disbursementToken = await GetAntiforgeryTokenAsync(adminClient, "/HRM/PayrollDisbursement");
        var disburseResponse = await adminClient.PostAsync($"/HRM/PayrollDisbursement/Disburse?id={runId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Bank Transfer",
                ["PaymentReference"] = $"BATCH-{tag}",
                ["__RequestVerificationToken"] = disbursementToken
            }));
        Assert.Equal(HttpStatusCode.OK, disburseResponse.StatusCode);
        using (var json = JsonDocument.Parse(await disburseResponse.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            var data = json.RootElement.GetProperty("data");
            Assert.Equal("Disbursed", data.GetProperty("status").GetString());
            Assert.Equal("Bank Transfer", data.GetProperty("paymentMethod").GetString());
            Assert.Equal($"BATCH-{tag}", data.GetProperty("paymentReference").GetString());
        }

        // --- Payroll Reports (grid data only) ---
        using (var sheetJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/SalarySheet/List?payYear={payYear}&payMonth={payMonth}&employeeId={employeeId}")))
        {
            var row = sheetJson.RootElement.EnumerateArray()
                .Single(x => x.GetProperty("employeeId").GetGuid() == employeeId);
            Assert.Equal(runNo, row.GetProperty("runNo").GetString());
            Assert.Equal("Disbursed", row.GetProperty("runStatus").GetString());
            Assert.Equal(1145.20m, row.GetProperty("netPay").GetDecimal());
        }

        using (var payslipJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/EmployeePayslip/List?payYear={payYear}&payMonth={payMonth}&employeeId={employeeId}")))
        {
            var rows = payslipJson.RootElement.EnumerateArray().ToList();
            Assert.Contains(rows, x => x.GetProperty("componentName").GetString() == "Basic Salary" &&
                                       x.GetProperty("amount").GetDecimal() == 1000m);
            Assert.Contains(rows, x => x.GetProperty("componentName").GetString() == "Overtime" &&
                                       x.GetProperty("amount").GetDecimal() == 72.12m);
            Assert.Contains(rows, x => x.GetProperty("componentName").GetString() == "Festival Bonus" &&
                                       x.GetProperty("amount").GetDecimal() == 100m);
            Assert.Contains(rows, x => x.GetProperty("componentName").GetString() == "Loan installment" &&
                                       x.GetProperty("amount").GetDecimal() == 50m);
            Assert.All(rows, x =>
            {
                Assert.Equal(1145.20m, x.GetProperty("netPay").GetDecimal());
                Assert.True(x.GetProperty("isVerified").GetBoolean());
            });
        }

        using (var summaryJson = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/PayrollSummary/List?payYear={payYear}&payMonth={payMonth}")))
        {
            var row = summaryJson.RootElement.EnumerateArray()
                .Single(x => x.GetProperty("id").GetGuid() == runId);
            Assert.Equal("Disbursed", row.GetProperty("status").GetString());
            Assert.Equal(1272.12m, row.GetProperty("grossTotal").GetDecimal());
            Assert.Equal(1145.20m, row.GetProperty("netTotal").GetDecimal());
        }

        // --- Apply increment to the active salary assignment ---
        var applyIncrement = await adminClient.PostAsync($"/HRM/SalaryIncrement/Apply?id={incrementId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = incrementToken
            }));
        Assert.Equal(HttpStatusCode.OK, applyIncrement.StatusCode);
        using (var json = JsonDocument.Parse(await applyIncrement.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal("Applied", json.RootElement.GetProperty("data").GetProperty("status").GetString());
        }
        using (var json = JsonDocument.Parse(await adminClient.GetStringAsync(
                   $"/HRM/EmployeeSalaryAssignment/List?employeeId={employeeId}")))
        {
            var row = json.RootElement.EnumerateArray()
                .Single(x => x.GetProperty("id").GetGuid() == assignmentId);
            Assert.Equal(1100m, row.GetProperty("basicSalary").GetDecimal());
            Assert.Equal(1200m, row.GetProperty("grossSalary").GetDecimal());
        }
        var deleteApplied = await adminClient.PostAsync($"/HRM/SalaryIncrement/Delete/{incrementId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = incrementToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, deleteApplied.StatusCode);

        // --- Attendance import endpoint remains functional ---
        var importResponse = await adminClient.PostAsync("/HRM/PayrollInput/Import",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["PayYear"] = payYear.ToString(),
                ["PayMonth"] = payMonth.ToString(),
                ["__RequestVerificationToken"] = inputToken
            }));
        Assert.Equal(HttpStatusCode.OK, importResponse.StatusCode);

        // --- Standard user can read payroll pages and reports but cannot mutate ---
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var page in new[]
                 {
                     "/HRM/SalaryComponent",
                     "/HRM/SalaryStructure",
                     "/HRM/EmployeeSalaryAssignment",
                     "/HRM/PayrollPolicyRule",
                     "/HRM/SalaryIncrement",
                     "/HRM/BonusIncentive",
                     "/HRM/PayrollDeduction",
                     "/HRM/PayrollInput",
                     "/HRM/PayrollProcessing",
                     "/HRM/PayrollReview",
                     "/HRM/PayrollApproval",
                     "/HRM/PayrollDisbursement",
                     "/HRM/SalarySheet",
                     "/HRM/EmployeePayslip",
                     "/HRM/PayrollSummary"
                 })
        {
            var pageResponse = await userClient.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
            var pageHtml = await pageResponse.Content.ReadAsStringAsync();
            Assert.DoesNotContain("data-can-create=\"true\"", pageHtml);
            Assert.DoesNotContain("data-can-update=\"true\"", pageHtml);
            Assert.DoesNotContain("data-can-delete=\"true\"", pageHtml);
        }

        foreach (var reportUrl in new[]
                 {
                     $"/HRM/SalarySheet/List?payYear={payYear}&payMonth={payMonth}",
                     $"/HRM/EmployeePayslip/List?payYear={payYear}&payMonth={payMonth}",
                     $"/HRM/PayrollSummary/List?payYear={payYear}&payMonth={payMonth}",
                     $"/HRM/PayrollProcessing/List?payYear={payYear}&payMonth={payMonth}",
                     $"/HRM/PayrollReview/List?payYear={payYear}&payMonth={payMonth}",
                     $"/HRM/PayrollApproval/List?payYear={payYear}&payMonth={payMonth}",
                     $"/HRM/PayrollDisbursement/List?payYear={payYear}&payMonth={payMonth}"
                 })
        {
            var reportResponse = await userClient.GetAsync(reportUrl);
            Assert.Equal(HttpStatusCode.OK, reportResponse.StatusCode);
            Assert.Contains(runId.ToString(), await reportResponse.Content.ReadAsStringAsync());
        }

        var userToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/SalaryComponent");
        var forbidden = await userClient.PostAsync("/HRM/SalaryComponent/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = "Unauthorized Component",
                ["Code"] = "UNAUTH",
                ["ComponentType"] = "Earning",
                ["CalculationType"] = "Fixed",
                ["PercentageBase"] = "Basic",
                ["__RequestVerificationToken"] = userToken
            }));
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Sidebar_lists_only_module_links_and_pages_hub_shows_sections_with_module_dropdown()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var html = await adminClient.GetStringAsync("/HRM/SalarySheet");
        var sidebarStart = html.IndexOf("<aside class=\"sidebar\"", StringComparison.Ordinal);
        Assert.True(sidebarStart >= 0);
        var sidebarEnd = html.IndexOf("</aside>", sidebarStart, StringComparison.Ordinal);
        Assert.True(sidebarEnd > sidebarStart);
        var sidebarHtml = html[sidebarStart..sidebarEnd];

        // Left bar is a clean module launcher: module names only, no nested page menus.
        Assert.Contains("href=\"/Pages?module=CRM\"", sidebarHtml);
        Assert.Contains("href=\"/Pages?module=HRM\"", sidebarHtml);
        Assert.Contains("href=\"/Pages?module=Sales\"", sidebarHtml);
        Assert.Contains("href=\"/Pages?module=Accounts\"", sidebarHtml);
        Assert.Contains("class=\"nav-link nav-module active\"", sidebarHtml);
        Assert.Contains("aria-current=\"page\"", sidebarHtml);
        Assert.DoesNotContain("/HRM/SalarySheet", sidebarHtml);
        Assert.DoesNotContain("data-nav-group", sidebarHtml);
        Assert.DoesNotContain("data-nav-section", sidebarHtml);
        Assert.DoesNotContain("data-nav-tab", sidebarHtml);

        // Every module name opens the Pages hub for that module.
        var pagesHtml = await adminClient.GetStringAsync("/Pages?module=HRM");
        Assert.Contains("<title>Pages - MultiTERP</title>", pagesHtml);
        Assert.Contains("data-pages-hub", pagesHtml);
        Assert.Contains("data-selected-module=\"HRM\"", pagesHtml);
        Assert.Contains("data-module-toggle", pagesHtml);
        Assert.Contains("aria-haspopup=\"listbox\"", pagesHtml);
        Assert.Contains("role=\"listbox\"", pagesHtml);
        Assert.Contains("<div class=\"ph-dropdown-menu\" id=\"phModuleMenu\"", pagesHtml);
        Assert.DoesNotContain("data-module-key=\"Host\"", pagesHtml);
        Assert.Contains("data-module-key=\"CRM\"", pagesHtml);
        Assert.Contains("data-module-key=\"HRM\"", pagesHtml);

        // HRM pages are grouped by section and subsection with searchable page cards.
        Assert.Contains("data-pages-search", pagesHtml);
        Assert.Contains("data-section-key=\"Payroll Management\"", pagesHtml);
        Assert.Contains("data-section-key=\"Attendance Management\"", pagesHtml);
        Assert.Contains("data-subsection-key=\"Payroll Reports\"", pagesHtml);
        Assert.Contains("data-subsection-key=\"Payroll Setup\"", pagesHtml);
        foreach (var route in new[]
                 {
                     "/HRM/SalaryComponent", "/HRM/PayrollPolicyRule", "/HRM/BonusIncentive",
                     "/HRM/PayrollInput", "/HRM/PayrollProcessing", "/HRM/PayrollDisbursement",
                     "/HRM/SalarySheet", "/HRM/EmployeePayslip", "/HRM/PayrollSummary"
                 })
        {
            Assert.Contains($"href=\"{route}\"", pagesHtml);
        }

        // Breadcrumbs and active sidebar state reflect the Pages hub and selected module.
        Assert.Contains("<a href=\"/Pages\">Pages</a>", pagesHtml);
        Assert.Contains("<span class=\"crumb-current\">HRM</span>", pagesHtml);
        var pagesSidebarStart = pagesHtml.IndexOf("<aside class=\"sidebar\"", StringComparison.Ordinal);
        var pagesSidebarEnd = pagesHtml.IndexOf("</aside>", pagesSidebarStart, StringComparison.Ordinal);
        Assert.Contains("class=\"nav-link nav-module active\"", pagesHtml[pagesSidebarStart..pagesSidebarEnd]);
    }

    [Fact]
    public async Task Pages_hub_switches_modules_by_query_and_remembers_the_last_selection()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var crmHtml = await adminClient.GetStringAsync("/Pages?module=CRM");
        Assert.Contains("data-selected-module=\"CRM\"", crmHtml);
        Assert.Contains("data-section-key=\"All pages\"", crmHtml);
        Assert.Contains("href=\"/CRM/Leads\"", crmHtml);
        Assert.DoesNotContain("data-section-key=\"Payroll Management\"", crmHtml);
        Assert.DoesNotContain("href=\"/HRM/SalarySheet\"", crmHtml);

        // The selected module is stored in a cookie, so plain /Pages restores it.
        var rememberedHtml = await adminClient.GetStringAsync("/Pages");
        Assert.Contains("data-selected-module=\"CRM\"", rememberedHtml);

        var salesHtml = await adminClient.GetStringAsync("/Pages?module=Sales");
        Assert.Contains("data-selected-module=\"Sales\"", salesHtml);
        Assert.Contains("href=\"/Sales/Quotations\"", salesHtml);
    }

    [Fact]
    public async Task Payroll_demo_data_populates_every_payroll_page_with_ten_plus_rows_per_tenant()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var year = DateTime.UtcNow.Year;
        var month = DateTime.UtcNow.Month;
        var endpoints = new[]
        {
            "/HRM/SalaryComponent/List",
            "/HRM/SalaryStructure/List",
            "/HRM/EmployeeSalaryAssignment/List",
            "/HRM/PayrollPolicyRule/List",
            "/HRM/SalaryIncrement/List",
            "/HRM/BonusIncentive/List",
            "/HRM/PayrollDeduction/List",
            "/HRM/PayrollInput/List",
            "/HRM/PayrollProcessing/List",
            "/HRM/PayrollReview/List",
            "/HRM/PayrollApproval/List",
            "/HRM/PayrollDisbursement/List",
            $"/HRM/SalarySheet/List?payYear={year}&payMonth={month}",
            $"/HRM/EmployeePayslip/List?payYear={year}&payMonth={month}",
            "/HRM/PayrollSummary/List"
        };

        foreach (var endpoint in endpoints)
        {
            using (var acmeJson = JsonDocument.Parse(await acmeClient.GetStringAsync(endpoint)))
            {
                Assert.True(acmeJson.RootElement.GetArrayLength() >= 10,
                    $"Expected 10+ Acme rows from {endpoint}, found {acmeJson.RootElement.GetArrayLength()}.");
            }

            using (var globexJson = JsonDocument.Parse(await globexClient.GetStringAsync(endpoint)))
            {
                Assert.True(globexJson.RootElement.GetArrayLength() >= 10,
                    $"Expected 10+ Globex rows from {endpoint}, found {globexJson.RootElement.GetArrayLength()}.");
            }
        }

        // Tenant isolation: each tenant sees only its own demo assignments.
        var acmeAssignments = await acmeClient.GetStringAsync("/HRM/EmployeeSalaryAssignment/List");
        Assert.Contains("ACME-D001", acmeAssignments);
        Assert.DoesNotContain("GLBX-D001", acmeAssignments);
        var globexAssignments = await globexClient.GetStringAsync("/HRM/EmployeeSalaryAssignment/List");
        Assert.Contains("GLBX-D001", globexAssignments);
        Assert.DoesNotContain("ACME-D001", globexAssignments);
    }

    [Fact]
    public async Task Global_report_menu_is_rendered_and_payroll_reports_register_for_topbar_download()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pages = new[]
        {
            new { Route = "/HRM/SalarySheet", ReportKey = "HRM.SalarySheet", Script = "/js/HRM/SalarySheet.js" },
            new { Route = "/HRM/EmployeePayslip", ReportKey = "HRM.EmployeePayslip", Script = "/js/HRM/EmployeePayslip.js" },
            new { Route = "/HRM/PayrollSummary", ReportKey = "HRM.PayrollSummary", Script = "/js/HRM/PayrollSummary.js" }
        };

        foreach (var page in pages)
        {
            var html = await adminClient.GetStringAsync(page.Route);
            Assert.Contains("class=\"topbar-report\"", html);
            Assert.Contains("data-report-menu", html);
            Assert.Contains("data-report-download-url=\"/Reports/Download\"", html);
            Assert.Contains("data-report-toggle", html);
            Assert.Contains("aria-controls=\"topbarReportMenu\"", html);
            Assert.Contains("id=\"topbarReportMenu\" role=\"menu\"", html);
            Assert.Contains("data-report-format=\"pdf\"", html);
            Assert.Contains("data-report-format=\"xlsx\"", html);
            Assert.Contains("data-report-format=\"docx\"", html);
            Assert.Contains("data-report-format=\"csv\"", html);
            Assert.Contains(">PDF</strong>", html);
            Assert.Contains(">Excel</strong>", html);
            Assert.Contains(">Word</strong>", html);
            Assert.Contains("src=\"/js/report-tool.js", html);
            Assert.Contains($"data-report-key=\"{page.ReportKey}\"", html);

            var script = await adminClient.GetStringAsync(page.Script);
            Assert.Contains("App.report.register({", script);
            Assert.Contains($"key: config.reportKey || \"{page.ReportKey}\"", script);
            Assert.Contains("filters: function () { return appliedFilters || filterParams(); }", script);
        }

        // The Print/Download menu is global: every module page renders it, not only HRM reports.
        var otherPage = await adminClient.GetStringAsync("/HRM/SalaryComponent");
        Assert.Contains("data-report-menu", otherPage);
        Assert.Contains("src=\"/js/report-tool.js", otherPage);

        var tool = await adminClient.GetStringAsync("/js/report-tool.js");
        Assert.Contains("window.ReportTool = api;", tool);
        Assert.Contains("window.App.report = api;", tool);
        Assert.Contains("\"/Reports/Download\"", tool);
    }

    [Fact]
    public async Task Payroll_reports_download_as_pdf_excel_word_and_csv_with_active_filters()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var year = DateTime.UtcNow.Year;
        var month = DateTime.UtcNow.Month;
        var period = $"payYear={year}&payMonth={month}";

        var reports = new[]
        {
            new
            {
                Key = "HRM.SalarySheet",
                Title = "Salary Sheet",
                Stem = "Salary-Sheet",
                Header = "Employee No,Employee,Department,Company,Run,Pay period,Status,Basic,Earnings,Deductions,Net pay,Working,Present,Absent,OT hours,OT amount,Bonus,Loss of pay,Other ded.,Tax,PF employee,PF employer,Verified",
                Query = period
            },
            new
            {
                Key = "HRM.EmployeePayslip",
                Title = "Employee Payslip",
                Stem = "Employee-Payslip",
                Header = "Employee No,Employee,Department,Company,Run,Pay period,Type,Component,Amount,Total earnings,Total deductions,Net pay,Verified",
                Query = period
            },
            new
            {
                Key = "HRM.PayrollSummary",
                Title = "Payroll Summary & History",
                Stem = "Payroll-Summary-History",
                Header = "Run,Title,Pay period,Pay date,Company,Employees,Gross,Deductions,Net,Employer cost,Status,Workflow trail,Payment",
                Query = period
            }
        };
        var formats = new[]
        {
            new { Format = "pdf", MediaType = "application/pdf", CharSet = (string?)null },
            new { Format = "xlsx", MediaType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", CharSet = (string?)null },
            new { Format = "docx", MediaType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document", CharSet = (string?)null },
            new { Format = "csv", MediaType = "text/csv", CharSet = (string?)"utf-8" }
        };

        foreach (var report in reports)
        {
            foreach (var format in formats)
            {
                using var response = await adminClient.GetAsync(
                    $"/Reports/Download?report={report.Key}&format={format.Format}&{report.Query}");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal(format.MediaType, response.Content.Headers.ContentType?.MediaType);
                if (format.CharSet is not null)
                {
                    Assert.Equal(format.CharSet, response.Content.Headers.ContentType?.CharSet);
                }

                var disposition = string.Join(" ", response.Content.Headers.GetValues("Content-Disposition"));
                Assert.Contains("attachment", disposition);
                Assert.Matches(
                    $@"filename={Regex.Escape(report.Stem)}_\d{{8}}_\d{{4}}\.{format.Format}",
                    disposition);

                var bytes = await response.Content.ReadAsByteArrayAsync();
                Assert.True(bytes.Length > 100, $"{report.Key} {format.Format} was unexpectedly small.");

                switch (format.Format)
                {
                    case "pdf":
                        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
                        Assert.Contains("%%EOF", Encoding.ASCII.GetString(bytes));
                        break;
                    case "xlsx":
                        Assert.NotEmpty(ReadZipEntryXml(bytes, "xl/workbook.xml").Descendants());
                        var sheetText = ReadOpenXmlText(bytes, "xl/worksheets/sheet1.xml");
                        Assert.Contains(report.Title, sheetText);
                        Assert.NotEmpty(ReadXlsxDataRows(bytes));
                        break;
                    case "docx":
                        Assert.NotEmpty(ReadZipEntryXml(bytes, "word/styles.xml").Descendants());
                        var documentText = ReadOpenXmlText(bytes, "word/document.xml");
                        Assert.Contains(report.Title, documentText);
                        Assert.Contains("record", documentText);
                        break;
                    case "csv":
                        var lines = SplitCsvLines(Encoding.UTF8.GetString(bytes));
                        Assert.Equal(report.Header, lines[0]);
                        Assert.True(lines.Length > 1, $"{report.Key} CSV had no data rows.");
                        break;
                }
            }
        }

        // --- Summary filter (status=Disbursed): Excel rows and PDF size follow the active filter ---
        var summaryUnfilteredPdf = await DownloadReportBytesAsync(adminClient, "HRM.PayrollSummary", "pdf");
        var summaryFilteredPdf = await DownloadReportBytesAsync(
            adminClient, "HRM.PayrollSummary", "pdf", "status=Disbursed");
        Assert.True(summaryFilteredPdf.Length < summaryUnfilteredPdf.Length,
            "The filtered payroll summary PDF should contain fewer rows than the unfiltered report.");

        var expectedDisbursed = await ReadJsonArrayAsync(
            adminClient, "/HRM/PayrollSummary/List?status=Disbursed");
        Assert.NotEmpty(expectedDisbursed);
        var summarySheet = ReadZipEntryXml(
            await DownloadReportBytesAsync(adminClient, "HRM.PayrollSummary", "xlsx", "status=Disbursed"),
            "xl/worksheets/sheet1.xml");
        var filterLine = summarySheet.Descendants()
            .Where(element => element.Name.LocalName == "t")
            .Select(element => element.Value)
            .FirstOrDefault(value => value.StartsWith("Pay year:", StringComparison.Ordinal));
        Assert.NotNull(filterLine);
        Assert.Contains("Pay year: All years", filterLine);
        Assert.Contains("Pay month: All months", filterLine);
        Assert.Contains("Run status: Disbursed", filterLine);

        var summaryRows = ReadXlsxDataRows(
            await DownloadReportBytesAsync(adminClient, "HRM.PayrollSummary", "xlsx", "status=Disbursed"));
        Assert.Equal(expectedDisbursed.Count, summaryRows.Count);
        Assert.All(summaryRows, row => Assert.Equal("Disbursed", row[10]));

        // --- Salary Sheet filter (status + employee): CSV rows follow the active filter ---
        var approvedSheet = await ReadJsonArrayAsync(adminClient, $"/HRM/SalarySheet/List?{period}&status=Approved");
        Assert.NotEmpty(approvedSheet);
        var approvedEmployeeId = approvedSheet[0].GetProperty("employeeId").GetString()!;
        var approvedEmployeeNo = approvedSheet[0].GetProperty("employeeNo").GetString()!;
        var expectedSalarySheet = await ReadJsonArrayAsync(
            adminClient, $"/HRM/SalarySheet/List?{period}&status=Approved&employeeId={approvedEmployeeId}");
        Assert.NotEmpty(expectedSalarySheet);
        var salaryCsv = Encoding.UTF8.GetString(await DownloadReportBytesAsync(
            adminClient, "HRM.SalarySheet", "csv", $"{period}&status=Approved&employeeId={approvedEmployeeId}"));
        var salaryLines = SplitCsvLines(salaryCsv);
        Assert.Equal(expectedSalarySheet.Count + 1, salaryLines.Length);
        Assert.All(salaryLines.Skip(1), line =>
        {
            Assert.Contains(approvedEmployeeNo, line);
            Assert.Contains("Approved", line);
        });

        // --- Employee Payslip filter (employee): Word document contains only that employee's rows ---
        var currentPayslips = await ReadJsonArrayAsync(adminClient, $"/HRM/EmployeePayslip/List?{period}");
        Assert.NotEmpty(currentPayslips);
        var targetEmployeeId = currentPayslips[0].GetProperty("employeeId").GetString()!;
        var targetEmployeeNo = currentPayslips[0].GetProperty("employeeNo").GetString()!;
        var expectedPayslipRows = await ReadJsonArrayAsync(
            adminClient, $"/HRM/EmployeePayslip/List?{period}&employeeId={targetEmployeeId}");
        Assert.NotEmpty(expectedPayslipRows);
        var otherEmployeeNos = currentPayslips
            .Select(item => item.GetProperty("employeeNo").GetString()!)
            .Distinct()
            .Where(employeeNo => !string.Equals(employeeNo, targetEmployeeNo, StringComparison.Ordinal))
            .Take(3)
            .ToList();
        Assert.NotEmpty(otherEmployeeNos);
        var payslipDocumentText = ReadOpenXmlText(
            await DownloadReportBytesAsync(
                adminClient, "HRM.EmployeePayslip", "docx", $"{period}&employeeId={targetEmployeeId}"),
            "word/document.xml");
        Assert.Contains(targetEmployeeNo, payslipDocumentText);
        Assert.Contains($"Employee: {targetEmployeeNo}", payslipDocumentText);
        Assert.Contains($"{expectedPayslipRows.Count} records", payslipDocumentText);
        Assert.All(otherEmployeeNos, employeeNo => Assert.DoesNotContain(employeeNo, payslipDocumentText));
    }

    [Fact]
    public async Task Report_downloads_are_tenant_isolated_and_permission_checked()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        // --- Tenant isolation in Excel: each tenant only gets its own salary sheet rows ---
        var acmeSalary = ReadOpenXmlText(
            await DownloadReportBytesAsync(acmeClient, "HRM.SalarySheet", "xlsx"), "xl/worksheets/sheet1.xml");
        Assert.Contains("ACME-D001", acmeSalary);
        Assert.DoesNotContain("GLBX-D001", acmeSalary);

        var globexSalary = ReadOpenXmlText(
            await DownloadReportBytesAsync(globexClient, "HRM.SalarySheet", "xlsx"), "xl/worksheets/sheet1.xml");
        Assert.Contains("GLBX-D001", globexSalary);
        Assert.DoesNotContain("ACME-D001", globexSalary);

        // --- Tenant isolation in Excel: payroll summary rows stay within the signed-in tenant ---
        var acmeSummary = ReadOpenXmlText(
            await DownloadReportBytesAsync(acmeClient, "HRM.PayrollSummary", "xlsx"), "xl/worksheets/sheet1.xml");
        Assert.Contains("Acme Headquarters", acmeSummary);
        Assert.DoesNotContain("Globex Headquarters", acmeSummary);

        var globexSummary = ReadOpenXmlText(
            await DownloadReportBytesAsync(globexClient, "HRM.PayrollSummary", "xlsx"), "xl/worksheets/sheet1.xml");
        Assert.Contains("Globex Headquarters", globexSummary);
        Assert.DoesNotContain("Acme Headquarters", globexSummary);

        // --- Tenant isolation in CSV: payslip rows only contain the signed-in tenant's employees ---
        var acmePayslipCsv = Encoding.UTF8.GetString(
            await DownloadReportBytesAsync(acmeClient, "HRM.EmployeePayslip", "csv"));
        Assert.Contains("ACME-D001", acmePayslipCsv);
        Assert.DoesNotContain("GLBX-D001", acmePayslipCsv);

        var globexPayslipCsv = Encoding.UTF8.GetString(
            await DownloadReportBytesAsync(globexClient, "HRM.EmployeePayslip", "csv"));
        Assert.Contains("GLBX-D001", globexPayslipCsv);
        Assert.DoesNotContain("ACME-D001", globexPayslipCsv);

        // Supplying another tenant's branch filter must not reveal that tenant's rows.
        var acmeRuns = await ReadJsonArrayAsync(acmeClient, "/HRM/PayrollSummary/List");
        var acmeBranchId = acmeRuns[0].GetProperty("branchId").GetString()!;
        var globexWithForeignBytes = await DownloadReportBytesAsync(
            globexClient, "HRM.PayrollSummary", "xlsx", $"branchId={acmeBranchId}");
        var globexWithForeignBranch = ReadOpenXmlText(globexWithForeignBytes, "xl/worksheets/sheet1.xml");
        Assert.Contains("0 records", globexWithForeignBranch);
        Assert.Contains("Selected company", globexWithForeignBranch);
        Assert.Empty(ReadXlsxDataRows(globexWithForeignBytes));
        Assert.DoesNotContain("Acme Headquarters", globexWithForeignBranch);

        // --- Standard tenant users can download reports because they have payroll read access ---
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        using (var userPdf = await userClient.GetAsync("/Reports/Download?report=HRM.SalarySheet&format=pdf"))
        {
            Assert.Equal(HttpStatusCode.OK, userPdf.StatusCode);
            Assert.Equal("application/pdf", userPdf.Content.Headers.ContentType?.MediaType);
        }

        using (var userXlsx = await userClient.GetAsync("/Reports/Download?report=HRM.PayrollSummary&format=xlsx"))
        {
            Assert.Equal(HttpStatusCode.OK, userXlsx.StatusCode);
            Assert.Equal(
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                userXlsx.Content.Headers.ContentType?.MediaType);
        }

        // --- Host users do not hold the HRM module grant, so the report endpoint forbids them ---
        using var hostClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var hostLoginToken = await GetAntiforgeryTokenAsync(hostClient, "/Account/Login");
        await PostLoginAsync(hostClient, hostLoginToken, "host@multiterp.local", "Host@12345", tenantSlug: null);
        using (var hostDownload = await hostClient.GetAsync("/Reports/Download?report=HRM.SalarySheet&format=pdf"))
        {
            Assert.Equal(HttpStatusCode.Redirect, hostDownload.StatusCode);
            Assert.Contains("AccessDenied", hostDownload.Headers.Location?.OriginalString ?? string.Empty);
        }

        // --- Anonymous callers are challenged to sign in ---
        using var anonymousClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        using (var anonymousDownload = await anonymousClient.GetAsync(
                   "/Reports/Download?report=HRM.SalarySheet&format=pdf"))
        {
            Assert.Equal(HttpStatusCode.Redirect, anonymousDownload.StatusCode);
            Assert.Contains("/Account/Login", anonymousDownload.Headers.Location?.OriginalString ?? string.Empty);
        }

        // --- Invalid requests return clear errors; a missing format defaults to PDF ---
        using (var badFormat = await acmeClient.GetAsync("/Reports/Download?report=HRM.SalarySheet&format=exe"))
        {
            Assert.Equal(HttpStatusCode.BadRequest, badFormat.StatusCode);
            Assert.Contains("not supported", await badFormat.Content.ReadAsStringAsync());
        }

        using (var unknownReport = await acmeClient.GetAsync("/Reports/Download?report=HRM.DoesNotExist&format=pdf"))
        {
            Assert.Equal(HttpStatusCode.NotFound, unknownReport.StatusCode);
            Assert.Contains("Report was not found", await unknownReport.Content.ReadAsStringAsync());
        }

        using (var defaultFormat = await acmeClient.GetAsync("/Reports/Download?report=HRM.PayrollSummary"))
        {
            Assert.Equal(HttpStatusCode.OK, defaultFormat.StatusCode);
            Assert.Equal("application/pdf", defaultFormat.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task Hrm_analytics_reports_support_filters_paging_summaries_lookups_exports_and_tenant_isolation()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        static async Task<JsonElement> GetJsonAsync(HttpClient client, string url)
        {
            using var document = JsonDocument.Parse(await client.GetStringAsync(url));
            return document.RootElement.Clone();
        }

        static JsonElement SingleMetric(JsonElement metrics, string key) =>
            Assert.Single(metrics.EnumerateArray(), metric =>
                string.Equals(metric.GetProperty("key").GetString(), key, StringComparison.Ordinal));

        var reports = new[]
        {
            new { Key = "HRM.OrganizationStructureReport", Controller = "OrganizationStructureReport", Title = "Organization Structure Report" },
            new { Key = "HRM.EmployeeMasterReport", Controller = "EmployeeMasterReport", Title = "Employee Master Report" },
            new { Key = "HRM.EmployeeHeadcountReport", Controller = "EmployeeHeadcountReport", Title = "Employee Headcount Report" },
            new { Key = "HRM.EmployeeMovementReport", Controller = "EmployeeMovementReport", Title = "Employee Movement Report" },
            new { Key = "HRM.EmployeeAttritionReport", Controller = "EmployeeAttritionReport", Title = "Employee Attrition & Termination Report" },
            new { Key = "HRM.DailyAttendanceRegisterReport", Controller = "DailyAttendanceRegisterReport", Title = "Daily Attendance Register" },
            new { Key = "HRM.MonthlyAttendanceSummaryReport", Controller = "MonthlyAttendanceSummaryReport", Title = "Monthly Attendance Summary" },
            new { Key = "HRM.AbsenteeismReport", Controller = "AbsenteeismReport", Title = "Absenteeism Report" },
            new { Key = "HRM.OvertimeReport", Controller = "OvertimeReport", Title = "Overtime Report" },
            new { Key = "HRM.LeaveUtilizationReport", Controller = "LeaveUtilizationReport", Title = "Leave Utilization Report" },
            new { Key = "HRM.LeaveLiabilityReport", Controller = "LeaveLiabilityReport", Title = "Leave Liability Report" },
            new { Key = "HRM.MonthlyLeaveReport", Controller = "MonthlyLeaveReport", Title = "Monthly Leave Report" },
            new { Key = "HRM.LeaveAdjustmentReport", Controller = "LeaveAdjustmentReport", Title = "Leave Adjustment Report" },
            new { Key = "HRM.BankTransferReport", Controller = "BankTransferReport", Title = "Bank Transfer Report" },
            new { Key = "HRM.PayrollCostSummaryReport", Controller = "PayrollCostSummaryReport", Title = "Payroll Cost Summary" }
        };

        // --- Every shared report page renders its metadata, grid APIs and exports consistently ---
        foreach (var report in reports)
        {
            var pageResponse = await acmeClient.GetAsync($"/HRM/{report.Controller}");
            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
            var pageHtml = await pageResponse.Content.ReadAsStringAsync();

            Assert.Contains("data-hrm-report", pageHtml);
            Assert.Contains("id=\"hrmReportPage\"", pageHtml);
            Assert.Contains($"data-report-key=\"{report.Key}\"", pageHtml);
            Assert.Contains("id=\"hrmReportFilterForm\"", pageHtml);
            Assert.Contains("id=\"hrmReportSummary\"", pageHtml);
            Assert.Contains("id=\"HrmReportGrid\"", pageHtml);
            Assert.Contains("hrmReportDefinition", pageHtml);
            Assert.Contains("js/HRM/HrmAnalyticsReports.js", pageHtml);
            Assert.Contains($"data-list-url=\"/HRM/{report.Controller}/List\"", pageHtml);
            Assert.Contains($"data-summary-url=\"/HRM/{report.Controller}/Summary\"", pageHtml);
            Assert.Contains($"data-lookups-url=\"/HRM/{report.Controller}/Lookups\"", pageHtml);
            Assert.Contains(System.Net.WebUtility.HtmlEncode(report.Title), pageHtml);

            var definitionMatch = Regex.Match(
                pageHtml,
                "<script id=\"hrmReportDefinition\" type=\"application/json\">(.*?)</script>",
                RegexOptions.Singleline);
            Assert.True(definitionMatch.Success, $"{report.Controller} did not render the embedded definition JSON.");
            string[] headers;
            using (var definitionDocument = JsonDocument.Parse(definitionMatch.Groups[1].Value))
            {
                var definition = definitionDocument.RootElement;
                Assert.Equal(report.Key, definition.GetProperty("key").GetString());
                Assert.Equal(report.Key, definition.GetProperty("pageKey").GetString());
                Assert.Equal(report.Title, definition.GetProperty("title").GetString());
                Assert.True(definition.GetProperty("filters").GetArrayLength() > 0);
                headers = definition.GetProperty("columns").EnumerateArray()
                    .Select(column => column.GetProperty("header").GetString()!)
                    .ToArray();
                Assert.NotEmpty(headers);
            }

            var list = await GetJsonAsync(acmeClient, $"/HRM/{report.Controller}/List?pageSize=5");
            Assert.Equal(JsonValueKind.Object, list.ValueKind);
            var totalCount = list.GetProperty("totalCount").GetInt32();
            var listItems = list.GetProperty("items");
            Assert.Equal(JsonValueKind.Array, listItems.ValueKind);
            Assert.Equal(Math.Min(totalCount, 5), listItems.GetArrayLength());

            var metrics = await GetJsonAsync(acmeClient, $"/HRM/{report.Controller}/Summary");
            Assert.True(metrics.GetArrayLength() > 0, $"{report.Controller} summary metrics were empty.");
            foreach (var metric in metrics.EnumerateArray())
            {
                Assert.False(string.IsNullOrWhiteSpace(metric.GetProperty("key").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(metric.GetProperty("label").GetString()));
                Assert.Equal(JsonValueKind.Number, metric.GetProperty("value").ValueKind);
                Assert.False(string.IsNullOrWhiteSpace(metric.GetProperty("format").GetString()));
            }

            var lookups = await GetJsonAsync(acmeClient, $"/HRM/{report.Controller}/Lookups");
            foreach (var property in new[] { "branches", "departments", "leaveTypes", "employees", "years" })
            {
                Assert.Equal(JsonValueKind.Array, lookups.GetProperty(property).ValueKind);
            }
            Assert.True(lookups.GetProperty("employees").GetArrayLength() <= 50);
            Assert.Contains(
                DateTime.UtcNow.Year,
                lookups.GetProperty("years").EnumerateArray().Select(year => year.GetInt32()));

            var csvLines = SplitCsvLines(Encoding.UTF8.GetString(
                await DownloadReportBytesAsync(acmeClient, report.Key, "csv")));
            Assert.Equal(string.Join(",", headers), csvLines[0]);
            Assert.Equal(totalCount + 1, csvLines.Length);

            var xlsxBytes = await DownloadReportBytesAsync(acmeClient, report.Key, "xlsx");
            var xlsxText = ReadOpenXmlText(xlsxBytes, "xl/worksheets/sheet1.xml");
            Assert.Contains(report.Title, xlsxText);
            Assert.Contains(totalCount == 1 ? "1 record" : $"{totalCount} records", xlsxText);
            Assert.Equal(totalCount, ReadXlsxDataRows(xlsxBytes).Count);
        }

        // --- Employee Master: server-side paging, sorting, search, company scope and lookups ---
        var acmeLookups = await GetJsonAsync(acmeClient, "/HRM/EmployeeMasterReport/Lookups");
        var acmeBranches = acmeLookups.GetProperty("branches").EnumerateArray().ToList();
        Assert.NotEmpty(acmeBranches);
        var acmeBranchId = acmeBranches[0].GetProperty("id").GetString()!;
        var acmeBranchName = acmeBranches[0].GetProperty("name").GetString()!;

        var globexLookups = await GetJsonAsync(globexClient, "/HRM/EmployeeMasterReport/Lookups");
        var globexBranchId = globexLookups.GetProperty("branches").EnumerateArray().First()
            .GetProperty("id").GetString()!;

        var firstPage = await GetJsonAsync(
            acmeClient,
            "/HRM/EmployeeMasterReport/List?pageSize=5&skip=0&sortBy=employeeNo&sortDir=asc");
        var totalEmployees = firstPage.GetProperty("totalCount").GetInt32();
        Assert.True(totalEmployees >= 10, "Expected at least the 12 seeded demo employees.");
        var firstPageItems = firstPage.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(5, firstPageItems.Count);

        var secondPage = await GetJsonAsync(
            acmeClient,
            "/HRM/EmployeeMasterReport/List?pageSize=5&skip=5&sortBy=employeeNo&sortDir=asc");
        var secondPageItems = secondPage.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(5, secondPageItems.Count);
        Assert.Empty(firstPageItems
            .Select(item => item.GetProperty("employeeNo").GetString())
            .Intersect(secondPageItems.Select(item => item.GetProperty("employeeNo").GetString())));

        var descendingPage = await GetJsonAsync(
            acmeClient,
            "/HRM/EmployeeMasterReport/List?pageSize=5&sortBy=employeeNo&sortDir=desc");
        var descendingNos = descendingPage.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("employeeNo").GetString()!).ToList();
        Assert.Equal(5, descendingNos.Count);
        Assert.True(string.CompareOrdinal(descendingNos[0], descendingNos[^1]) >= 0);

        var branchFiltered = await GetJsonAsync(
            acmeClient,
            $"/HRM/EmployeeMasterReport/List?pageSize=50&branchId={acmeBranchId}");
        Assert.True(branchFiltered.GetProperty("totalCount").GetInt32() > 0);
        Assert.All(branchFiltered.GetProperty("items").EnumerateArray(), item =>
            Assert.Equal(acmeBranchName, item.GetProperty("branch").GetString()));

        var searched = await GetJsonAsync(acmeClient, "/HRM/EmployeeMasterReport/List?search=ACME-D001&pageSize=50");
        var searchedItems = searched.GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(searchedItems, item => item.GetProperty("employeeNo").GetString() == "ACME-D001");

        var lookupSearch = await GetJsonAsync(
            acmeClient,
            "/HRM/EmployeeMasterReport/Lookups?employeeSearch=ACME-D001");
        var matchedEmployees = lookupSearch.GetProperty("employees").EnumerateArray().ToList();
        Assert.Contains(matchedEmployees, employee => employee.GetProperty("employeeNo").GetString() == "ACME-D001");
        Assert.True(matchedEmployees.Count <= 50);

        var lookupByBranch = await GetJsonAsync(
            acmeClient,
            $"/HRM/EmployeeMasterReport/Lookups?branchId={acmeBranchId}");
        Assert.True(lookupByBranch.GetProperty("employees").GetArrayLength() > 0);

        var foreignBranchList = await GetJsonAsync(
            acmeClient,
            $"/HRM/EmployeeMasterReport/List?branchId={globexBranchId}");
        Assert.Equal(0, foreignBranchList.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, foreignBranchList.GetProperty("items").GetArrayLength());

        var foreignLookups = await GetJsonAsync(
            acmeClient,
            $"/HRM/EmployeeMasterReport/Lookups?branchId={globexBranchId}");
        Assert.Equal(0, foreignLookups.GetProperty("employees").GetArrayLength());

        var foreignCsv = SplitCsvLines(Encoding.UTF8.GetString(
            await DownloadReportBytesAsync(
                acmeClient, "HRM.EmployeeMasterReport", "csv", $"branchId={globexBranchId}")));
        Assert.Single(foreignCsv);

        var foreignXlsxBytes = await DownloadReportBytesAsync(
            acmeClient, "HRM.EmployeeMasterReport", "xlsx", $"branchId={globexBranchId}");
        var foreignXlsxText = ReadOpenXmlText(foreignXlsxBytes, "xl/worksheets/sheet1.xml");
        Assert.Contains("0 records", foreignXlsxText);
        Assert.Empty(ReadXlsxDataRows(foreignXlsxBytes));

        var acmeEmployeeId = matchedEmployees
            .First(employee => employee.GetProperty("employeeNo").GetString() == "ACME-D001")
            .GetProperty("id").GetString()!;

        // --- Attendance reports: a manual attendance record drives filters, summaries and exports ---
        var manualToken = await GetAntiforgeryTokenAsync(acmeClient, "/HRM/ManualAttendanceEntry");
        const string attendanceDate = "2033-01-15";
        var attendanceCreate = await acmeClient.PostAsync(
            "/HRM/ManualAttendanceEntry/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = acmeEmployeeId,
                ["AttendanceDate"] = attendanceDate,
                ["CheckInTime"] = attendanceDate + "T09:00:00",
                ["CheckOutTime"] = attendanceDate + "T18:00:00",
                ["Status"] = "Present",
                ["Source"] = "Manual",
                ["Remarks"] = "Analytics report fixture",
                ["__RequestVerificationToken"] = manualToken
            }));
        Assert.Equal(HttpStatusCode.OK, attendanceCreate.StatusCode);

        var dailyFilter = $"fromDate={attendanceDate}&toDate={attendanceDate}&employeeId={acmeEmployeeId}";
        var dailyList = await GetJsonAsync(acmeClient, "/HRM/DailyAttendanceRegisterReport/List?" + dailyFilter);
        Assert.Equal(1, dailyList.GetProperty("totalCount").GetInt32());
        var dailyRow = Assert.Single(dailyList.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal("ACME-D001", dailyRow.GetProperty("employeeNo").GetString());
        Assert.Equal("Present", dailyRow.GetProperty("status").GetString());
        Assert.True(dailyRow.GetProperty("workHours").GetDecimal() > 0m);

        var dailySummary = await GetJsonAsync(acmeClient, "/HRM/DailyAttendanceRegisterReport/Summary?" + dailyFilter);
        Assert.Equal(1m, SingleMetric(dailySummary, "records").GetProperty("value").GetDecimal());
        Assert.Equal(1m, SingleMetric(dailySummary, "present").GetProperty("value").GetDecimal());
        Assert.Equal(0m, SingleMetric(dailySummary, "absent").GetProperty("value").GetDecimal());

        var absentFilter = await GetJsonAsync(
            acmeClient,
            "/HRM/DailyAttendanceRegisterReport/List?" + dailyFilter + "&status=Absent");
        Assert.Equal(0, absentFilter.GetProperty("totalCount").GetInt32());

        var monthlyAttendance = await GetJsonAsync(
            acmeClient,
            $"/HRM/MonthlyAttendanceSummaryReport/List?year=2033&month=1&employeeId={acmeEmployeeId}");
        Assert.Equal(1, monthlyAttendance.GetProperty("totalCount").GetInt32());
        var monthlyAttendanceRow = Assert.Single(
            monthlyAttendance.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal("ACME-D001", monthlyAttendanceRow.GetProperty("employeeNo").GetString());
        Assert.Equal(1m, monthlyAttendanceRow.GetProperty("presentDays").GetDecimal());

        var absenteeism = await GetJsonAsync(
            acmeClient,
            $"/HRM/AbsenteeismReport/List?fromDate={attendanceDate}&toDate={attendanceDate}&employeeId={acmeEmployeeId}");
        Assert.Equal(1, absenteeism.GetProperty("totalCount").GetInt32());
        var absenteeismRow = Assert.Single(absenteeism.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal(100m, absenteeismRow.GetProperty("attendanceRate").GetDecimal());

        var dailyExportLines = SplitCsvLines(Encoding.UTF8.GetString(
            await DownloadReportBytesAsync(acmeClient, "HRM.DailyAttendanceRegisterReport", "csv", dailyFilter)));
        Assert.Equal(2, dailyExportLines.Length);
        Assert.Contains("ACME-D001", dailyExportLines[1]);

        // --- Leave reports: entitlement, opening balance and adjustment create balance rows ---
        var leaveTag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var leaveSetupToken = await GetAntiforgeryTokenAsync(acmeClient, "/HRM/LeaveSetup");
        var leaveTypeCreate = await acmeClient.PostAsync(
            "/HRM/LeaveSetup/CreateType",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Analytics Leave {leaveTag}",
                ["Code"] = $"AL{leaveTag}",
                ["Description"] = "Leave type for HRM analytics report test",
                ["IsPaid"] = "true",
                ["RequiresDocument"] = "false",
                ["AllowsHalfDay"] = "true",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = leaveSetupToken
            }));
        Assert.Equal(HttpStatusCode.OK, leaveTypeCreate.StatusCode);
        Guid leaveTypeId;
        using (var leaveTypeJson = JsonDocument.Parse(await leaveTypeCreate.Content.ReadAsStringAsync()))
        {
            Assert.True(leaveTypeJson.RootElement.GetProperty("success").GetBoolean());
            leaveTypeId = leaveTypeJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        }

        var leaveEmployeeLookup = await GetJsonAsync(
            acmeClient,
            "/HRM/EmployeeMasterReport/Lookups?employeeSearch=ACME-D002");
        var leaveEmployeeId = leaveEmployeeLookup.GetProperty("employees").EnumerateArray()
            .First(employee => employee.GetProperty("employeeNo").GetString() == "ACME-D002")
            .GetProperty("id").GetString()!;

        var leavePolicyToken = await GetAntiforgeryTokenAsync(acmeClient, "/HRM/LeavePolicy");
        var leavePolicyCreate = await acmeClient.PostAsync(
            "/HRM/LeavePolicy/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Analytics Leave Policy {leaveTag}",
                ["Code"] = $"ALP{leaveTag}",
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["EffectiveFrom"] = "2033-01-01",
                ["AnnualEntitlementDays"] = "10",
                ["MaxConsecutiveDays"] = "0",
                ["ApprovalLevels"] = "1",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = leavePolicyToken
            }));
        Assert.Equal(HttpStatusCode.OK, leavePolicyCreate.StatusCode);

        var analyticsLeaveYearToken = await GetAntiforgeryTokenAsync(acmeClient, "/HRM/LeaveYearSelection");
        await EnsureLeaveYearAsync(acmeClient, analyticsLeaveYearToken, 2033, "Y-2033");
        var openingToken = await GetAntiforgeryTokenAsync(acmeClient, "/HRM/LeaveOpeningBalance");
        var openingCreate = await acmeClient.PostAsync(
            "/HRM/LeaveOpeningBalance/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = leaveEmployeeId,
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2033",
                ["OpeningDays"] = "2",
                ["Remarks"] = "Analytics report opening balance",
                ["__RequestVerificationToken"] = openingToken
            }));
        Assert.Equal(HttpStatusCode.OK, openingCreate.StatusCode);

        var adjustmentToken = await GetAntiforgeryTokenAsync(acmeClient, "/HRM/LeaveBalanceAdjustment");
        var adjustmentCreate = await acmeClient.PostAsync(
            "/HRM/LeaveBalanceAdjustment/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["EmployeeId"] = leaveEmployeeId,
                ["LeaveTypeId"] = leaveTypeId.ToString(),
                ["LeaveYear"] = "2033",
                ["AdjustmentType"] = "Add",
                ["Days"] = "3",
                ["AdjustmentDate"] = "2033-01-20",
                ["Reason"] = "Analytics report credit adjustment",
                ["__RequestVerificationToken"] = adjustmentToken
            }));
        Assert.Equal(HttpStatusCode.OK, adjustmentCreate.StatusCode);

        var leaveFilter = $"leaveYear=2033&employeeId={leaveEmployeeId}&leaveTypeId={leaveTypeId}";
        var utilization = await GetJsonAsync(acmeClient, "/HRM/LeaveUtilizationReport/List?" + leaveFilter);
        Assert.Equal(1, utilization.GetProperty("totalCount").GetInt32());
        var utilizationRow = Assert.Single(utilization.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal("ACME-D002", utilizationRow.GetProperty("employeeNo").GetString());
        Assert.Equal(10m, utilizationRow.GetProperty("entitlementDays").GetDecimal());
        Assert.Equal(2m, utilizationRow.GetProperty("openingDays").GetDecimal());
        Assert.Equal(12m, utilizationRow.GetProperty("allocatedDays").GetDecimal());
        Assert.Equal(3m, utilizationRow.GetProperty("adjustmentDays").GetDecimal());
        Assert.Equal(15m, utilizationRow.GetProperty("remainingDays").GetDecimal());
        Assert.Equal(0m, utilizationRow.GetProperty("utilizationPercent").GetDecimal());

        var utilizationSummary = await GetJsonAsync(acmeClient, "/HRM/LeaveUtilizationReport/Summary?" + leaveFilter);
        Assert.Equal(12m, SingleMetric(utilizationSummary, "allocatedDays").GetProperty("value").GetDecimal());
        Assert.Equal(3m, SingleMetric(utilizationSummary, "adjustmentDays").GetProperty("value").GetDecimal());
        Assert.Equal(15m, SingleMetric(utilizationSummary, "remainingDays").GetProperty("value").GetDecimal());

        var liability = await GetJsonAsync(acmeClient, "/HRM/LeaveLiabilityReport/List?" + leaveFilter);
        Assert.Equal(1, liability.GetProperty("totalCount").GetInt32());
        var liabilityRow = Assert.Single(liability.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal("ACME-D002", liabilityRow.GetProperty("employeeNo").GetString());
        Assert.Equal(15m, liabilityRow.GetProperty("remainingDays").GetDecimal());
        Assert.True(liabilityRow.GetProperty("liabilityAmount").GetDecimal() >= 0m);

        var leaveAdjustmentList = await GetJsonAsync(
            acmeClient,
            "/HRM/LeaveAdjustmentReport/List?" + leaveFilter + "&adjustmentType=Add");
        Assert.True(leaveAdjustmentList.GetProperty("totalCount").GetInt32() >= 1);
        Assert.Contains(leaveAdjustmentList.GetProperty("items").EnumerateArray(), row =>
            row.GetProperty("employeeNo").GetString() == "ACME-D002" &&
            row.GetProperty("adjustmentType").GetString() == "Add" &&
            row.GetProperty("days").GetDecimal() == 3m &&
            row.GetProperty("newBalance").GetDecimal() == 15m);

        // --- Payroll reports: current-month seeded runs power filters, summaries and exports ---
        var bankTransfer = await GetJsonAsync(acmeClient, "/HRM/BankTransferReport/List?pageSize=500");
        var bankTotal = bankTransfer.GetProperty("totalCount").GetInt32();
        Assert.True(bankTotal > 0, "Expected seeded current-month payroll run lines for the bank transfer report.");
        var bankRows = bankTransfer.GetProperty("items").EnumerateArray().ToList();
        var bankStatus = bankRows[0].GetProperty("status").GetString()!;
        var bankStatusFiltered = await GetJsonAsync(
            acmeClient,
            $"/HRM/BankTransferReport/List?pageSize=500&status={Uri.EscapeDataString(bankStatus)}");
        Assert.True(bankStatusFiltered.GetProperty("totalCount").GetInt32() > 0);
        Assert.All(bankStatusFiltered.GetProperty("items").EnumerateArray(), row =>
            Assert.Equal(bankStatus, row.GetProperty("status").GetString()));

        var bankSummary = await GetJsonAsync(acmeClient, "/HRM/BankTransferReport/Summary");
        Assert.Equal((decimal)bankTotal, SingleMetric(bankSummary, "lines").GetProperty("value").GetDecimal());

        var bankSearch = await GetJsonAsync(acmeClient, "/HRM/BankTransferReport/List?search=ACME-D001");
        Assert.True(bankSearch.GetProperty("totalCount").GetInt32() >= 1);
        Assert.All(bankSearch.GetProperty("items").EnumerateArray(), row =>
            Assert.Equal("ACME-D001", row.GetProperty("employeeNo").GetString()));

        var bankCsv = SplitCsvLines(Encoding.UTF8.GetString(
            await DownloadReportBytesAsync(acmeClient, "HRM.BankTransferReport", "csv", "search=ACME-D001")));
        Assert.Equal(bankSearch.GetProperty("totalCount").GetInt32() + 1, bankCsv.Length);
        Assert.Contains("ACME-D001", bankCsv[1]);

        var payrollCost = await GetJsonAsync(acmeClient, "/HRM/PayrollCostSummaryReport/List?pageSize=50");
        Assert.True(payrollCost.GetProperty("totalCount").GetInt32() > 0);
        var payrollCostRows = payrollCost.GetProperty("items").EnumerateArray().ToList();
        Assert.True(payrollCostRows[0].GetProperty("employees").GetInt32() > 0);
        Assert.True(payrollCostRows[0].GetProperty("employerCost").GetDecimal() > 0m);
        var payrollCostBranch = payrollCostRows[0].GetProperty("branch").GetString()!;
        Assert.NotEqual("Unassigned", payrollCostBranch);

        var costSearch = await GetJsonAsync(
            acmeClient,
            $"/HRM/PayrollCostSummaryReport/List?search={Uri.EscapeDataString(payrollCostBranch)}");
        Assert.True(costSearch.GetProperty("totalCount").GetInt32() > 0);
        Assert.All(costSearch.GetProperty("items").EnumerateArray(), row =>
            Assert.Equal(payrollCostBranch, row.GetProperty("branch").GetString()));

        var costSummary = await GetJsonAsync(acmeClient, "/HRM/PayrollCostSummaryReport/Summary");
        Assert.True(SingleMetric(costSummary, "employees").GetProperty("value").GetDecimal() >= 1m);
        Assert.True(SingleMetric(costSummary, "employerCost").GetProperty("value").GetDecimal() > 0m);

        // --- Tenant isolation: Globex never sees Acme rows, filters or exports ---
        var globexEmployees = await GetJsonAsync(globexClient, "/HRM/EmployeeMasterReport/List?pageSize=50");
        Assert.True(globexEmployees.GetProperty("totalCount").GetInt32() >= 10);
        var globexEmployeeItems = globexEmployees.GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(globexEmployeeItems, row => row.GetProperty("employeeNo").GetString() == "GLBX-D001");
        Assert.DoesNotContain(globexEmployeeItems, row =>
            (row.GetProperty("employeeNo").GetString() ?? string.Empty).StartsWith("ACME-", StringComparison.Ordinal));

        var globexForeignBranch = await GetJsonAsync(
            globexClient,
            $"/HRM/EmployeeMasterReport/List?branchId={acmeBranchId}");
        Assert.Equal(0, globexForeignBranch.GetProperty("totalCount").GetInt32());

        var globexAttendance = await GetJsonAsync(
            globexClient,
            $"/HRM/DailyAttendanceRegisterReport/List?fromDate={attendanceDate}&toDate={attendanceDate}&employeeId={acmeEmployeeId}");
        Assert.Equal(0, globexAttendance.GetProperty("totalCount").GetInt32());

        var globexLeave = await GetJsonAsync(
            globexClient,
            $"/HRM/LeaveUtilizationReport/List?leaveYear=2033&leaveTypeId={leaveTypeId}");
        Assert.Equal(0, globexLeave.GetProperty("totalCount").GetInt32());

        var globexEmployeeXlsx = ReadOpenXmlText(
            await DownloadReportBytesAsync(globexClient, "HRM.EmployeeMasterReport", "xlsx"),
            "xl/worksheets/sheet1.xml");
        Assert.Contains("GLBX-D001", globexEmployeeXlsx);
        Assert.DoesNotContain("ACME-D001", globexEmployeeXlsx);

        // --- Standard tenant user has read access to report pages, APIs and downloads ---
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");
        foreach (var report in reports)
        {
            Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync($"/HRM/{report.Controller}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,
                (await userClient.GetAsync($"/HRM/{report.Controller}/List?pageSize=1")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,
                (await userClient.GetAsync($"/HRM/{report.Controller}/Summary")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,
                (await userClient.GetAsync($"/HRM/{report.Controller}/Lookups")).StatusCode);
        }

        var userCsv = Encoding.UTF8.GetString(
            await DownloadReportBytesAsync(userClient, "HRM.EmployeeMasterReport", "csv"));
        Assert.Contains("ACME-D001", userCsv);

        // --- Host users and anonymous callers are kept out of tenant report pages and APIs ---
        using var hostClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var hostToken = await GetAntiforgeryTokenAsync(hostClient, "/Account/Login");
        await PostLoginAsync(hostClient, hostToken, "host@multiterp.local", "Host@12345", tenantSlug: null);
        foreach (var url in new[]
                 {
                     "/HRM/EmployeeMasterReport",
                     "/HRM/EmployeeMasterReport/List",
                     "/HRM/EmployeeMasterReport/Summary",
                     "/HRM/EmployeeMasterReport/Lookups",
                     "/Reports/Download?report=HRM.EmployeeMasterReport&format=csv"
                 })
        {
            using var forbidden = await hostClient.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
            Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
        }

        using var anonymousClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        foreach (var url in new[]
                 {
                     "/HRM/EmployeeMasterReport",
                     "/HRM/EmployeeMasterReport/List",
                     "/Reports/Download?report=HRM.EmployeeMasterReport&format=csv"
                 })
        {
            using var challenge = await anonymousClient.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
            Assert.Contains("/Account/Login", challenge.Headers.Location?.OriginalString ?? string.Empty);
        }
    }

    [Fact]
    public async Task Benefits_welfare_demo_data_populates_every_page_with_ten_plus_rows_per_tenant()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var endpoints = new[]
        {
            "/HRM/EmployeeBenefitAssignment/List",
            "/HRM/EmployeeBenefitRegister/List",
            "/HRM/BonusSetup/List",
            "/HRM/FestivalBonus/List",
            "/HRM/ProvidentFundSetup/List",
            "/HRM/EmployeePfContribution/List",
            "/HRM/PfStatement/List",
            "/HRM/GratuityPolicySetup/List",
            "/HRM/GratuityCalculation/List",
            "/HRM/GratuitySettlement/List",
            "/HRM/LoanApplication/List",
            "/HRM/LoanApproval/List",
            "/HRM/LoanDisbursement/List",
            "/HRM/LoanRecovery/List",
            "/HRM/InsurancePolicySetup/List",
            "/HRM/EmployeeInsuranceEnrollment/List",
            "/HRM/InsuranceClaim/List",
            "/HRM/MedicalBenefitSetup/List",
            "/HRM/MedicalClaimEntry/List",
            "/HRM/MedicalClaimApproval/List",
            "/HRM/WelfareFundSetup/List",
            "/HRM/EmployeeWelfareRequest/List",
            "/HRM/WelfareAssistanceApproval/List"
        };

        foreach (var endpoint in endpoints)
        {
            using (var acmeJson = JsonDocument.Parse(await acmeClient.GetStringAsync(endpoint)))
            {
                Assert.True(acmeJson.RootElement.GetArrayLength() >= 10,
                    $"Expected 10+ Acme rows from {endpoint}, found {acmeJson.RootElement.GetArrayLength()}.");
            }

            using (var globexJson = JsonDocument.Parse(await globexClient.GetStringAsync(endpoint)))
            {
                Assert.True(globexJson.RootElement.GetArrayLength() >= 10,
                    $"Expected 10+ Globex rows from {endpoint}, found {globexJson.RootElement.GetArrayLength()}.");
            }
        }

        // Lookup endpoints power the filter dropdowns and forms on every page.
        foreach (var lookupsUrl in new[]
                 {
                     "/HRM/EmployeeBenefitAssignment/Lookups",
                     "/HRM/EmployeeBenefitRegister/Lookups",
                     "/HRM/BonusSetup/Lookups",
                     "/HRM/FestivalBonus/Lookups",
                     "/HRM/ProvidentFundSetup/Lookups",
                     "/HRM/EmployeePfContribution/Lookups",
                     "/HRM/PfStatement/Lookups",
                     "/HRM/GratuityPolicySetup/Lookups",
                     "/HRM/GratuityCalculation/Lookups",
                     "/HRM/GratuitySettlement/Lookups",
                     "/HRM/LoanApplication/Lookups",
                     "/HRM/LoanApproval/Lookups",
                     "/HRM/LoanDisbursement/Lookups",
                     "/HRM/LoanRecovery/Lookups",
                     "/HRM/InsurancePolicySetup/Lookups",
                     "/HRM/EmployeeInsuranceEnrollment/Lookups",
                     "/HRM/InsuranceClaim/Lookups",
                     "/HRM/MedicalBenefitSetup/Lookups",
                     "/HRM/MedicalClaimEntry/Lookups",
                     "/HRM/MedicalClaimApproval/Lookups",
                     "/HRM/WelfareFundSetup/Lookups",
                     "/HRM/EmployeeWelfareRequest/Lookups",
                     "/HRM/WelfareAssistanceApproval/Lookups"
                 })
        {
            var lookupsJson = await acmeClient.GetStringAsync(lookupsUrl);
            Assert.Contains("\"employees\"", lookupsJson);
            Assert.Contains("ACME-D001", lookupsJson);
            Assert.DoesNotContain("GLBX-D001", lookupsJson);
        }

        // Tenant isolation: each tenant sees only its own demo benefits, PF and loans.
        var acmeBenefits = await acmeClient.GetStringAsync("/HRM/EmployeeBenefitAssignment/List");
        Assert.Contains("ACME-D001", acmeBenefits);
        Assert.DoesNotContain("GLBX-D001", acmeBenefits);
        var globexBenefits = await globexClient.GetStringAsync("/HRM/EmployeeBenefitAssignment/List");
        Assert.Contains("GLBX-D001", globexBenefits);
        Assert.DoesNotContain("ACME-D001", globexBenefits);

        var acmePf = await acmeClient.GetStringAsync("/HRM/PfStatement/List");
        Assert.Contains("ACME-D001", acmePf);
        Assert.DoesNotContain("GLBX-D001", acmePf);

        var acmeSettlements = await acmeClient.GetStringAsync("/HRM/GratuitySettlement/List");
        Assert.Contains("ACME-D001", acmeSettlements);
        Assert.DoesNotContain("GLBX-D001", acmeSettlements);

        var acmeLoans = await acmeClient.GetStringAsync("/HRM/LoanApplication/List");
        Assert.Contains("ACME-D001", acmeLoans);
        Assert.DoesNotContain("GLBX-D001", acmeLoans);

        var acmeRecoveries = await acmeClient.GetStringAsync("/HRM/LoanRecovery/List");
        Assert.Contains("ACME-D008", acmeRecoveries);
        Assert.DoesNotContain("GLBX-D008", acmeRecoveries);

        // Insurance, medical and welfare demo rows stay isolated per tenant.
        var acmeInsurancePolicies = await acmeClient.GetStringAsync("/HRM/InsurancePolicySetup/List");
        Assert.Contains("INP-001", acmeInsurancePolicies);
        Assert.Contains("INP-001", await globexClient.GetStringAsync("/HRM/InsurancePolicySetup/List"));
        var acmeEnrollments = await acmeClient.GetStringAsync("/HRM/EmployeeInsuranceEnrollment/List");
        Assert.Contains("ACME-D001", acmeEnrollments);
        Assert.DoesNotContain("GLBX-D001", acmeEnrollments);
        var acmeInsuranceClaims = await acmeClient.GetStringAsync("/HRM/InsuranceClaim/List");
        Assert.Contains("ACME-D001", acmeInsuranceClaims);
        Assert.DoesNotContain("GLBX-D001", acmeInsuranceClaims);
        var acmeMedicalBenefits = await acmeClient.GetStringAsync("/HRM/MedicalBenefitSetup/List");
        Assert.Contains("MBP-001", acmeMedicalBenefits);
        var acmeMedicalClaims = await acmeClient.GetStringAsync("/HRM/MedicalClaimEntry/List");
        Assert.Contains("ACME-D001", acmeMedicalClaims);
        Assert.DoesNotContain("GLBX-D001", acmeMedicalClaims);
        var acmeWelfareFunds = await acmeClient.GetStringAsync("/HRM/WelfareFundSetup/List");
        Assert.Contains("WFS-001", acmeWelfareFunds);
        var acmeWelfareRequests = await acmeClient.GetStringAsync("/HRM/EmployeeWelfareRequest/List");
        Assert.Contains("ACME-D001", acmeWelfareRequests);
        Assert.DoesNotContain("GLBX-D001", acmeWelfareRequests);

        // Every new workflow page renders its grid shell and shared controller script.
        var workflowPages = new[]
        {
            new { Route = "/HRM/InsurancePolicySetup", Grid = "InsurancePolicySetupGrid", Page = "insurance-policy-setup" },
            new { Route = "/HRM/EmployeeInsuranceEnrollment", Grid = "EmployeeInsuranceEnrollmentGrid", Page = "employee-insurance-enrollment" },
            new { Route = "/HRM/InsuranceClaim", Grid = "InsuranceClaimGrid", Page = "insurance-claim" },
            new { Route = "/HRM/MedicalBenefitSetup", Grid = "MedicalBenefitSetupGrid", Page = "medical-benefit-setup" },
            new { Route = "/HRM/MedicalClaimEntry", Grid = "MedicalClaimEntryGrid", Page = "medical-claim-entry" },
            new { Route = "/HRM/MedicalClaimApproval", Grid = "MedicalClaimApprovalGrid", Page = "medical-claim-approval" },
            new { Route = "/HRM/WelfareFundSetup", Grid = "WelfareFundSetupGrid", Page = "welfare-fund-setup" },
            new { Route = "/HRM/EmployeeWelfareRequest", Grid = "EmployeeWelfareRequestGrid", Page = "employee-welfare-request" },
            new { Route = "/HRM/WelfareAssistanceApproval", Grid = "WelfareAssistanceApprovalGrid", Page = "welfare-assistance-approval" }
        };
        foreach (var page in workflowPages)
        {
            var html = await acmeClient.GetStringAsync(page.Route);
            Assert.Contains($"data-bw-page=\"{page.Page}\"", html);
            Assert.Contains($"id=\"{page.Grid}\"", html);
            Assert.Contains("src=\"/js/HRM/BenefitsWelfareExtended.js", html);
        }

        var sharedScript = await acmeClient.GetStringAsync("/js/HRM/BenefitsWelfareExtended.js");
        Assert.Contains("window.initGrid", sharedScript);
        Assert.Contains("insurance-policy-setup", sharedScript);
        Assert.Contains("welfare-assistance-approval", sharedScript);
    }

    [Fact]
    public async Task Tenant_admin_can_manage_benefits_welfare_setups_workflows_and_loans()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/EmployeeBenefitAssignment");
        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var today = DateTime.UtcNow.Date;
        var todayText = today.ToString("yyyy-MM-dd");

        FormUrlEncodedContent Form(Dictionary<string, string> values)
        {
            values["__RequestVerificationToken"] = token;
            return new FormUrlEncodedContent(values);
        }

        async Task<JsonElement> ExpectDataAsync(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK,
                $"Expected 200 but received {(int)response.StatusCode}: {body}");
            using var document = JsonDocument.Parse(body);
            Assert.True(document.RootElement.GetProperty("success").GetBoolean());
            return document.RootElement.GetProperty("data").Clone();
        }

        async Task ExpectBadRequestAsync(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest,
                $"Expected 400 but received {(int)response.StatusCode}: {body}");
            using var document = JsonDocument.Parse(body);
            Assert.False(document.RootElement.GetProperty("success").GetBoolean());
        }

        // --- Shared lookups: seeded demo employee and first branch ---
        using var lookupsDocument = JsonDocument.Parse(
            await adminClient.GetStringAsync("/HRM/EmployeeBenefitAssignment/Lookups"));
        var lookups = lookupsDocument.RootElement;
        var demoEmployee = lookups.GetProperty("employees").EnumerateArray()
            .First(x => x.GetProperty("employeeNo").GetString() == "ACME-D001");
        var employeeId = demoEmployee.GetProperty("id").GetGuid();
        var branchId = demoEmployee.TryGetProperty("branchId", out var branchElement) &&
                       branchElement.ValueKind == JsonValueKind.String
            ? branchElement.GetString() ?? string.Empty
            : string.Empty;
        var bonusSetupId = lookups.GetProperty("bonusSetups")[0].GetProperty("id").GetGuid();
        var pfSetupId = lookups.GetProperty("pfSetups")[0].GetProperty("id").GetGuid();

        // ================= 1.1 Employee Benefit Assignment =================
        var benefitCode = $"TST{tag}";
        var benefitCreate = await adminClient.PostAsync("/HRM/EmployeeBenefitAssignment/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["BenefitName"] = $"Tag Wellness {tag}",
                ["BenefitCode"] = benefitCode,
                ["BenefitType"] = "Wellness",
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["EffectiveTo"] = today.AddMonths(12).ToString("yyyy-MM-dd"),
                ["EmployerContribution"] = "120.50",
                ["EmployeeContribution"] = "45.25",
                ["CoverageAmount"] = "5000",
                ["Status"] = "Active",
                ["Remarks"] = $"Automated benefit {tag}"
            }));
        var benefitData = await ExpectDataAsync(benefitCreate);
        var benefitId = benefitData.GetProperty("id").GetGuid();
        Assert.Equal(benefitCode, benefitData.GetProperty("benefitCode").GetString());
        Assert.Equal("Active", benefitData.GetProperty("status").GetString());
        Assert.Equal(5000m, benefitData.GetProperty("coverageAmount").GetDecimal());

        Assert.Contains(benefitId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/EmployeeBenefitAssignment/List?search={benefitCode}"));
        Assert.Contains(benefitId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/EmployeeBenefitRegister/List?search={benefitCode}"));

        var benefitUpdate = await adminClient.PostAsync($"/HRM/EmployeeBenefitAssignment/Update/{benefitId}",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["BenefitName"] = $"Tag Wellness Updated {tag}",
                ["BenefitCode"] = benefitCode,
                ["BenefitType"] = "Wellness",
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["EffectiveTo"] = today.AddMonths(12).ToString("yyyy-MM-dd"),
                ["EmployerContribution"] = "130",
                ["EmployeeContribution"] = "45.25",
                ["CoverageAmount"] = "6500",
                ["Status"] = "Inactive",
                ["Remarks"] = $"Automated benefit updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, benefitUpdate.StatusCode);
        var updatedBenefitList = await adminClient.GetStringAsync(
            $"/HRM/EmployeeBenefitRegister/List?status=Inactive&search=Tag%20Wellness%20Updated%20{tag}");
        Assert.Contains(benefitId.ToString(), updatedBenefitList);
        Assert.Contains("6500", updatedBenefitList);

        // Duplicate employee + benefit code is rejected.
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/EmployeeBenefitAssignment/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BenefitName"] = "Duplicate",
                ["BenefitCode"] = benefitCode,
                ["BenefitType"] = "Wellness",
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["Status"] = "Active"
            })));

        var benefitDelete = await adminClient.PostAsync($"/HRM/EmployeeBenefitAssignment/Delete/{benefitId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, benefitDelete.StatusCode);
        Assert.DoesNotContain(benefitId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/EmployeeBenefitAssignment/List?search={benefitCode}"));

        // ================= 2.1 Bonus Setup =================
        var bonusCode = $"BN{tag}";
        var bonusCreate = await adminClient.PostAsync("/HRM/BonusSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Bonus {tag}",
                ["Code"] = bonusCode,
                ["BonusType"] = "Festival Bonus",
                ["CalculationType"] = "Percentage",
                ["Amount"] = "0",
                ["Percentage"] = "25",
                ["PercentageBase"] = "Basic Salary",
                ["EligibilityMonths"] = "6",
                ["IsTaxable"] = "true",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated bonus setup {tag}"
            }));
        var bonusData = await ExpectDataAsync(bonusCreate);
        var setupId = bonusData.GetProperty("id").GetGuid();
        Assert.Equal(bonusCode, bonusData.GetProperty("code").GetString());
        Assert.Equal(25m, bonusData.GetProperty("percentage").GetDecimal());

        var bonusUpdate = await adminClient.PostAsync($"/HRM/BonusSetup/Update/{setupId}",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Bonus Updated {tag}",
                ["Code"] = bonusCode,
                ["BonusType"] = "Festival Bonus",
                ["CalculationType"] = "Percentage",
                ["Amount"] = "0",
                ["Percentage"] = "30",
                ["PercentageBase"] = "Gross Salary",
                ["EligibilityMonths"] = "6",
                ["IsTaxable"] = "false",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated bonus setup updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, bonusUpdate.StatusCode);
        Assert.Contains($"Tag Bonus Updated {tag}", await adminClient.GetStringAsync("/HRM/BonusSetup/List"));

        var bonusDelete = await adminClient.PostAsync($"/HRM/BonusSetup/Delete/{setupId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, bonusDelete.StatusCode);
        Assert.DoesNotContain($"Tag Bonus Updated {tag}", await adminClient.GetStringAsync("/HRM/BonusSetup/List"));

        // ================= 2.2 Festival Bonus =================
        const int bonusYear = 2029;
        var festivalName = $"TagFestival{tag}";
        var festivalCreate = await adminClient.PostAsync("/HRM/FestivalBonus/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["BonusSetupId"] = bonusSetupId.ToString(),
                ["FestivalName"] = festivalName,
                ["BonusYear"] = bonusYear.ToString(),
                ["BasicSalary"] = "4000",
                ["BonusAmount"] = "2000",
                ["Remarks"] = $"Automated festival bonus {tag}"
            }));
        var festivalData = await ExpectDataAsync(festivalCreate);
        var festivalId = festivalData.GetProperty("id").GetGuid();
        Assert.Equal("Pending", festivalData.GetProperty("status").GetString());
        Assert.Equal(2000m, festivalData.GetProperty("bonusAmount").GetDecimal());

        Assert.Contains(festivalId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/FestivalBonus/List?bonusYear={bonusYear}&employeeId={employeeId}&status=Pending"));

        var approvedFestival = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/FestivalBonus/Approve/{festivalId}",
            Form(new Dictionary<string, string>())));
        Assert.Equal("Approved", approvedFestival.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, approvedFestival.GetProperty("approvedAt").ValueKind);

        var paidFestival = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/FestivalBonus/MarkPaid/{festivalId}",
            Form(new Dictionary<string, string>())));
        Assert.Equal("Paid", paidFestival.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, paidFestival.GetProperty("paymentDate").ValueKind);

        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/FestivalBonus/MarkPaid/{festivalId}",
            Form(new Dictionary<string, string>())));
        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/FestivalBonus/Update/{festivalId}",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["FestivalName"] = festivalName,
                ["BonusYear"] = bonusYear.ToString(),
                ["BasicSalary"] = "4000",
                ["BonusAmount"] = "2500"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/FestivalBonus/Delete/{festivalId}",
            Form(new Dictionary<string, string>())));

        // Duplicate employee + festival + year is rejected.
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/FestivalBonus/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["FestivalName"] = festivalName,
                ["BonusYear"] = bonusYear.ToString(),
                ["BasicSalary"] = "4000",
                ["BonusAmount"] = "1000"
            })));

        var festival2Data = await ExpectDataAsync(await adminClient.PostAsync("/HRM/FestivalBonus/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["FestivalName"] = $"TagFestival2{tag}",
                ["BonusYear"] = bonusYear.ToString(),
                ["BasicSalary"] = "4000",
                ["BonusAmount"] = "1500"
            })));
        var festival2Id = festival2Data.GetProperty("id").GetGuid();
        var festival2Update = await adminClient.PostAsync($"/HRM/FestivalBonus/Update/{festival2Id}",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["FestivalName"] = $"TagFestival2Updated{tag}",
                ["BonusYear"] = bonusYear.ToString(),
                ["BasicSalary"] = "4000",
                ["BonusAmount"] = "1750",
                ["Remarks"] = "Updated pending festival bonus"
            }));
        Assert.Equal(HttpStatusCode.OK, festival2Update.StatusCode);
        var festival2List = await adminClient.GetStringAsync(
            $"/HRM/FestivalBonus/List?bonusYear={bonusYear}&employeeId={employeeId}&status=Pending");
        Assert.Contains(festival2Id.ToString(), festival2List);
        Assert.Contains($"TagFestival2Updated{tag}", festival2List);
        var festival2Delete = await adminClient.PostAsync($"/HRM/FestivalBonus/Delete/{festival2Id}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, festival2Delete.StatusCode);
        Assert.DoesNotContain(festival2Id.ToString(), await adminClient.GetStringAsync(
            $"/HRM/FestivalBonus/List?bonusYear={bonusYear}&employeeId={employeeId}"));

        // ================= 3.1 Provident Fund Setup =================
        var pfCode = $"PF{tag}";
        var pfData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/ProvidentFundSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag PF {tag}",
                ["Code"] = pfCode,
                ["EmployeeContributionPercent"] = "10",
                ["EmployerContributionPercent"] = "12",
                ["ContributionBase"] = "Basic Salary",
                ["InterestRatePercent"] = "6.5",
                ["EligibilityMonths"] = "3",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated PF setup {tag}"
            })));
        var pfSetupCreatedId = pfData.GetProperty("id").GetGuid();
        Assert.Equal(pfCode, pfData.GetProperty("code").GetString());
        Assert.Equal(10m, pfData.GetProperty("employeeContributionPercent").GetDecimal());

        var pfUpdate = await adminClient.PostAsync($"/HRM/ProvidentFundSetup/Update/{pfSetupCreatedId}",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag PF Updated {tag}",
                ["Code"] = pfCode,
                ["EmployeeContributionPercent"] = "11",
                ["EmployerContributionPercent"] = "13",
                ["ContributionBase"] = "Gross Salary",
                ["InterestRatePercent"] = "7",
                ["EligibilityMonths"] = "6",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated PF setup updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, pfUpdate.StatusCode);
        Assert.Contains($"Tag PF Updated {tag}", await adminClient.GetStringAsync("/HRM/ProvidentFundSetup/List"));

        var pfDelete = await adminClient.PostAsync($"/HRM/ProvidentFundSetup/Delete/{pfSetupCreatedId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, pfDelete.StatusCode);
        Assert.DoesNotContain($"Tag PF Updated {tag}", await adminClient.GetStringAsync("/HRM/ProvidentFundSetup/List"));

        // ================= 3.2 Employee PF Contribution & 3.3 PF Statement =================
        const int pfYear = 2029;
        const int pfMonth = 3;
        var pfContributionData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/EmployeePfContribution/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["ProvidentFundSetupId"] = pfSetupId.ToString(),
                ["PayYear"] = pfYear.ToString(),
                ["PayMonth"] = pfMonth.ToString(),
                ["BasicSalary"] = "4000",
                ["InterestAmount"] = "100",
                ["Status"] = "Posted",
                ["Remarks"] = $"Automated PF contribution {tag}"
            })));
        var pfContributionId = pfContributionData.GetProperty("id").GetGuid();
        Assert.Equal("Posted", pfContributionData.GetProperty("status").GetString());
        Assert.Equal(4000m, pfContributionData.GetProperty("basicSalary").GetDecimal());
        Assert.True(pfContributionData.GetProperty("employeeContribution").GetDecimal() > 0m);
        Assert.True(pfContributionData.GetProperty("employerContribution").GetDecimal() > 0m);

        Assert.Contains(pfContributionId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/EmployeePfContribution/List?payYear={pfYear}&payMonth={pfMonth}&employeeId={employeeId}"));
        Assert.Contains(pfContributionId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/PfStatement/List?payYear={pfYear}&employeeId={employeeId}"));

        // Duplicate employee + pay period is rejected.
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/EmployeePfContribution/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["PayYear"] = pfYear.ToString(),
                ["PayMonth"] = pfMonth.ToString(),
                ["BasicSalary"] = "4000",
                ["Status"] = "Posted"
            })));

        var pfContributionUpdate = await adminClient.PostAsync(
            $"/HRM/EmployeePfContribution/Update/{pfContributionId}",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["ProvidentFundSetupId"] = pfSetupId.ToString(),
                ["PayYear"] = pfYear.ToString(),
                ["PayMonth"] = pfMonth.ToString(),
                ["BasicSalary"] = "4200",
                ["InterestAmount"] = "150",
                ["Status"] = "Draft",
                ["Remarks"] = $"Automated PF contribution updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, pfContributionUpdate.StatusCode);
        var draftPfList = await adminClient.GetStringAsync(
            $"/HRM/EmployeePfContribution/List?payYear={pfYear}&employeeId={employeeId}&status=Draft");
        Assert.Contains(pfContributionId.ToString(), draftPfList);
        Assert.Contains("4200", draftPfList);

        var pfContributionDelete = await adminClient.PostAsync(
            $"/HRM/EmployeePfContribution/Delete/{pfContributionId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, pfContributionDelete.StatusCode);
        Assert.DoesNotContain(pfContributionId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/EmployeePfContribution/List?payYear={pfYear}&employeeId={employeeId}"));

        // ================= 4.1 Gratuity Policy Setup =================
        var policyCode = $"GP{tag}";
        var policyData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/GratuityPolicySetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Gratuity Policy {tag}",
                ["Code"] = policyCode,
                ["GratuityDaysPerYear"] = "15",
                ["WorkingDaysPerMonth"] = "26",
                ["EligibilityYears"] = "1",
                ["MaximumAmount"] = "0",
                ["CalculationBase"] = "Last Drawn Salary",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated gratuity policy {tag}"
            })));
        var policyId = policyData.GetProperty("id").GetGuid();
        Assert.Equal(policyCode, policyData.GetProperty("code").GetString());
        Assert.Equal(15m, policyData.GetProperty("gratuityDaysPerYear").GetDecimal());

        var policyUpdate = await adminClient.PostAsync($"/HRM/GratuityPolicySetup/Update/{policyId}",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Gratuity Policy Updated {tag}",
                ["Code"] = policyCode,
                ["GratuityDaysPerYear"] = "15",
                ["WorkingDaysPerMonth"] = "26",
                ["EligibilityYears"] = "1",
                ["MaximumAmount"] = "0",
                ["CalculationBase"] = "Last Drawn Salary",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated gratuity policy updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, policyUpdate.StatusCode);
        Assert.Contains($"Tag Gratuity Policy Updated {tag}",
            await adminClient.GetStringAsync("/HRM/GratuityPolicySetup/List"));

        // ================= 4.2 Gratuity Calculation =================
        var calculationData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/GratuityCalculation/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["GratuityPolicySetupId"] = policyId.ToString(),
                ["JoinDate"] = today.AddYears(-3).ToString("yyyy-MM-dd"),
                ["CalculationDate"] = todayText,
                ["LastBasicSalary"] = "5200",
                ["Remarks"] = $"Automated gratuity calculation {tag}"
            })));
        var calculationId = calculationData.GetProperty("id").GetGuid();
        Assert.Equal("Calculated", calculationData.GetProperty("status").GetString());
        Assert.True(calculationData.GetProperty("yearsOfService").GetDecimal() >= 2.9m);
        Assert.True(calculationData.GetProperty("gratuityAmount").GetDecimal() > 5000m);

        Assert.Contains(calculationId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/GratuityCalculation/List?employeeId={employeeId}&status=Calculated"));

        var approvedCalculation = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/GratuityCalculation/Approve/{calculationId}",
            Form(new Dictionary<string, string>())));
        Assert.Equal("Approved", approvedCalculation.GetProperty("status").GetString());

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/GratuityCalculation/Update/{calculationId}",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["GratuityPolicySetupId"] = policyId.ToString(),
                ["JoinDate"] = today.AddYears(-3).ToString("yyyy-MM-dd"),
                ["CalculationDate"] = todayText,
                ["LastBasicSalary"] = "6000"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/GratuityCalculation/Delete/{calculationId}",
            Form(new Dictionary<string, string>())));

        var secondCalculationData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/GratuityCalculation/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["GratuityPolicySetupId"] = policyId.ToString(),
                ["JoinDate"] = today.AddYears(-2).ToString("yyyy-MM-dd"),
                ["CalculationDate"] = todayText,
                ["LastBasicSalary"] = "4000",
                ["Remarks"] = $"Second gratuity calculation {tag}"
            })));
        var secondCalculationId = secondCalculationData.GetProperty("id").GetGuid();
        var secondCalculationUpdate = await adminClient.PostAsync(
            $"/HRM/GratuityCalculation/Update/{secondCalculationId}",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["GratuityPolicySetupId"] = policyId.ToString(),
                ["JoinDate"] = today.AddYears(-4).ToString("yyyy-MM-dd"),
                ["CalculationDate"] = todayText,
                ["LastBasicSalary"] = "6000",
                ["Remarks"] = $"Second gratuity calculation updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, secondCalculationUpdate.StatusCode);
        var secondCalcList = await adminClient.GetStringAsync(
            $"/HRM/GratuityCalculation/List?employeeId={employeeId}&status=Calculated");
        Assert.Contains(secondCalculationId.ToString(), secondCalcList);
        Assert.Contains("6000", secondCalcList);
        var secondCalculationDelete = await adminClient.PostAsync(
            $"/HRM/GratuityCalculation/Delete/{secondCalculationId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, secondCalculationDelete.StatusCode);
        Assert.DoesNotContain(secondCalculationId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/GratuityCalculation/List?employeeId={employeeId}"));

        // ================= 4.3 Gratuity Settlement =================
        var settlementData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/GratuitySettlement/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["GratuityCalculationId"] = calculationId.ToString(),
                ["SettlementDate"] = todayText,
                ["SettledAmount"] = "9000",
                ["PaymentMethod"] = "Bank Transfer",
                ["ReferenceNo"] = $"GS-{tag}",
                ["Remarks"] = $"Automated gratuity settlement {tag}"
            })));
        var settlementId = settlementData.GetProperty("id").GetGuid();
        Assert.Equal("Pending", settlementData.GetProperty("status").GetString());
        Assert.Equal(9000m, settlementData.GetProperty("settledAmount").GetDecimal());

        Assert.Contains(settlementId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/GratuitySettlement/List?employeeId={employeeId}&status=Pending"));

        var settledData = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/GratuitySettlement/Settle/{settlementId}",
            Form(new Dictionary<string, string>())));
        Assert.Equal("Settled", settledData.GetProperty("status").GetString());

        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/GratuitySettlement/Settle/{settlementId}",
            Form(new Dictionary<string, string>())));
        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/GratuitySettlement/Delete/{settlementId}",
            Form(new Dictionary<string, string>())));

        var secondSettlementData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/GratuitySettlement/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["SettlementDate"] = todayText,
                ["SettledAmount"] = "9500",
                ["PaymentMethod"] = "Cheque",
                ["ReferenceNo"] = $"GS2-{tag}"
            })));
        var secondSettlementId = secondSettlementData.GetProperty("id").GetGuid();
        var secondSettlementUpdate = await adminClient.PostAsync(
            $"/HRM/GratuitySettlement/Update/{secondSettlementId}",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["SettlementDate"] = todayText,
                ["SettledAmount"] = "9750",
                ["PaymentMethod"] = "Cash",
                ["ReferenceNo"] = $"GS2U-{tag}",
                ["Remarks"] = "Updated pending settlement"
            }));
        Assert.Equal(HttpStatusCode.OK, secondSettlementUpdate.StatusCode);
        var secondSettlementList = await adminClient.GetStringAsync(
            $"/HRM/GratuitySettlement/List?employeeId={employeeId}&status=Pending");
        Assert.Contains(secondSettlementId.ToString(), secondSettlementList);
        Assert.Contains($"GS2U-{tag}", secondSettlementList);
        var secondSettlementDelete = await adminClient.PostAsync(
            $"/HRM/GratuitySettlement/Delete/{secondSettlementId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, secondSettlementDelete.StatusCode);
        Assert.DoesNotContain(secondSettlementId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/GratuitySettlement/List?employeeId={employeeId}"));

        // ================= 5.1 - 5.4 Employee Loan Management =================
        async Task<JsonElement> GetLoanAsync(Guid id)
        {
            var rows = await ReadJsonArrayAsync(adminClient, "/HRM/LoanApplication/List");
            return rows.Single(x => x.GetProperty("id").GetGuid() == id);
        }

        var loanNo = $"TST-{tag}";
        var loanData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/LoanApplication/Create",
            Form(new Dictionary<string, string>
            {
                ["LoanNo"] = loanNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["LoanType"] = "Personal",
                ["LoanAmount"] = "13200",
                ["InstallmentCount"] = "12",
                ["InterestRatePercent"] = "10",
                ["Purpose"] = $"Automated loan workflow {tag}",
                ["ApplicationDate"] = todayText,
                ["Remarks"] = $"Automated loan {tag}"
            })));
        var loanId = loanData.GetProperty("id").GetGuid();
        Assert.Equal(loanNo, loanData.GetProperty("loanNo").GetString());
        Assert.Equal("Pending", loanData.GetProperty("status").GetString());
        Assert.Equal(1210m, loanData.GetProperty("monthlyInstallment").GetDecimal());
        Assert.Equal(0m, loanData.GetProperty("outstandingAmount").GetDecimal());

        Assert.Contains(loanId.ToString(), await adminClient.GetStringAsync(
            "/HRM/LoanApplication/List?status=Pending&loanType=Personal"));

        var loanUpdate = await adminClient.PostAsync($"/HRM/LoanApplication/Update/{loanId}",
            Form(new Dictionary<string, string>
            {
                ["LoanNo"] = loanNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["LoanType"] = "Personal",
                ["LoanAmount"] = "12000",
                ["InstallmentCount"] = "12",
                ["InterestRatePercent"] = "10",
                ["Purpose"] = $"Updated loan workflow {tag}",
                ["ApplicationDate"] = todayText,
                ["Remarks"] = $"Automated loan updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, loanUpdate.StatusCode);
        var updatedLoan = await GetLoanAsync(loanId);
        Assert.Equal(1100m, updatedLoan.GetProperty("monthlyInstallment").GetDecimal());
        Assert.Equal($"Updated loan workflow {tag}", updatedLoan.GetProperty("purpose").GetString());

        Assert.Contains(loanId.ToString(), await adminClient.GetStringAsync("/HRM/LoanApproval/List?status=Pending"));
        var approvedLoan = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/LoanApproval/Approve?id={loanId}",
            Form(new Dictionary<string, string>
            {
                ["Remarks"] = $"Approved by automated test {tag}"
            })));
        Assert.Equal("Approved", approvedLoan.GetProperty("status").GetString());
        Assert.Equal($"Approved by automated test {tag}", approvedLoan.GetProperty("approvalRemarks").GetString());
        Assert.NotEqual(JsonValueKind.Null, approvedLoan.GetProperty("approvedAt").ValueKind);

        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/LoanApproval/Approve?id={loanId}",
            Form(new Dictionary<string, string> { ["Remarks"] = "Second approval" })));

        Assert.Contains(loanId.ToString(), await adminClient.GetStringAsync("/HRM/LoanDisbursement/List?status=Approved"));
        var disbursedLoan = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/LoanDisbursement/Disburse?id={loanId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Bank Transfer",
                ["ReferenceNo"] = $"DISB-{tag}",
                ["Remarks"] = $"Disbursed by automated test {tag}"
            })));
        Assert.Equal("Disbursed", disbursedLoan.GetProperty("status").GetString());
        Assert.Equal(13200m, disbursedLoan.GetProperty("outstandingAmount").GetDecimal());
        Assert.Equal(0m, disbursedLoan.GetProperty("totalRecovered").GetDecimal());
        Assert.Equal("Bank Transfer", disbursedLoan.GetProperty("paymentMethod").GetString());
        Assert.Equal($"DISB-{tag}", disbursedLoan.GetProperty("disbursementReference").GetString());

        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/LoanDisbursement/Disburse?id={loanId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Cash",
                ["ReferenceNo"] = "AGAIN"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/LoanApplication/Delete/{loanId}",
            Form(new Dictionary<string, string>())));

        // Recoveries: overpayment is rejected, partial recovery updates the loan, full recovery closes it.
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/LoanRecovery/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeLoanApplicationId"] = loanId.ToString(),
                ["RecoveryDate"] = todayText,
                ["Amount"] = "13200.01",
                ["Mode"] = "Salary Deduction"
            })));

        var recovery1Data = await ExpectDataAsync(await adminClient.PostAsync("/HRM/LoanRecovery/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeLoanApplicationId"] = loanId.ToString(),
                ["RecoveryDate"] = todayText,
                ["Amount"] = "1200",
                ["Mode"] = "Salary Deduction",
                ["Remarks"] = $"Automated recovery 1 {tag}"
            })));
        var recovery1Id = recovery1Data.GetProperty("id").GetGuid();
        Assert.Equal(1, recovery1Data.GetProperty("installmentNo").GetInt32());
        Assert.Equal(1200m, recovery1Data.GetProperty("amount").GetDecimal());
        Assert.Equal("Recovered", recovery1Data.GetProperty("status").GetString());

        var partiallyRecoveredLoan = await GetLoanAsync(loanId);
        Assert.Equal("Disbursed", partiallyRecoveredLoan.GetProperty("status").GetString());
        Assert.Equal(1200m, partiallyRecoveredLoan.GetProperty("totalRecovered").GetDecimal());
        Assert.Equal(12000m, partiallyRecoveredLoan.GetProperty("outstandingAmount").GetDecimal());

        var recovery2Data = await ExpectDataAsync(await adminClient.PostAsync("/HRM/LoanRecovery/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeLoanApplicationId"] = loanId.ToString(),
                ["RecoveryDate"] = todayText,
                ["Amount"] = "12000",
                ["Mode"] = "Bank Transfer",
                ["Remarks"] = $"Automated recovery 2 {tag}"
            })));
        var recovery2Id = recovery2Data.GetProperty("id").GetGuid();
        Assert.Equal(2, recovery2Data.GetProperty("installmentNo").GetInt32());

        var closedLoan = await GetLoanAsync(loanId);
        Assert.Equal("Closed", closedLoan.GetProperty("status").GetString());
        Assert.Equal(13200m, closedLoan.GetProperty("totalRecovered").GetDecimal());
        Assert.Equal(0m, closedLoan.GetProperty("outstandingAmount").GetDecimal());

        Assert.Contains(recovery1Id.ToString(), await adminClient.GetStringAsync(
            $"/HRM/LoanRecovery/List?loanId={loanId}"));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/LoanRecovery/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeLoanApplicationId"] = loanId.ToString(),
                ["RecoveryDate"] = todayText,
                ["Amount"] = "1",
                ["Mode"] = "Cash"
            })));

        // Deleting a recovery re-opens the loan and recalculates totals.
        var deleteRecovery1 = await adminClient.PostAsync($"/HRM/LoanRecovery/Delete/{recovery1Id}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, deleteRecovery1.StatusCode);
        var reopenedLoan = await GetLoanAsync(loanId);
        Assert.Equal("Disbursed", reopenedLoan.GetProperty("status").GetString());
        Assert.Equal(12000m, reopenedLoan.GetProperty("totalRecovered").GetDecimal());
        Assert.Equal(1200m, reopenedLoan.GetProperty("outstandingAmount").GetDecimal());

        var deleteRecovery2 = await adminClient.PostAsync($"/HRM/LoanRecovery/Delete/{recovery2Id}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, deleteRecovery2.StatusCode);
        var resetLoan = await GetLoanAsync(loanId);
        Assert.Equal("Disbursed", resetLoan.GetProperty("status").GetString());
        Assert.Equal(0m, resetLoan.GetProperty("totalRecovered").GetDecimal());
        Assert.Equal(13200m, resetLoan.GetProperty("outstandingAmount").GetDecimal());

        // Rejected loan cannot be disbursed and can be deleted.
        var loan2Data = await ExpectDataAsync(await adminClient.PostAsync("/HRM/LoanApplication/Create",
            Form(new Dictionary<string, string>
            {
                ["LoanNo"] = $"TST2-{tag}",
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["LoanType"] = "Medical",
                ["LoanAmount"] = "3000",
                ["InstallmentCount"] = "6",
                ["InterestRatePercent"] = "0",
                ["Purpose"] = $"Automated rejected loan {tag}",
                ["ApplicationDate"] = todayText
            })));
        var loan2Id = loan2Data.GetProperty("id").GetGuid();
        var rejectedLoan = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/LoanApproval/Reject?id={loan2Id}",
            Form(new Dictionary<string, string> { ["Remarks"] = "Rejected by automated test" })));
        Assert.Equal("Rejected", rejectedLoan.GetProperty("status").GetString());

        await ExpectBadRequestAsync(await adminClient.PostAsync($"/HRM/LoanDisbursement/Disburse?id={loan2Id}",
            Form(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Cash",
                ["ReferenceNo"] = "REJECTED"
            })));
        var loan2Delete = await adminClient.PostAsync($"/HRM/LoanApplication/Delete/{loan2Id}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, loan2Delete.StatusCode);
        Assert.DoesNotContain(loan2Id.ToString(), await adminClient.GetStringAsync("/HRM/LoanApplication/List"));

        // ================= Standard user: read-only across all 14 pages =================
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var page in new[]
                 {
                     "/HRM/EmployeeBenefitAssignment",
                     "/HRM/EmployeeBenefitRegister",
                     "/HRM/BonusSetup",
                     "/HRM/FestivalBonus",
                     "/HRM/ProvidentFundSetup",
                     "/HRM/EmployeePfContribution",
                     "/HRM/PfStatement",
                     "/HRM/GratuityPolicySetup",
                     "/HRM/GratuityCalculation",
                     "/HRM/GratuitySettlement",
                     "/HRM/LoanApplication",
                     "/HRM/LoanApproval",
                     "/HRM/LoanDisbursement",
                     "/HRM/LoanRecovery"
                 })
        {
            var pageResponse = await userClient.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
            var pageHtml = await pageResponse.Content.ReadAsStringAsync();
            Assert.Contains("data-bw-page=", pageHtml);
            Assert.DoesNotContain("data-can-create=\"true\"", pageHtml);
            Assert.DoesNotContain("data-can-update=\"true\"", pageHtml);
            Assert.DoesNotContain("data-can-delete=\"true\"", pageHtml);
        }

        foreach (var listUrl in new[]
                 {
                     "/HRM/EmployeeBenefitAssignment/List",
                     "/HRM/EmployeeBenefitRegister/List",
                     "/HRM/BonusSetup/List",
                     "/HRM/FestivalBonus/List",
                     "/HRM/ProvidentFundSetup/List",
                     "/HRM/EmployeePfContribution/List",
                     "/HRM/PfStatement/List",
                     "/HRM/GratuityPolicySetup/List",
                     "/HRM/GratuityCalculation/List",
                     "/HRM/GratuitySettlement/List",
                     "/HRM/LoanApplication/List",
                     "/HRM/LoanApproval/List",
                     "/HRM/LoanDisbursement/List",
                     "/HRM/LoanRecovery/List"
                 })
        {
            Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync(listUrl)).StatusCode);
        }

        var userToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/LoanRecovery");
        foreach (var forbiddenPost in new[]
                 {
                     ("/HRM/EmployeeBenefitAssignment/Create", "EmployeeId"),
                     ("/HRM/BonusSetup/Create", "Name"),
                     ("/HRM/FestivalBonus/Approve/" + festivalId, (string?)null),
                     ("/HRM/ProvidentFundSetup/Create", "Name"),
                     ("/HRM/EmployeePfContribution/Create", "EmployeeId"),
                     ("/HRM/GratuityPolicySetup/Create", "Name"),
                     ("/HRM/GratuityCalculation/Approve/" + calculationId, (string?)null),
                     ("/HRM/GratuitySettlement/Settle/" + settlementId, (string?)null),
                     ("/HRM/LoanApplication/Create", "EmployeeId"),
                     ("/HRM/LoanApproval/Approve?id=" + loanId, "Remarks"),
                     ("/HRM/LoanDisbursement/Disburse?id=" + loanId, "PaymentMethod"),
                     ("/HRM/LoanRecovery/Create", "EmployeeLoanApplicationId")
                 })
        {
            var form = new Dictionary<string, string> { ["__RequestVerificationToken"] = userToken };
            if (forbiddenPost.Item2 is not null)
            {
                form[forbiddenPost.Item2] = "Unauthorized";
            }

            var forbidden = await userClient.PostAsync(forbiddenPost.Item1, new FormUrlEncodedContent(form));
            Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
            Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
        }

        // ================= Tenant isolation (Globex cannot see or mutate Acme records) =================
        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLoginToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLoginToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        Assert.DoesNotContain($"Updated loan workflow {tag}", await globexClient.GetStringAsync("/HRM/LoanApplication/List"));
        Assert.DoesNotContain($"Updated loan workflow {tag}", await globexClient.GetStringAsync("/HRM/LoanApproval/List"));
        Assert.DoesNotContain($"DISB-{tag}", await globexClient.GetStringAsync("/HRM/LoanDisbursement/List"));
        Assert.DoesNotContain($"Tag Gratuity Policy Updated {tag}", await globexClient.GetStringAsync("/HRM/GratuityPolicySetup/List"));
        Assert.DoesNotContain($"Automated gratuity calculation {tag}", await globexClient.GetStringAsync("/HRM/GratuityCalculation/List"));
        Assert.DoesNotContain($"GS-{tag}", await globexClient.GetStringAsync("/HRM/GratuitySettlement/List"));
        Assert.DoesNotContain($"TagFestival{tag}", await globexClient.GetStringAsync("/HRM/FestivalBonus/List"));
        Assert.DoesNotContain(loanId.ToString(), await globexClient.GetStringAsync("/HRM/LoanRecovery/List"));

        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/HRM/GratuityPolicySetup");
        var foreignUpdate = await globexClient.PostAsync($"/HRM/GratuityPolicySetup/Update/{policyId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = $"Hijack {tag}",
                ["Code"] = policyCode,
                ["GratuityDaysPerYear"] = "15",
                ["WorkingDaysPerMonth"] = "26",
                ["EligibilityYears"] = "1",
                ["MaximumAmount"] = "0",
                ["CalculationBase"] = "Last Drawn Salary",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignUpdate.StatusCode);
        var foreignDelete = await globexClient.PostAsync($"/HRM/GratuityPolicySetup/Delete/{policyId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignDelete.StatusCode);
        var foreignDisburse = await globexClient.PostAsync($"/HRM/LoanDisbursement/Disburse?id={loanId}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Cash",
                ["ReferenceNo"] = "FOREIGN",
                ["__RequestVerificationToken"] = globexToken
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignDisburse.StatusCode);
        Assert.Contains($"Tag Gratuity Policy Updated {tag}",
            await adminClient.GetStringAsync("/HRM/GratuityPolicySetup/List"));
    }

    [Fact]
    public async Task Tenant_admin_can_manage_insurance_medical_and_welfare_workflows()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var token = await GetAntiforgeryTokenAsync(adminClient, "/HRM/InsurancePolicySetup");
        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var today = DateTime.UtcNow.Date;
        var todayText = today.ToString("yyyy-MM-dd");
        var year = today.Year;

        FormUrlEncodedContent Form(Dictionary<string, string> values)
        {
            values["__RequestVerificationToken"] = token;
            return new FormUrlEncodedContent(values);
        }

        async Task<JsonElement> ExpectDataAsync(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK,
                $"Expected 200 but received {(int)response.StatusCode}: {body}");
            using var document = JsonDocument.Parse(body);
            Assert.True(document.RootElement.GetProperty("success").GetBoolean());
            return document.RootElement.GetProperty("data").Clone();
        }

        async Task ExpectBadRequestAsync(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest,
                $"Expected 400 but received {(int)response.StatusCode}: {body}");
            using var document = JsonDocument.Parse(body);
            Assert.False(document.RootElement.GetProperty("success").GetBoolean());
        }

        using var lookupsDocument = JsonDocument.Parse(
            await adminClient.GetStringAsync("/HRM/InsurancePolicySetup/Lookups"));
        var lookups = lookupsDocument.RootElement;
        var demoEmployee = lookups.GetProperty("employees").EnumerateArray()
            .First(x => x.GetProperty("employeeNo").GetString() == "ACME-D001");
        var employeeId = demoEmployee.GetProperty("id").GetGuid();
        var branchId = demoEmployee.GetProperty("branchId").GetString() ?? string.Empty;

        // ================= 6.1 Insurance Policy Setup =================
        var policyCode = $"IP{tag}";
        var policyData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/InsurancePolicySetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Insurance Policy {tag}",
                ["Code"] = policyCode,
                ["PolicyType"] = "Health Insurance",
                ["ProviderName"] = $"Tag Provider {tag}",
                ["CoverageAmount"] = "50000",
                ["AnnualPremium"] = "2500",
                ["EmployeeContribution"] = "80",
                ["EmployerContribution"] = "160",
                ["ClaimLimit"] = "20000",
                ["EligibilityMonths"] = "3",
                ["EffectiveFrom"] = todayText,
                ["EffectiveTo"] = today.AddYears(1).ToString("yyyy-MM-dd"),
                ["IsActive"] = "true",
                ["Description"] = $"Automated insurance policy {tag}"
            })));
        var policyId = policyData.GetProperty("id").GetGuid();
        Assert.Equal(policyCode, policyData.GetProperty("code").GetString());
        Assert.Equal("Health Insurance", policyData.GetProperty("policyType").GetString());
        Assert.Equal(50000m, policyData.GetProperty("coverageAmount").GetDecimal());

        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/InsurancePolicySetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Duplicate Insurance Policy {tag}",
                ["Code"] = policyCode,
                ["PolicyType"] = "Health Insurance",
                ["ProviderName"] = "Duplicate Provider",
                ["EffectiveFrom"] = todayText
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/InsurancePolicySetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Invalid Type Policy {tag}",
                ["Code"] = $"IX{tag}",
                ["PolicyType"] = "Invalid Type",
                ["ProviderName"] = "Invalid Provider",
                ["EffectiveFrom"] = todayText
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/InsurancePolicySetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Invalid Dates Policy {tag}",
                ["Code"] = $"ID{tag}",
                ["PolicyType"] = "Life Insurance",
                ["ProviderName"] = "Invalid Provider",
                ["EffectiveFrom"] = todayText,
                ["EffectiveTo"] = today.AddDays(-1).ToString("yyyy-MM-dd")
            })));

        var policyUpdate = await adminClient.PostAsync($"/HRM/InsurancePolicySetup/Update/{policyId}",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Insurance Policy Updated {tag}",
                ["Code"] = policyCode,
                ["PolicyType"] = "Health Insurance",
                ["ProviderName"] = $"Tag Provider Updated {tag}",
                ["CoverageAmount"] = "55000",
                ["AnnualPremium"] = "2700",
                ["EmployeeContribution"] = "85",
                ["EmployerContribution"] = "165",
                ["ClaimLimit"] = "22000",
                ["EligibilityMonths"] = "3",
                ["EffectiveFrom"] = todayText,
                ["EffectiveTo"] = today.AddYears(1).ToString("yyyy-MM-dd"),
                ["IsActive"] = "true",
                ["Description"] = $"Automated insurance policy updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, policyUpdate.StatusCode);
        var policyList = await adminClient.GetStringAsync("/HRM/InsurancePolicySetup/List");
        Assert.Contains($"Tag Insurance Policy Updated {tag}", policyList);
        Assert.Contains("55000", policyList);

        // A temporary policy can be created and deleted while it has no child records.
        var tempPolicyData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/InsurancePolicySetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Temp Insurance Policy {tag}",
                ["Code"] = $"TP{tag}",
                ["PolicyType"] = "Life Insurance",
                ["ProviderName"] = "Temporary Provider",
                ["CoverageAmount"] = "1000",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true"
            })));
        var tempPolicyId = tempPolicyData.GetProperty("id").GetGuid();
        var tempPolicyDelete = await adminClient.PostAsync($"/HRM/InsurancePolicySetup/Delete/{tempPolicyId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, tempPolicyDelete.StatusCode);
        Assert.DoesNotContain($"Temp Insurance Policy {tag}",
            await adminClient.GetStringAsync("/HRM/InsurancePolicySetup/List"));

        // ================= 6.2 Employee Insurance Enrollment =================
        var enrollmentData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/EmployeeInsuranceEnrollment/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["EffectiveTo"] = today.AddMonths(6).ToString("yyyy-MM-dd"),
                ["CoverageAmount"] = "55000",
                ["EmployeeContribution"] = "85",
                ["EmployerContribution"] = "165",
                ["NomineeName"] = $"Nominee {tag}",
                ["NomineeRelation"] = "Spouse",
                ["Remarks"] = $"Automated enrollment {tag}"
            })));
        var enrollmentId = enrollmentData.GetProperty("id").GetGuid();
        var enrollmentNo = enrollmentData.GetProperty("enrollmentNo").GetString()!;
        Assert.StartsWith($"ENR-{year}-", enrollmentNo);
        Assert.Equal("Pending", enrollmentData.GetProperty("status").GetString());
        Assert.Equal(55000m, enrollmentData.GetProperty("coverageAmount").GetDecimal());

        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/EmployeeInsuranceEnrollment/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["CoverageAmount"] = "55000"
            })));

        var enrollmentUpdate = await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Update/{enrollmentId}",
            Form(new Dictionary<string, string>
            {
                ["EnrollmentNo"] = enrollmentNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["EffectiveTo"] = today.AddMonths(6).ToString("yyyy-MM-dd"),
                ["CoverageAmount"] = "60000",
                ["EmployeeContribution"] = "90",
                ["EmployerContribution"] = "170",
                ["NomineeName"] = $"Nominee Updated {tag}",
                ["NomineeRelation"] = "Parent",
                ["Remarks"] = $"Automated enrollment updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, enrollmentUpdate.StatusCode);
        var enrollmentList = await adminClient.GetStringAsync(
            $"/HRM/EmployeeInsuranceEnrollment/List?status=Pending&branchId={branchId}&policyId={policyId}&search={enrollmentNo}");
        Assert.Contains(enrollmentId.ToString(), enrollmentList);
        Assert.Contains("60000", enrollmentList);

        var approvedEnrollment = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Approve/{enrollmentId}",
            Form(new Dictionary<string, string>())));
        Assert.Equal("Active", approvedEnrollment.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, approvedEnrollment.GetProperty("approvedAt").ValueKind);

        // Only pending enrollments can be edited or deleted.
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Update/{enrollmentId}",
            Form(new Dictionary<string, string>
            {
                ["EnrollmentNo"] = enrollmentNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["CoverageAmount"] = "61000"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Delete/{enrollmentId}",
            Form(new Dictionary<string, string>())));
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Approve/{enrollmentId}",
            Form(new Dictionary<string, string>())));

        // The insurance policy is now referenced by an enrollment and cannot be deleted.
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/InsurancePolicySetup/Delete/{policyId}",
            Form(new Dictionary<string, string>())));

        // ================= 6.3 Insurance Claim =================
        var insuranceClaimData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/InsuranceClaim/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["EmployeeInsuranceEnrollmentId"] = enrollmentId.ToString(),
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["ClaimDate"] = todayText,
                ["IncidentDate"] = today.AddDays(-2).ToString("yyyy-MM-dd"),
                ["ClaimType"] = "Hospitalization",
                ["ProviderName"] = $"Tag Hospital {tag}",
                ["ClaimAmount"] = "2000",
                ["Diagnosis"] = $"Fracture treatment {tag}",
                ["Remarks"] = $"Automated insurance claim {tag}"
            })));
        var insuranceClaimId = insuranceClaimData.GetProperty("id").GetGuid();
        var insuranceClaimNo = insuranceClaimData.GetProperty("claimNo").GetString()!;
        Assert.StartsWith($"ICL-{year}-", insuranceClaimNo);
        Assert.Equal("Pending", insuranceClaimData.GetProperty("status").GetString());
        Assert.Equal(0m, insuranceClaimData.GetProperty("approvedAmount").GetDecimal());

        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/InsuranceClaim/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["ClaimNo"] = insuranceClaimNo,
                ["ClaimDate"] = todayText,
                ["IncidentDate"] = todayText,
                ["ClaimType"] = "Hospitalization",
                ["ProviderName"] = "Duplicate Claim Hospital",
                ["ClaimAmount"] = "500",
                ["Diagnosis"] = "Duplicate claim number"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/InsuranceClaim/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["ClaimDate"] = today.AddDays(-5).ToString("yyyy-MM-dd"),
                ["IncidentDate"] = todayText,
                ["ClaimType"] = "Hospitalization",
                ["ProviderName"] = "Invalid Dates Hospital",
                ["ClaimAmount"] = "500",
                ["Diagnosis"] = "Claim date precedes incident date"
            })));

        var insuranceClaimUpdate = await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Update/{insuranceClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ClaimNo"] = insuranceClaimNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["EmployeeInsuranceEnrollmentId"] = enrollmentId.ToString(),
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["ClaimDate"] = todayText,
                ["IncidentDate"] = today.AddDays(-2).ToString("yyyy-MM-dd"),
                ["ClaimType"] = "Hospitalization",
                ["ProviderName"] = $"Tag Hospital Updated {tag}",
                ["ClaimAmount"] = "2400",
                ["Diagnosis"] = $"Fracture treatment updated {tag}",
                ["Remarks"] = $"Automated insurance claim updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, insuranceClaimUpdate.StatusCode);
        var insuranceClaimList = await adminClient.GetStringAsync(
            $"/HRM/InsuranceClaim/List?status=Pending&branchId={branchId}&employeeId={employeeId}&claimType=Hospitalization&search={insuranceClaimNo}");
        Assert.Contains(insuranceClaimId.ToString(), insuranceClaimList);
        Assert.Contains("2400", insuranceClaimList);

        // Approved amount must stay within the claim amount.
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Approve/{insuranceClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "2500",
                ["Remarks"] = "Exceeds claim amount"
            })));
        var approvedClaim = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Approve/{insuranceClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "2000",
                ["Remarks"] = $"Approved by automated test {tag}"
            })));
        Assert.Equal("Approved", approvedClaim.GetProperty("status").GetString());
        Assert.Equal(2000m, approvedClaim.GetProperty("approvedAmount").GetDecimal());
        Assert.NotEqual(JsonValueKind.Null, approvedClaim.GetProperty("approvedAt").ValueKind);

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Update/{insuranceClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ClaimNo"] = insuranceClaimNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["EmployeeInsuranceEnrollmentId"] = enrollmentId.ToString(),
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["ClaimDate"] = todayText,
                ["IncidentDate"] = today.AddDays(-2).ToString("yyyy-MM-dd"),
                ["ClaimType"] = "Hospitalization",
                ["ProviderName"] = $"Tag Hospital Updated {tag}",
                ["ClaimAmount"] = "2400",
                ["Diagnosis"] = "Cannot edit approved claim"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Delete/{insuranceClaimId}",
            Form(new Dictionary<string, string>())));

        var settledClaim = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Settle/{insuranceClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ReferenceNo"] = $"ISET-{tag}",
                ["Remarks"] = $"Settled by automated test {tag}"
            })));
        Assert.Equal("Settled", settledClaim.GetProperty("status").GetString());
        Assert.Equal($"ISET-{tag}", settledClaim.GetProperty("settlementReference").GetString());
        Assert.NotEqual(JsonValueKind.Null, settledClaim.GetProperty("settledAt").ValueKind);
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Settle/{insuranceClaimId}",
            Form(new Dictionary<string, string> { ["ReferenceNo"] = "SECOND" })));

        // Rejected claim cannot be settled and retains no approved amount.
        var rejectedClaimData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/InsuranceClaim/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["EmployeeInsuranceEnrollmentId"] = enrollmentId.ToString(),
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["ClaimDate"] = todayText,
                ["IncidentDate"] = todayText,
                ["ClaimType"] = "Dental",
                ["ProviderName"] = $"Tag Dental {tag}",
                ["ClaimAmount"] = "400",
                ["Diagnosis"] = $"Dental treatment {tag}"
            })));
        var rejectedClaimId = rejectedClaimData.GetProperty("id").GetGuid();
        var rejectedClaim = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Reject/{rejectedClaimId}",
            Form(new Dictionary<string, string> { ["Remarks"] = $"Rejected by automated test {tag}" })));
        Assert.Equal("Rejected", rejectedClaim.GetProperty("status").GetString());
        Assert.Equal(0m, rejectedClaim.GetProperty("approvedAmount").GetDecimal());
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Settle/{rejectedClaimId}",
            Form(new Dictionary<string, string> { ["ReferenceNo"] = "REJECTED" })));

        // Pending claim can be deleted while still pending.
        var pendingClaimData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/InsuranceClaim/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["ClaimDate"] = todayText,
                ["IncidentDate"] = todayText,
                ["ClaimType"] = "Vision",
                ["ProviderName"] = $"Tag Vision {tag}",
                ["ClaimAmount"] = "250",
                ["Diagnosis"] = $"Vision test {tag}"
            })));
        var pendingClaimId = pendingClaimData.GetProperty("id").GetGuid();
        var pendingClaimDelete = await adminClient.PostAsync(
            $"/HRM/InsuranceClaim/Delete/{pendingClaimId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, pendingClaimDelete.StatusCode);
        Assert.DoesNotContain(pendingClaimId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/InsuranceClaim/List?search={pendingClaimData.GetProperty("claimNo").GetString()}"));

        // Outstanding active enrollment can be cancelled; then a fresh pending enrollment can be deleted.
        var cancelledEnrollment = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Cancel/{enrollmentId}",
            Form(new Dictionary<string, string>())));
        Assert.Equal("Cancelled", cancelledEnrollment.GetProperty("status").GetString());
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Cancel/{enrollmentId}",
            Form(new Dictionary<string, string>())));

        var pendingEnrollmentData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/EmployeeInsuranceEnrollment/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["InsurancePolicySetupId"] = policyId.ToString(),
                ["EnrollmentDate"] = todayText,
                ["EffectiveFrom"] = todayText,
                ["CoverageAmount"] = "55000",
                ["NomineeName"] = $"Second Nominee {tag}",
                ["NomineeRelation"] = "Child"
            })));
        var pendingEnrollmentId = pendingEnrollmentData.GetProperty("id").GetGuid();
        Assert.Equal("Pending", pendingEnrollmentData.GetProperty("status").GetString());
        var pendingEnrollmentDelete = await adminClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Delete/{pendingEnrollmentId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, pendingEnrollmentDelete.StatusCode);
        Assert.DoesNotContain(pendingEnrollmentId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/EmployeeInsuranceEnrollment/List?search={pendingEnrollmentData.GetProperty("enrollmentNo").GetString()}"));

        // ================= 7.1 Medical Benefit Setup =================
        var medicalCode = $"MB{tag}";
        var medicalBenefitData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/MedicalBenefitSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Medical Benefit {tag}",
                ["Code"] = medicalCode,
                ["BenefitType"] = "Outpatient",
                ["AnnualLimit"] = "10000",
                ["PerVisitLimit"] = "500",
                ["CoveragePercent"] = "80",
                ["EligibilityMonths"] = "0",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated medical benefit {tag}"
            })));
        var medicalBenefitId = medicalBenefitData.GetProperty("id").GetGuid();
        Assert.Equal(medicalCode, medicalBenefitData.GetProperty("code").GetString());
        Assert.Equal("Outpatient", medicalBenefitData.GetProperty("benefitType").GetString());
        Assert.Equal(10000m, medicalBenefitData.GetProperty("annualLimit").GetDecimal());

        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/MedicalBenefitSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Duplicate Medical Benefit {tag}",
                ["Code"] = medicalCode,
                ["BenefitType"] = "Outpatient",
                ["AnnualLimit"] = "10000",
                ["PerVisitLimit"] = "500",
                ["CoveragePercent"] = "80",
                ["EffectiveFrom"] = todayText
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/MedicalBenefitSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Invalid Coverage Benefit {tag}",
                ["Code"] = $"MX{tag}",
                ["BenefitType"] = "Outpatient",
                ["AnnualLimit"] = "10000",
                ["PerVisitLimit"] = "500",
                ["CoveragePercent"] = "120",
                ["EffectiveFrom"] = todayText
            })));

        var medicalBenefitUpdate = await adminClient.PostAsync(
            $"/HRM/MedicalBenefitSetup/Update/{medicalBenefitId}",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Medical Benefit Updated {tag}",
                ["Code"] = medicalCode,
                ["BenefitType"] = "Outpatient",
                ["AnnualLimit"] = "12000",
                ["PerVisitLimit"] = "600",
                ["CoveragePercent"] = "85",
                ["EligibilityMonths"] = "0",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated medical benefit updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, medicalBenefitUpdate.StatusCode);
        var medicalBenefitList = await adminClient.GetStringAsync("/HRM/MedicalBenefitSetup/List");
        Assert.Contains($"Tag Medical Benefit Updated {tag}", medicalBenefitList);
        Assert.Contains("12000", medicalBenefitList);

        var tempMedicalData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/MedicalBenefitSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Temp Medical Benefit {tag}",
                ["Code"] = $"TM{tag}",
                ["BenefitType"] = "Dental",
                ["AnnualLimit"] = "2000",
                ["PerVisitLimit"] = "200",
                ["CoveragePercent"] = "50",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true"
            })));
        var tempMedicalId = tempMedicalData.GetProperty("id").GetGuid();
        var tempMedicalDelete = await adminClient.PostAsync($"/HRM/MedicalBenefitSetup/Delete/{tempMedicalId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, tempMedicalDelete.StatusCode);
        Assert.DoesNotContain($"Temp Medical Benefit {tag}",
            await adminClient.GetStringAsync("/HRM/MedicalBenefitSetup/List"));

        // ================= 7.2 Medical Claim Entry & 7.3 Medical Claim Approval =================
        var medicalClaimData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/MedicalClaimEntry/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["MedicalBenefitSetupId"] = medicalBenefitId.ToString(),
                ["ClaimDate"] = todayText,
                ["TreatmentDate"] = today.AddDays(-1).ToString("yyyy-MM-dd"),
                ["ClaimType"] = "Outpatient",
                ["ProviderName"] = $"Tag Clinic {tag}",
                ["PatientName"] = $"Patient {tag}",
                ["ClaimAmount"] = "500",
                ["Diagnosis"] = $"Consultation {tag}",
                ["Remarks"] = $"Automated medical claim {tag}"
            })));
        var medicalClaimId = medicalClaimData.GetProperty("id").GetGuid();
        var medicalClaimNo = medicalClaimData.GetProperty("claimNo").GetString()!;
        Assert.StartsWith($"MCL-{year}-", medicalClaimNo);
        Assert.Equal("Pending", medicalClaimData.GetProperty("status").GetString());
        Assert.Equal(0m, medicalClaimData.GetProperty("approvedAmount").GetDecimal());

        // Per-visit limit is enforced against the selected benefit plan.
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/MedicalClaimEntry/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["MedicalBenefitSetupId"] = medicalBenefitId.ToString(),
                ["ClaimDate"] = todayText,
                ["TreatmentDate"] = todayText,
                ["ClaimType"] = "Outpatient",
                ["ProviderName"] = $"Tag Clinic {tag}",
                ["ClaimAmount"] = "650",
                ["Diagnosis"] = "Exceeds per-visit limit"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/MedicalClaimEntry/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["ClaimNo"] = medicalClaimNo,
                ["MedicalBenefitSetupId"] = medicalBenefitId.ToString(),
                ["ClaimDate"] = todayText,
                ["TreatmentDate"] = todayText,
                ["ClaimType"] = "Outpatient",
                ["ProviderName"] = "Duplicate Claim Clinic",
                ["ClaimAmount"] = "100",
                ["Diagnosis"] = "Duplicate medical claim number"
            })));

        var medicalClaimUpdate = await adminClient.PostAsync(
            $"/HRM/MedicalClaimEntry/Update/{medicalClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ClaimNo"] = medicalClaimNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["MedicalBenefitSetupId"] = medicalBenefitId.ToString(),
                ["ClaimDate"] = todayText,
                ["TreatmentDate"] = today.AddDays(-1).ToString("yyyy-MM-dd"),
                ["ClaimType"] = "Outpatient",
                ["ProviderName"] = $"Tag Clinic Updated {tag}",
                ["PatientName"] = $"Patient Updated {tag}",
                ["ClaimAmount"] = "450",
                ["Diagnosis"] = $"Consultation updated {tag}",
                ["Remarks"] = $"Automated medical claim updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, medicalClaimUpdate.StatusCode);
        var medicalClaimList = await adminClient.GetStringAsync(
            $"/HRM/MedicalClaimEntry/List?claimYear={year}&branchId={branchId}&employeeId={employeeId}&benefitId={medicalBenefitId}&status=Pending");
        Assert.Contains(medicalClaimId.ToString(), medicalClaimList);
        Assert.Contains("450", medicalClaimList);
        Assert.Contains("Tag Clinic Updated", medicalClaimList);

        // Pending medical claim deletion path.
        var deletableMedicalData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/MedicalClaimEntry/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["MedicalBenefitSetupId"] = medicalBenefitId.ToString(),
                ["ClaimDate"] = todayText,
                ["TreatmentDate"] = todayText,
                ["ClaimType"] = "Outpatient",
                ["ProviderName"] = $"Tag Clinic Delete {tag}",
                ["ClaimAmount"] = "100",
                ["Diagnosis"] = "Pending claim to delete"
            })));
        var deletableMedicalId = deletableMedicalData.GetProperty("id").GetGuid();
        var deletableMedicalDelete = await adminClient.PostAsync(
            $"/HRM/MedicalClaimEntry/Delete/{deletableMedicalId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, deletableMedicalDelete.StatusCode);
        Assert.DoesNotContain(deletableMedicalId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/MedicalClaimApproval/List?search={deletableMedicalData.GetProperty("claimNo").GetString()}"));

        Assert.Contains(medicalClaimId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/MedicalClaimApproval/List?claimYear={year}&status=Pending&employeeId={employeeId}&benefitId={medicalBenefitId}"));

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimApproval/Approve/{medicalClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "500",
                ["Remarks"] = "Exceeds claim amount"
            })));
        var approvedMedicalClaim = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimApproval/Approve/{medicalClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "400",
                ["Remarks"] = $"Approved by automated test {tag}"
            })));
        Assert.Equal("Approved", approvedMedicalClaim.GetProperty("status").GetString());
        Assert.Equal(400m, approvedMedicalClaim.GetProperty("approvedAmount").GetDecimal());
        Assert.NotEqual(JsonValueKind.Null, approvedMedicalClaim.GetProperty("approvedAt").ValueKind);

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimEntry/Update/{medicalClaimId}",
            Form(new Dictionary<string, string>
            {
                ["ClaimNo"] = medicalClaimNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["MedicalBenefitSetupId"] = medicalBenefitId.ToString(),
                ["ClaimDate"] = todayText,
                ["TreatmentDate"] = todayText,
                ["ClaimType"] = "Outpatient",
                ["ProviderName"] = "Locked Clinic",
                ["ClaimAmount"] = "100",
                ["Diagnosis"] = "Approved claim cannot be edited"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimEntry/Delete/{medicalClaimId}",
            Form(new Dictionary<string, string>())));

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimApproval/MarkPaid/{medicalClaimId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentReference"] = "",
                ["Remarks"] = "Missing reference"
            })));
        var paidMedicalClaim = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimApproval/MarkPaid/{medicalClaimId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentReference"] = $"MPAY-{tag}",
                ["Remarks"] = $"Paid by automated test {tag}"
            })));
        Assert.Equal("Paid", paidMedicalClaim.GetProperty("status").GetString());
        Assert.Equal($"MPAY-{tag}", paidMedicalClaim.GetProperty("paymentReference").GetString());
        Assert.NotEqual(JsonValueKind.Null, paidMedicalClaim.GetProperty("paidAt").ValueKind);
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimApproval/MarkPaid/{medicalClaimId}",
            Form(new Dictionary<string, string> { ["PaymentReference"] = $"MPAY2-{tag}" })));

        // Rejected medical claim cannot be marked paid.
        var rejectedMedicalData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/MedicalClaimEntry/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["MedicalBenefitSetupId"] = medicalBenefitId.ToString(),
                ["ClaimDate"] = todayText,
                ["TreatmentDate"] = todayText,
                ["ClaimType"] = "Outpatient",
                ["ProviderName"] = $"Tag Reject Clinic {tag}",
                ["ClaimAmount"] = "200",
                ["Diagnosis"] = $"Rejected claim {tag}"
            })));
        var rejectedMedicalId = rejectedMedicalData.GetProperty("id").GetGuid();
        var rejectedMedical = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimApproval/Reject/{rejectedMedicalId}",
            Form(new Dictionary<string, string> { ["Remarks"] = $"Rejected by automated test {tag}" })));
        Assert.Equal("Rejected", rejectedMedical.GetProperty("status").GetString());
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/MedicalClaimApproval/MarkPaid/{rejectedMedicalId}",
            Form(new Dictionary<string, string> { ["PaymentReference"] = "REJECTED" })));

        // Medical benefit is referenced by claims and cannot be deleted.
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/MedicalBenefitSetup/Delete/{medicalBenefitId}",
            Form(new Dictionary<string, string>())));

        // ================= 8.1 Welfare Fund Setup =================
        var fundCode = $"WF{tag}";
        var welfareFundData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/WelfareFundSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Welfare Fund {tag}",
                ["Code"] = fundCode,
                ["FundType"] = "General Welfare",
                ["MonthlyEmployeeContribution"] = "30",
                ["MonthlyEmployerContribution"] = "60",
                ["OpeningBalance"] = "5000",
                ["MaximumAssistanceAmount"] = "2000",
                ["EligibilityMonths"] = "0",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated welfare fund {tag}"
            })));
        var welfareFundId = welfareFundData.GetProperty("id").GetGuid();
        Assert.Equal(fundCode, welfareFundData.GetProperty("code").GetString());
        Assert.Equal(2000m, welfareFundData.GetProperty("maximumAssistanceAmount").GetDecimal());

        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/WelfareFundSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Duplicate Welfare Fund {tag}",
                ["Code"] = fundCode,
                ["FundType"] = "General Welfare",
                ["MaximumAssistanceAmount"] = "2000",
                ["EffectiveFrom"] = todayText
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/WelfareFundSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Invalid Welfare Fund {tag}",
                ["Code"] = $"WX{tag}",
                ["FundType"] = "Invalid Fund Type",
                ["MaximumAssistanceAmount"] = "2000",
                ["EffectiveFrom"] = todayText
            })));

        var welfareFundUpdate = await adminClient.PostAsync($"/HRM/WelfareFundSetup/Update/{welfareFundId}",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Tag Welfare Fund Updated {tag}",
                ["Code"] = fundCode,
                ["FundType"] = "General Welfare",
                ["MonthlyEmployeeContribution"] = "35",
                ["MonthlyEmployerContribution"] = "65",
                ["OpeningBalance"] = "5500",
                ["MaximumAssistanceAmount"] = "2500",
                ["EligibilityMonths"] = "0",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true",
                ["Description"] = $"Automated welfare fund updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, welfareFundUpdate.StatusCode);
        var welfareFundList = await adminClient.GetStringAsync("/HRM/WelfareFundSetup/List");
        Assert.Contains($"Tag Welfare Fund Updated {tag}", welfareFundList);
        Assert.Contains("2500", welfareFundList);

        var tempWelfareFundData = await ExpectDataAsync(await adminClient.PostAsync("/HRM/WelfareFundSetup/Create",
            Form(new Dictionary<string, string>
            {
                ["Name"] = $"Temp Welfare Fund {tag}",
                ["Code"] = $"TF{tag}",
                ["FundType"] = "Emergency Relief",
                ["OpeningBalance"] = "1000",
                ["MaximumAssistanceAmount"] = "500",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true"
            })));
        var tempWelfareFundId = tempWelfareFundData.GetProperty("id").GetGuid();
        var tempWelfareFundDelete = await adminClient.PostAsync(
            $"/HRM/WelfareFundSetup/Delete/{tempWelfareFundId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, tempWelfareFundDelete.StatusCode);
        Assert.DoesNotContain($"Temp Welfare Fund {tag}",
            await adminClient.GetStringAsync("/HRM/WelfareFundSetup/List"));

        // ================= 8.2 Employee Welfare Request & 8.3 Welfare Assistance Approval =================
        var welfareRequestData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/EmployeeWelfareRequest/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["WelfareFundSetupId"] = welfareFundId.ToString(),
                ["AssistanceType"] = "Medical Assistance",
                ["RequestDate"] = todayText,
                ["RequiredDate"] = today.AddDays(7).ToString("yyyy-MM-dd"),
                ["RequestedAmount"] = "600",
                ["Reason"] = $"Tag welfare reason {tag}",
                ["Remarks"] = $"Automated welfare request {tag}"
            })));
        var welfareRequestId = welfareRequestData.GetProperty("id").GetGuid();
        var welfareRequestNo = welfareRequestData.GetProperty("requestNo").GetString()!;
        Assert.StartsWith($"WFR-{year}-", welfareRequestNo);
        Assert.Equal("Pending", welfareRequestData.GetProperty("status").GetString());
        Assert.Equal(0m, welfareRequestData.GetProperty("approvedAmount").GetDecimal());

        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/EmployeeWelfareRequest/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["WelfareFundSetupId"] = welfareFundId.ToString(),
                ["AssistanceType"] = "Medical Assistance",
                ["RequestDate"] = todayText,
                ["RequestedAmount"] = "3000",
                ["Reason"] = "Exceeds fund maximum assistance"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync("/HRM/EmployeeWelfareRequest/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["WelfareFundSetupId"] = welfareFundId.ToString(),
                ["RequestNo"] = welfareRequestNo,
                ["AssistanceType"] = "Medical Assistance",
                ["RequestDate"] = todayText,
                ["RequestedAmount"] = "500",
                ["Reason"] = "Duplicate welfare request number"
            })));

        var welfareRequestUpdate = await adminClient.PostAsync(
            $"/HRM/EmployeeWelfareRequest/Update/{welfareRequestId}",
            Form(new Dictionary<string, string>
            {
                ["RequestNo"] = welfareRequestNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["WelfareFundSetupId"] = welfareFundId.ToString(),
                ["AssistanceType"] = "Medical Assistance",
                ["RequestDate"] = todayText,
                ["RequiredDate"] = today.AddDays(7).ToString("yyyy-MM-dd"),
                ["RequestedAmount"] = "650",
                ["Reason"] = $"Tag welfare reason updated {tag}",
                ["Remarks"] = $"Automated welfare request updated {tag}"
            }));
        Assert.Equal(HttpStatusCode.OK, welfareRequestUpdate.StatusCode);
        var welfareRequestList = await adminClient.GetStringAsync(
            $"/HRM/EmployeeWelfareRequest/List?year={year}&branchId={branchId}&employeeId={employeeId}&fundId={welfareFundId}&status=Pending");
        Assert.Contains(welfareRequestId.ToString(), welfareRequestList);
        Assert.Contains("650", welfareRequestList);
        Assert.Contains($"Tag welfare reason updated {tag}", welfareRequestList);

        var deletableWelfareData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/EmployeeWelfareRequest/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["WelfareFundSetupId"] = welfareFundId.ToString(),
                ["AssistanceType"] = "Education Assistance",
                ["RequestDate"] = todayText,
                ["RequestedAmount"] = "200",
                ["Reason"] = "Pending welfare request to delete"
            })));
        var deletableWelfareId = deletableWelfareData.GetProperty("id").GetGuid();
        var deletableWelfareDelete = await adminClient.PostAsync(
            $"/HRM/EmployeeWelfareRequest/Delete/{deletableWelfareId}",
            Form(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.OK, deletableWelfareDelete.StatusCode);
        Assert.DoesNotContain(deletableWelfareId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/WelfareAssistanceApproval/List?search={deletableWelfareData.GetProperty("requestNo").GetString()}"));

        Assert.Contains(welfareRequestId.ToString(), await adminClient.GetStringAsync(
            $"/HRM/WelfareAssistanceApproval/List?year={year}&status=Pending&employeeId={employeeId}&fundId={welfareFundId}"));

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Approve/{welfareRequestId}",
            Form(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "700",
                ["Remarks"] = "Exceeds requested amount"
            })));
        var approvedWelfare = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Approve/{welfareRequestId}",
            Form(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "650",
                ["Remarks"] = $"Approved by welfare committee {tag}"
            })));
        Assert.Equal("Approved", approvedWelfare.GetProperty("status").GetString());
        Assert.Equal(650m, approvedWelfare.GetProperty("approvedAmount").GetDecimal());
        Assert.NotEqual(JsonValueKind.Null, approvedWelfare.GetProperty("approvedAt").ValueKind);

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeWelfareRequest/Update/{welfareRequestId}",
            Form(new Dictionary<string, string>
            {
                ["RequestNo"] = welfareRequestNo,
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["WelfareFundSetupId"] = welfareFundId.ToString(),
                ["AssistanceType"] = "Medical Assistance",
                ["RequestDate"] = todayText,
                ["RequestedAmount"] = "500",
                ["Reason"] = "Approved welfare request cannot be edited"
            })));
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/EmployeeWelfareRequest/Delete/{welfareRequestId}",
            Form(new Dictionary<string, string>())));

        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Disburse/{welfareRequestId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Crypto",
                ["ReferenceNo"] = $"WPAY-{tag}"
            })));
        var disbursedWelfare = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Disburse/{welfareRequestId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Bank Transfer",
                ["ReferenceNo"] = $"WPAY-{tag}",
                ["Remarks"] = $"Disbursed by automated test {tag}"
            })));
        Assert.Equal("Disbursed", disbursedWelfare.GetProperty("status").GetString());
        Assert.Equal("Bank Transfer", disbursedWelfare.GetProperty("paymentMethod").GetString());
        Assert.Equal($"WPAY-{tag}", disbursedWelfare.GetProperty("paymentReference").GetString());
        Assert.NotEqual(JsonValueKind.Null, disbursedWelfare.GetProperty("disbursedAt").ValueKind);
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Disburse/{welfareRequestId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Cash",
                ["ReferenceNo"] = "SECOND"
            })));

        // Rejected welfare request cannot be disbursed.
        var rejectedWelfareData = await ExpectDataAsync(await adminClient.PostAsync(
            "/HRM/EmployeeWelfareRequest/Create",
            Form(new Dictionary<string, string>
            {
                ["EmployeeId"] = employeeId.ToString(),
                ["BranchId"] = branchId,
                ["WelfareFundSetupId"] = welfareFundId.ToString(),
                ["AssistanceType"] = "Family Support",
                ["RequestDate"] = todayText,
                ["RequestedAmount"] = "300",
                ["Reason"] = $"Rejected welfare request {tag}"
            })));
        var rejectedWelfareId = rejectedWelfareData.GetProperty("id").GetGuid();
        var rejectedWelfare = await ExpectDataAsync(await adminClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Reject/{rejectedWelfareId}",
            Form(new Dictionary<string, string> { ["Remarks"] = $"Rejected by automated test {tag}" })));
        Assert.Equal("Rejected", rejectedWelfare.GetProperty("status").GetString());
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Disburse/{rejectedWelfareId}",
            Form(new Dictionary<string, string>
            {
                ["PaymentMethod"] = "Cash",
                ["ReferenceNo"] = "REJECTED"
            })));

        // Welfare fund is referenced by requests and cannot be deleted.
        await ExpectBadRequestAsync(await adminClient.PostAsync(
            $"/HRM/WelfareFundSetup/Delete/{welfareFundId}",
            Form(new Dictionary<string, string>())));

        // ================= Standard user: read-only across all 17 new pages =================
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var page in new[]
                 {
                     "/HRM/InsurancePolicySetup",
                     "/HRM/EmployeeInsuranceEnrollment",
                     "/HRM/InsuranceClaim",
                     "/HRM/MedicalBenefitSetup",
                     "/HRM/MedicalClaimEntry",
                     "/HRM/MedicalClaimApproval",
                     "/HRM/WelfareFundSetup",
                     "/HRM/EmployeeWelfareRequest",
                     "/HRM/WelfareAssistanceApproval"
                 })
        {
            var pageResponse = await userClient.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
            var pageHtml = await pageResponse.Content.ReadAsStringAsync();
            Assert.Contains("data-bw-page=", pageHtml);
            Assert.DoesNotContain("data-can-create=\"true\"", pageHtml);
            Assert.DoesNotContain("data-can-update=\"true\"", pageHtml);
            Assert.DoesNotContain("data-can-delete=\"true\"", pageHtml);
        }

        foreach (var page in new[]
                 {
                     "/HRM/EmployeeBenefitSummary",
                     "/HRM/BonusReport",
                     "/HRM/ProvidentFundReport",
                     "/HRM/GratuityReport",
                     "/HRM/EmployeeLoanReport",
                     "/HRM/InsuranceReport",
                     "/HRM/MedicalClaimReport",
                     "/HRM/WelfareExpenseReport"
                 })
        {
            var pageResponse = await userClient.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
            var pageHtml = await pageResponse.Content.ReadAsStringAsync();
            Assert.Contains("data-bw-report=", pageHtml);
            Assert.Contains("src=\"/js/HRM/BenefitsWelfareReports.js", pageHtml);
        }

        foreach (var listUrl in new[]
                 {
                     "/HRM/InsurancePolicySetup/List",
                     "/HRM/EmployeeInsuranceEnrollment/List",
                     "/HRM/InsuranceClaim/List",
                     "/HRM/MedicalBenefitSetup/List",
                     "/HRM/MedicalClaimEntry/List",
                     "/HRM/MedicalClaimApproval/List",
                     "/HRM/WelfareFundSetup/List",
                     "/HRM/EmployeeWelfareRequest/List",
                     "/HRM/WelfareAssistanceApproval/List",
                     "/HRM/EmployeeBenefitSummary/List",
                     "/HRM/BonusReport/List",
                     "/HRM/ProvidentFundReport/List",
                     "/HRM/GratuityReport/List",
                     "/HRM/EmployeeLoanReport/List",
                     "/HRM/InsuranceReport/List",
                     "/HRM/MedicalClaimReport/List",
                     "/HRM/WelfareExpenseReport/List"
                 })
        {
            Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync(listUrl)).StatusCode);
        }

        var userToken = await GetAntiforgeryTokenAsync(userClient, "/HRM/InsurancePolicySetup");
        foreach (var forbiddenPost in new[]
                 {
                     ("/HRM/InsurancePolicySetup/Create", "Name"),
                     ("/HRM/EmployeeInsuranceEnrollment/Approve/" + enrollmentId, (string?)null),
                     ("/HRM/InsuranceClaim/Approve/" + insuranceClaimId, "ApprovedAmount"),
                     ("/HRM/MedicalBenefitSetup/Create", "Name"),
                     ("/HRM/MedicalClaimEntry/Create", "EmployeeId"),
                     ("/HRM/MedicalClaimApproval/MarkPaid/" + medicalClaimId, "PaymentReference"),
                     ("/HRM/WelfareFundSetup/Create", "Name"),
                     ("/HRM/EmployeeWelfareRequest/Create", "EmployeeId"),
                     ("/HRM/WelfareAssistanceApproval/Disburse/" + welfareRequestId, "PaymentMethod")
                 })
        {
            var form = new Dictionary<string, string> { ["__RequestVerificationToken"] = userToken };
            if (forbiddenPost.Item2 is not null)
            {
                form[forbiddenPost.Item2] = "Unauthorized";
            }

            var forbidden = await userClient.PostAsync(forbiddenPost.Item1, new FormUrlEncodedContent(form));
            Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
            Assert.Contains("AccessDenied", forbidden.Headers.Location?.OriginalString ?? string.Empty);
        }

        // ================= Tenant isolation (Globex cannot see or mutate Acme records) =================
        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexLoginToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexLoginToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        Assert.DoesNotContain($"Tag Insurance Policy Updated {tag}",
            await globexClient.GetStringAsync("/HRM/InsurancePolicySetup/List"));
        Assert.DoesNotContain(enrollmentNo,
            await globexClient.GetStringAsync("/HRM/EmployeeInsuranceEnrollment/List"));
        Assert.DoesNotContain(insuranceClaimNo,
            await globexClient.GetStringAsync("/HRM/InsuranceClaim/List"));
        Assert.DoesNotContain($"Tag Medical Benefit Updated {tag}",
            await globexClient.GetStringAsync("/HRM/MedicalBenefitSetup/List"));
        Assert.DoesNotContain(medicalClaimNo,
            await globexClient.GetStringAsync("/HRM/MedicalClaimEntry/List"));
        Assert.DoesNotContain($"Tag Welfare Fund Updated {tag}",
            await globexClient.GetStringAsync("/HRM/WelfareFundSetup/List"));
        Assert.DoesNotContain(welfareRequestNo,
            await globexClient.GetStringAsync("/HRM/EmployeeWelfareRequest/List"));

        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/HRM/InsurancePolicySetup");
        FormUrlEncodedContent GlobexForm(Dictionary<string, string> values)
        {
            values["__RequestVerificationToken"] = globexToken;
            return new FormUrlEncodedContent(values);
        }

        var foreignPolicyUpdate = await globexClient.PostAsync($"/HRM/InsurancePolicySetup/Update/{policyId}",
            GlobexForm(new Dictionary<string, string>
            {
                ["Name"] = $"Hijack Insurance Policy {tag}",
                ["Code"] = policyCode,
                ["PolicyType"] = "Health Insurance",
                ["ProviderName"] = "Hijack Provider",
                ["CoverageAmount"] = "1000",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true"
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignPolicyUpdate.StatusCode);
        var foreignPolicyDelete = await globexClient.PostAsync($"/HRM/InsurancePolicySetup/Delete/{policyId}",
            GlobexForm(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.NotFound, foreignPolicyDelete.StatusCode);
        var foreignEnrollmentApprove = await globexClient.PostAsync(
            $"/HRM/EmployeeInsuranceEnrollment/Approve/{enrollmentId}",
            GlobexForm(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.NotFound, foreignEnrollmentApprove.StatusCode);
        var foreignClaimApprove = await globexClient.PostAsync(
            $"/HRM/InsuranceClaim/Approve/{insuranceClaimId}",
            GlobexForm(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "10",
                ["Remarks"] = "Hijack"
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignClaimApprove.StatusCode);
        var foreignMedicalUpdate = await globexClient.PostAsync(
            $"/HRM/MedicalBenefitSetup/Update/{medicalBenefitId}",
            GlobexForm(new Dictionary<string, string>
            {
                ["Name"] = $"Hijack Medical Benefit {tag}",
                ["Code"] = medicalCode,
                ["BenefitType"] = "Outpatient",
                ["AnnualLimit"] = "1000",
                ["PerVisitLimit"] = "100",
                ["CoveragePercent"] = "50",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true"
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignMedicalUpdate.StatusCode);
        var foreignMedicalClaimDelete = await globexClient.PostAsync(
            $"/HRM/MedicalClaimEntry/Delete/{medicalClaimId}",
            GlobexForm(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.NotFound, foreignMedicalClaimDelete.StatusCode);
        var foreignFundUpdate = await globexClient.PostAsync(
            $"/HRM/WelfareFundSetup/Update/{welfareFundId}",
            GlobexForm(new Dictionary<string, string>
            {
                ["Name"] = $"Hijack Welfare Fund {tag}",
                ["Code"] = fundCode,
                ["FundType"] = "General Welfare",
                ["OpeningBalance"] = "100",
                ["MaximumAssistanceAmount"] = "100",
                ["EffectiveFrom"] = todayText,
                ["IsActive"] = "true"
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignFundUpdate.StatusCode);
        var foreignWelfareApprove = await globexClient.PostAsync(
            $"/HRM/WelfareAssistanceApproval/Approve/{welfareRequestId}",
            GlobexForm(new Dictionary<string, string>
            {
                ["ApprovedAmount"] = "10",
                ["Remarks"] = "Hijack"
            }));
        Assert.Equal(HttpStatusCode.NotFound, foreignWelfareApprove.StatusCode);

        Assert.Contains($"Tag Insurance Policy Updated {tag}",
            await adminClient.GetStringAsync("/HRM/InsurancePolicySetup/List"));
        Assert.Contains($"Tag Medical Benefit Updated {tag}",
            await adminClient.GetStringAsync("/HRM/MedicalBenefitSetup/List"));
        Assert.Contains($"Tag Welfare Fund Updated {tag}",
            await adminClient.GetStringAsync("/HRM/WelfareFundSetup/List"));
    }

    [Fact]
    public async Task Benefits_welfare_reports_register_and_list_seeded_data_for_both_tenants()
    {
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        var reports = new[]
        {
            new { Key = "HRM.EmployeeBenefitSummary", Route = "/HRM/EmployeeBenefitSummary", Title = "Employee Benefit Summary" },
            new { Key = "HRM.BonusReport", Route = "/HRM/BonusReport", Title = "Bonus Report" },
            new { Key = "HRM.ProvidentFundReport", Route = "/HRM/ProvidentFundReport", Title = "Provident Fund Report" },
            new { Key = "HRM.GratuityReport", Route = "/HRM/GratuityReport", Title = "Gratuity Report" },
            new { Key = "HRM.EmployeeLoanReport", Route = "/HRM/EmployeeLoanReport", Title = "Employee Loan Report" },
            new { Key = "HRM.InsuranceReport", Route = "/HRM/InsuranceReport", Title = "Insurance Report" },
            new { Key = "HRM.MedicalClaimReport", Route = "/HRM/MedicalClaimReport", Title = "Medical Claim Report" },
            new { Key = "HRM.WelfareExpenseReport", Route = "/HRM/WelfareExpenseReport", Title = "Welfare Expense Report" }
        };

        foreach (var report in reports)
        {
            var html = await acmeClient.GetStringAsync(report.Route);
            Assert.Contains("class=\"topbar-report\"", html);
            Assert.Contains("data-report-menu", html);
            Assert.Contains("src=\"/js/report-tool.js", html);
            Assert.Contains("src=\"/js/HRM/BenefitsWelfareReports.js", html);
            Assert.Contains($"data-report-key=\"{report.Key}\"", html);
            Assert.Contains($"data-bw-report=\"{report.Key}\"", html);
            Assert.Contains($"data-list-url=\"{report.Route}/List\"", html);
            Assert.Contains($"data-lookups-url=\"{report.Route}/Lookups\"", html);

            var acmeRows = await ReadJsonArrayAsync(acmeClient, report.Route + "/List");
            Assert.True(acmeRows.Count >= 10,
                $"Expected 10+ Acme rows from {report.Key}, found {acmeRows.Count}.");
            var globexRows = await ReadJsonArrayAsync(globexClient, report.Route + "/List");
            Assert.True(globexRows.Count >= 10,
                $"Expected 10+ Globex rows from {report.Key}, found {globexRows.Count}.");

            var acmeJson = await acmeClient.GetStringAsync(report.Route + "/List");
            Assert.Contains("ACME-D001", acmeJson);
            Assert.DoesNotContain("GLBX-D001", acmeJson);
            var globexJson = await globexClient.GetStringAsync(report.Route + "/List");
            Assert.Contains("GLBX-D001", globexJson);
            Assert.DoesNotContain("ACME-D001", globexJson);

            var lookupsJson = await acmeClient.GetStringAsync(report.Route + "/Lookups");
            Assert.Contains("\"employees\"", lookupsJson);
            Assert.Contains("ACME-D001", lookupsJson);
            Assert.DoesNotContain("GLBX-D001", lookupsJson);
        }

        var script = await acmeClient.GetStringAsync("/js/HRM/BenefitsWelfareReports.js");
        Assert.Contains("App.report.register({", script);
        Assert.Contains("filters: function () { return appliedFilters || currentFilters(); }", script);
        Assert.Contains("data-bw-report", script);
        foreach (var report in reports)
        {
            Assert.Contains($"\"{report.Key}\":", script);
            Assert.Contains(report.Title, script);
        }
    }

    [Fact]
    public async Task Benefits_welfare_reports_download_as_pdf_excel_word_and_csv_with_active_filters()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var year = DateTime.UtcNow.Year;
        var reports = new[]
        {
            new
            {
                Key = "HRM.EmployeeBenefitSummary",
                Title = "Employee Benefit Summary",
                Stem = "Employee-Benefit-Summary",
                Header = "Employee No,Employee,Department,Company,Benefits,Active,Benefit types,Employer contribution,Employee contribution,Coverage",
                Filter = $"search=ACME-D001",
                ListQuery = "search=ACME-D001"
            },
            new
            {
                Key = "HRM.BonusReport",
                Title = "Bonus Report",
                Stem = "Bonus-Report",
                Header = "Employee No,Employee,Department,Company,Festival,Bonus year,Bonus setup,Basic salary,Bonus amount,Status,Payment date",
                Filter = $"bonusYear={year}&status=Paid",
                ListQuery = $"bonusYear={year}&status=Paid"
            },
            new
            {
                Key = "HRM.ProvidentFundReport",
                Title = "Provident Fund Report",
                Stem = "Provident-Fund-Report",
                Header = "Employee No,Employee,Department,Company,PF setup,Period,Basic salary,Employee contribution,Employer contribution,Interest,Total,Status",
                Filter = $"payYear={year}&payMonth=1",
                ListQuery = $"payYear={year}&payMonth=1"
            },
            new
            {
                Key = "HRM.GratuityReport",
                Title = "Gratuity Report",
                Stem = "Gratuity-Report",
                Header = "Employee No,Employee,Department,Company,Settlement date,Calculated gratuity,Settled amount,Payment method,Reference,Status",
                Filter = "status=Settled",
                ListQuery = "status=Settled"
            },
            new
            {
                Key = "HRM.EmployeeLoanReport",
                Title = "Employee Loan Report",
                Stem = "Employee-Loan-Report",
                Header = "Loan No,Employee No,Employee,Department,Company,Loan type,Loan amount,Installments,Monthly installment,Interest %,Application date,Recovered,Outstanding,Status",
                Filter = "status=Disbursed",
                ListQuery = "status=Disbursed"
            },
            new
            {
                Key = "HRM.InsuranceReport",
                Title = "Insurance Report",
                Stem = "Insurance-Report",
                Header = "Enrollment No,Employee No,Employee,Department,Company,Policy,Policy type,Provider,Enrollment date,Effective from,Effective to,Coverage,Employee contribution,Employer contribution,Status,Claims,Claim amount,Approved amount,Settled amount",
                Filter = "status=Active",
                ListQuery = "status=Active"
            },
            new
            {
                Key = "HRM.MedicalClaimReport",
                Title = "Medical Claim Report",
                Stem = "Medical-Claim-Report",
                Header = "Claim No,Employee No,Employee,Department,Company,Benefit,Claim date,Treatment date,Claim type,Provider,Patient,Claim amount,Approved amount,Status,Payment reference",
                Filter = "status=Paid",
                ListQuery = "status=Paid"
            },
            new
            {
                Key = "HRM.WelfareExpenseReport",
                Title = "Welfare Expense Report",
                Stem = "Welfare-Expense-Report",
                Header = "Request No,Employee No,Employee,Department,Company,Fund,Assistance type,Request date,Requested amount,Approved amount,Status,Disbursed date,Payment method,Payment reference",
                Filter = "status=Disbursed",
                ListQuery = "status=Disbursed"
            }
        };
        var formats = new[]
        {
            new { Format = "pdf", MediaType = "application/pdf", CharSet = (string?)null },
            new { Format = "xlsx", MediaType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", CharSet = (string?)null },
            new { Format = "docx", MediaType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document", CharSet = (string?)null },
            new { Format = "csv", MediaType = "text/csv", CharSet = (string?)"utf-8" }
        };

        foreach (var report in reports)
        {
            foreach (var format in formats)
            {
                using var response = await adminClient.GetAsync(
                    $"/Reports/Download?report={report.Key}&format={format.Format}&{report.Filter}");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal(format.MediaType, response.Content.Headers.ContentType?.MediaType);
                if (format.CharSet is not null)
                {
                    Assert.Equal(format.CharSet, response.Content.Headers.ContentType?.CharSet);
                }

                var disposition = string.Join(" ", response.Content.Headers.GetValues("Content-Disposition"));
                Assert.Contains("attachment", disposition);
                Assert.Matches(
                    $@"filename={Regex.Escape(report.Stem)}_\d{{8}}_\d{{4}}\.{format.Format}",
                    disposition);

                var bytes = await response.Content.ReadAsByteArrayAsync();
                Assert.True(bytes.Length > 100, $"{report.Key} {format.Format} was unexpectedly small.");

                switch (format.Format)
                {
                    case "pdf":
                        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
                        Assert.Contains("%%EOF", Encoding.ASCII.GetString(bytes));
                        break;
                    case "xlsx":
                        Assert.NotEmpty(ReadZipEntryXml(bytes, "xl/workbook.xml").Descendants());
                        var sheetText = ReadOpenXmlText(bytes, "xl/worksheets/sheet1.xml");
                        Assert.Contains(report.Title, sheetText);
                        Assert.NotEmpty(ReadXlsxDataRows(bytes));
                        break;
                    case "docx":
                        Assert.NotEmpty(ReadZipEntryXml(bytes, "word/styles.xml").Descendants());
                        var documentText = ReadOpenXmlText(bytes, "word/document.xml");
                        Assert.Contains(report.Title, documentText);
                        Assert.Contains("record", documentText);
                        break;
                    case "csv":
                        var lines = SplitCsvLines(Encoding.UTF8.GetString(bytes));
                        Assert.Equal(report.Header, lines[0]);
                        Assert.True(lines.Length > 1, $"{report.Key} CSV had no data rows.");
                        break;
                }
            }

            // Filtered CSV and Excel rows match the list endpoint for the same filters.
            var expectedRows = await ReadJsonArrayAsync(adminClient, $"/HRM/{report.Key["HRM.".Length..]}/List?{report.ListQuery}");
            Assert.NotEmpty(expectedRows);
            var csvLines = SplitCsvLines(Encoding.UTF8.GetString(await DownloadReportBytesAsync(
                adminClient, report.Key, "csv", report.Filter)));
            Assert.Equal(expectedRows.Count + 1, csvLines.Length);
            var csvText = string.Join("\n", csvLines.Skip(1));
            foreach (var employeeNo in expectedRows
                         .Select(row => row.GetProperty("employeeNo").GetString()!)
                         .Distinct())
            {
                Assert.Contains(employeeNo, csvText);
            }

            var xlsxBytes = await DownloadReportBytesAsync(adminClient, report.Key, "xlsx", report.Filter);
            var xlsxRows = ReadXlsxDataRows(xlsxBytes);
            Assert.Equal(expectedRows.Count, xlsxRows.Count);
            var xlsxText = ReadOpenXmlText(xlsxBytes, "xl/worksheets/sheet1.xml");
            Assert.Contains($"{expectedRows.Count} record", xlsxText);
        }

        // --- Tenant isolation on report downloads ---
        using var acmeClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var acmeToken = await GetAntiforgeryTokenAsync(acmeClient, "/Account/Login");
        await PostLoginAsync(acmeClient, acmeToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");

        foreach (var report in reports)
        {
            var acmeCsv = Encoding.UTF8.GetString(await DownloadReportBytesAsync(acmeClient, report.Key, "csv"));
            Assert.Contains("ACME-D001", acmeCsv);
            Assert.DoesNotContain("GLBX-D001", acmeCsv);

            var globexCsv = Encoding.UTF8.GetString(await DownloadReportBytesAsync(globexClient, report.Key, "csv"));
            Assert.Contains("GLBX-D001", globexCsv);
            Assert.DoesNotContain("ACME-D001", globexCsv);
        }

        // Supplying another tenant's branch filter reveals no rows.
        var acmeInsuranceRows = await ReadJsonArrayAsync(acmeClient, "/HRM/InsuranceReport/List");
        var acmeBranchId = acmeInsuranceRows[0].GetProperty("branchId").GetString()!;
        var foreignBranchBytes = await DownloadReportBytesAsync(
            globexClient, "HRM.InsuranceReport", "xlsx", $"branchId={acmeBranchId}");
        var foreignBranchSheet = ReadOpenXmlText(foreignBranchBytes, "xl/worksheets/sheet1.xml");
        Assert.Contains("0 records", foreignBranchSheet);
        Assert.Contains("Selected company", foreignBranchSheet);
        Assert.Empty(ReadXlsxDataRows(foreignBranchBytes));
        Assert.DoesNotContain("Acme Headquarters", foreignBranchSheet);

        // --- Standard users can download because the new report pages grant read access ---
        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userLoginToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userLoginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        foreach (var reportKey in new[] { "HRM.EmployeeBenefitSummary", "HRM.InsuranceReport", "HRM.WelfareExpenseReport" })
        {
            using var userPdf = await userClient.GetAsync($"/Reports/Download?report={reportKey}&format=pdf");
            Assert.Equal(HttpStatusCode.OK, userPdf.StatusCode);
            Assert.Equal("application/pdf", userPdf.Content.Headers.ContentType?.MediaType);
        }

        // --- Host users do not hold the HRM module grant, so report downloads are forbidden ---
        using var hostClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var hostLoginToken = await GetAntiforgeryTokenAsync(hostClient, "/Account/Login");
        await PostLoginAsync(hostClient, hostLoginToken, "host@multiterp.local", "Host@12345", tenantSlug: null);
        using (var hostDownload = await hostClient.GetAsync("/Reports/Download?report=HRM.InsuranceReport&format=pdf"))
        {
            Assert.Equal(HttpStatusCode.Redirect, hostDownload.StatusCode);
            Assert.Contains("AccessDenied", hostDownload.Headers.Location?.OriginalString ?? string.Empty);
        }
    }

    private static Guid FirstOptionId(JsonElement root, string propertyName) =>
        root.GetProperty(propertyName)[0].GetProperty("id").GetGuid();

    private static string ExtractUserId(string html, string email)
    {
        var match = Regex.Match(
            html,
            Regex.Escape(email) + ".*?Permissions/Edit\\?userId=([0-9a-fA-F-]{36})",
            RegexOptions.Singleline);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private static async Task EnsureLeaveYearAsync(
        HttpClient client,
        string token,
        int year,
        string name,
        bool isCurrent = false)
    {
        var response = await client.PostAsync(
            "/HRM/LeaveYearSelection/Create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Year"] = year.ToString(CultureInfo.InvariantCulture),
                ["Name"] = name,
                ["StartDate"] = $"{year}-01-01",
                ["EndDate"] = $"{year}-12-31",
                ["IsCurrent"] = isCurrent ? "true" : "false",
                ["IsClosed"] = "false",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        if (response.StatusCode != HttpStatusCode.OK)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("already exists", body, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(
            html,
            "__RequestVerificationToken.*?value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        Assert.True(match.Success, "Antiforgery token was not rendered on the login page.");
        return match.Groups[1].Value;
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        string token,
        string email,
        string password,
        string? tenantSlug)
    {
        var form = new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["TenantSlug"] = tenantSlug ?? string.Empty,
            ["RememberMe"] = "true",
            ["ReturnUrl"] = string.Empty,
            ["__RequestVerificationToken"] = token
        };

        return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(form));
    }

    private static async Task<byte[]> DownloadReportBytesAsync(
        HttpClient client,
        string report,
        string format,
        string? query = null)
    {
        var url = $"/Reports/Download?report={Uri.EscapeDataString(report)}&format={Uri.EscapeDataString(format)}";
        if (!string.IsNullOrWhiteSpace(query))
        {
            url += "&" + query;
        }

        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsByteArrayAsync();
    }

    private static async Task<List<JsonElement>> ReadJsonArrayAsync(HttpClient client, string url)
    {
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
    }

    private static XDocument ReadZipEntryXml(byte[] archiveBytes, string entryPath)
    {
        using var stream = new MemoryStream(archiveBytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var entry = archive.GetEntry(entryPath);
        Assert.NotNull(entry);
        using var entryStream = entry!.Open();
        return XDocument.Load(entryStream);
    }

    private static string ReadOpenXmlText(byte[] archiveBytes, string entryPath) =>
        string.Join(
            "\n",
            ReadZipEntryXml(archiveBytes, entryPath)
                .Descendants()
                .Where(element => element.Name.LocalName == "t")
                .Select(element => element.Value));

    private static List<List<string>> ReadXlsxDataRows(byte[] workbookBytes)
    {
        var sheet = ReadZipEntryXml(workbookBytes, "xl/worksheets/sheet1.xml");
        var rows = new List<List<string>>();
        foreach (var row in sheet.Descendants().Where(element => element.Name.LocalName == "row"))
        {
            var rowNumber = int.Parse(
                row.Attribute("r")?.Value ?? "0",
                CultureInfo.InvariantCulture);
            if (rowNumber < 5)
            {
                continue;
            }

            rows.Add(row.Elements()
                .Where(element => element.Name.LocalName == "c")
                .Select(cell =>
                    cell.Descendants().FirstOrDefault(child => child.Name.LocalName == "t")?.Value
                    ?? cell.Descendants().FirstOrDefault(child => child.Name.LocalName == "v")?.Value
                    ?? string.Empty)
                .ToList());
        }

        return rows;
    }

    private static string[] SplitCsvLines(string csv) =>
        csv.TrimStart('\uFEFF').Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
}

public sealed class MultiTerpAppFactory : WebApplicationFactory<Program>
{
    private const string DatabaseServer = "(localdb)\\MSSQLLocalDB";
    private readonly string _databaseName = $"MultiTERP_Integration_{Guid.NewGuid():N}";
    private string ConnectionString =>
        $"Server={DatabaseServer};Database={_databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Program.cs reads the connection string while registering services, before
        // ConfigureAppConfiguration is applied. Re-register the DbContext with an
        // isolated SQL Server database so every test run starts clean.
        builder.ConfigureTestServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>) ||
                            d.ServiceType == typeof(ApplicationDbContext))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                options.UseSqlServer(ConnectionString);
                options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        try
        {
            using var connection = new SqlConnection(
                $"Server={DatabaseServer};Database=master;Trusted_Connection=True;TrustServerCertificate=True");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText =
                $"IF DB_ID('{_databaseName}') IS NOT NULL " +
                $"BEGIN ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                $"DROP DATABASE [{_databaseName}]; END";
            command.ExecuteNonQuery();
        }
        catch (SqlException)
        {
            // Best-effort cleanup for test databases.
        }
    }
}
