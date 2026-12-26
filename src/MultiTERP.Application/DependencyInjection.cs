using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Accounts;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Administration.Services;
using MultiTERP.Application.Automation;
using MultiTERP.Application.Common.Behaviors;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Security;
using MultiTERP.Application.CRM;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Application.Reporting;
using MultiTERP.Application.Sales;

namespace MultiTERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddMemoryCache();
        services.AddSingleton<PermissionCache>();
        services.AddSingleton<CrmDashboardCache>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<ITenantManagementService, TenantManagementService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAuditService, AuditService>();

        services.AddScoped<ICustomerTypesService, CustomerTypesService>();
        services.AddScoped<ILeadSourcesService, LeadSourcesService>();
        services.AddScoped<ILeadStagesService, LeadStagesService>();
        services.AddScoped<ISalesPipelinesService, SalesPipelinesService>();
        services.AddScoped<IServicesService, ServicesService>();
        services.AddScoped<ICrmLeadsService, CrmLeadsService>();
        services.AddScoped<ICrmFollowUpsService, CrmFollowUpsService>();
        services.AddScoped<ICrmDashboardService, CrmDashboardService>();
        services.AddScoped<IMonthlyTargetsService, MonthlyTargetsService>();
        services.AddScoped<ISalesDocumentsService, SalesDocumentsService>();
        services.AddScoped<ISalesOrdersService, SalesOrdersService>();
        services.AddScoped<ICrmLeadsImportService, CrmLeadsImportService>();
        services.AddScoped<ILeadStageHistoriesService, LeadStageHistoriesService>();

        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<ICompanySetupService, CompanySetupService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<ISectionService, SectionService>();
        services.AddScoped<IDesignationService, DesignationService>();
        services.AddScoped<IJobGradeService, JobGradeService>();
        services.AddScoped<IEmployeeTypeService, EmployeeTypeService>();
        services.AddScoped<IShiftService, ShiftService>();
        services.AddScoped<IEmployeeInformationService, EmployeeInformationService>();
        services.AddScoped<IEmployeeTransferService, EmployeeTransferService>();
        services.AddScoped<IEmployeePromotionService, EmployeePromotionService>();
        services.AddScoped<IEmployeeTerminationService, EmployeeTerminationService>();
        services.AddScoped<IEmployeeNomineeService, EmployeeNomineeService>();
        services.AddScoped<IAttendancePolicyService, AttendancePolicyService>();
        services.AddScoped<IShiftScheduleService, ShiftScheduleService>();
        services.AddScoped<IEmployeeShiftAssignmentService, EmployeeShiftAssignmentService>();
        services.AddScoped<IShiftRotationService, ShiftRotationService>();
        services.AddScoped<IWeeklyOffSetupService, WeeklyOffSetupService>();
        services.AddScoped<IHolidayCalendarService, HolidayCalendarService>();
        services.AddScoped<IGraceTimeSetupService, GraceTimeSetupService>();
        services.AddScoped<IOfficeTimeSetupService, OfficeTimeSetupService>();
        services.AddScoped<ILateEarlyOutPolicyService, LateEarlyOutPolicyService>();
        services.AddScoped<IOvertimePolicyService, OvertimePolicyService>();
        services.AddScoped<IAttendanceDeviceSetupService, AttendanceDeviceSetupService>();
        services.AddScoped<IAttendanceLocationSetupService, AttendanceLocationSetupService>();
        services.AddScoped<AttendanceRecordService>();
        services.AddScoped<IDailyAttendanceService>(provider => provider.GetRequiredService<AttendanceRecordService>());
        services.AddScoped<IManualAttendanceService>(provider => provider.GetRequiredService<AttendanceRecordService>());
        services.AddScoped<IAttendanceCorrectionService>(provider => provider.GetRequiredService<AttendanceRecordService>());
        services.AddScoped<IMissingAttendanceService, MissingAttendanceService>();
        services.AddScoped<IAttendanceRegularizationService, AttendanceRegularizationService>();
        services.AddScoped<IAttendanceApprovalService, AttendanceApprovalService>();
        services.AddScoped<IEmployeeCheckInOutService, EmployeeCheckInOutService>();
        services.AddScoped<IBulkAttendanceService, BulkAttendanceService>();
        services.AddScoped<IAttendanceImportService, AttendanceImportService>();
        services.AddScoped<IAttendanceDeviceLogService, AttendanceDeviceLogService>();
        services.AddScoped<IEmployeeBiometricMappingService, EmployeeBiometricMappingService>();
        services.AddScoped<IAttendancePunchQueueService, AttendancePunchQueueService>();
        services.AddScoped<IDeviceConnectionService, DeviceConnectionService>();
        services.AddScoped<IDeviceSyncStatusService, DeviceSyncStatusService>();
        services.AddScoped<IAttendanceDeviceIngressService, AttendanceDeviceIngressService>();
        services.AddScoped<IPunchMachineAttendanceService, PunchMachineAttendanceService>();
        services.AddScoped<IAttendanceMonitoringService, AttendanceMonitoringService>();
        services.AddScoped<IOvertimeRequestService, OvertimeRequestService>();
        services.AddScoped<IOvertimeEntryService, OvertimeEntryService>();
        services.AddScoped<IOvertimeApprovalService, OvertimeApprovalService>();
        services.AddScoped<IOvertimeCalculationService, OvertimeCalculationService>();
        services.AddScoped<IOvertimeSummaryService, OvertimeSummaryService>();
        services.AddScoped<IOvertimeAdjustmentService, OvertimeAdjustmentService>();
        services.AddScoped<ILeaveSetupService, LeaveSetupService>();
        services.AddScoped<ILeaveTypeService, LeaveTypeService>();
        services.AddScoped<ILeavePolicyService, LeavePolicyService>();
        services.AddScoped<ILeaveEntitlementService, LeaveEntitlementService>();
        services.AddScoped<ILeaveCarryForwardRuleService, LeaveCarryForwardRuleService>();
        services.AddScoped<ILeaveEncashmentRuleService, LeaveEncashmentRuleService>();
        services.AddScoped<ILeaveOpeningBalanceService, LeaveOpeningBalanceService>();
        services.AddScoped<ILeaveYearSettingService, LeaveYearSettingService>();
        services.AddScoped<ILeaveApplicationService, LeaveApplicationService>();
        services.AddScoped<ILeaveDayTypeService, LeaveDayTypeService>();
        services.AddScoped<ILeaveReasonService, LeaveReasonService>();
        services.AddScoped<ILeaveSupportingDocumentService, LeaveSupportingDocumentService>();
        services.AddScoped<ILeavePendingApplicationService, LeavePendingApplicationService>();
        services.AddScoped<ILeaveApproveRejectService, LeaveApproveRejectService>();
        services.AddScoped<ILeaveApprovalLevelService, LeaveApprovalLevelService>();
        services.AddScoped<ILeaveApprovalService, LeaveApprovalService>();
        services.AddScoped<ILeaveAdjustmentService, LeaveAdjustmentService>();
        services.AddScoped<ILeaveBalanceService, LeaveBalanceService>();
        services.AddScoped<IHrmAnalyticsReportService, HrmAnalyticsReportService>();
        services.AddScoped<ILeaveHistoryService, LeaveHistoryService>();
        services.AddScoped<ILeaveBalanceAdjustmentService, LeaveBalanceAdjustmentService>();
        services.AddScoped<ILeaveManualCorrectionService, LeaveManualCorrectionService>();
        services.AddScoped<ILeaveAdjustmentReasonService, LeaveAdjustmentReasonService>();
        services.AddScoped<ILeaveEmployeeBalanceService, LeaveEmployeeBalanceService>();
        services.AddScoped<ILeaveBalanceSummaryService, LeaveBalanceSummaryService>();
        services.AddScoped<ILeaveCompanyDepartmentBalanceService, LeaveCompanyDepartmentBalanceService>();
        services.AddScoped<ILeaveEmployeeHistoryService, LeaveEmployeeHistoryService>();
        services.AddScoped<ILeaveHistoryStatusService, LeaveHistoryStatusService>();
        services.AddScoped<ILeavePreviousRecordsService, LeavePreviousRecordsService>();
        services.AddScoped<ISalaryComponentService, SalaryComponentService>();
        services.AddScoped<ISalaryStructureService, SalaryStructureService>();
        services.AddScoped<IEmployeeSalaryAssignmentService, EmployeeSalaryAssignmentService>();
        services.AddScoped<IPayrollPolicyRuleService, PayrollPolicyRuleService>();
        services.AddScoped<ISalaryIncrementService, SalaryIncrementService>();
        services.AddScoped<IBonusIncentiveService, BonusIncentiveService>();
        services.AddScoped<IPayrollDeductionService, PayrollDeductionService>();
        services.AddScoped<IPayrollInputService, PayrollInputService>();
        services.AddScoped<IPayrollProcessingService, PayrollProcessingService>();
        services.AddScoped<IPayrollReviewService, PayrollReviewService>();
        services.AddScoped<IPayrollApprovalService, PayrollApprovalService>();
        services.AddScoped<IPayrollDisbursementService, PayrollDisbursementService>();
        services.AddScoped<ISalarySheetService, SalarySheetService>();
        services.AddScoped<IEmployeePayslipService, EmployeePayslipService>();
        services.AddScoped<IPayrollSummaryService, PayrollSummaryService>();

        services.AddScoped<IEmployeeBenefitAssignmentService, EmployeeBenefitAssignmentService>();
        services.AddScoped<IEmployeeBenefitRegisterService, EmployeeBenefitRegisterService>();
        services.AddScoped<IBonusSetupService, BonusSetupService>();
        services.AddScoped<IFestivalBonusService, FestivalBonusService>();
        services.AddScoped<IProvidentFundSetupService, ProvidentFundSetupService>();
        services.AddScoped<IEmployeePfContributionService, EmployeePfContributionService>();
        services.AddScoped<IPfStatementService, PfStatementService>();
        services.AddScoped<IGratuityPolicySetupService, GratuityPolicySetupService>();
        services.AddScoped<IGratuityCalculationService, GratuityCalculationService>();
        services.AddScoped<IGratuitySettlementService, GratuitySettlementService>();
        services.AddScoped<IEmployeeLoanApplicationService, EmployeeLoanApplicationService>();
        services.AddScoped<IEmployeeLoanApprovalService, EmployeeLoanApprovalService>();
        services.AddScoped<IEmployeeLoanDisbursementService, EmployeeLoanDisbursementService>();
        services.AddScoped<IEmployeeLoanRecoveryService, EmployeeLoanRecoveryService>();

        services.AddScoped<IInsurancePolicySetupService, InsurancePolicySetupService>();
        services.AddScoped<IEmployeeInsuranceEnrollmentService, EmployeeInsuranceEnrollmentService>();
        services.AddScoped<IInsuranceClaimService, InsuranceClaimService>();
        services.AddScoped<IMedicalBenefitSetupService, MedicalBenefitSetupService>();
        services.AddScoped<IMedicalClaimEntryService, MedicalClaimEntryService>();
        services.AddScoped<IMedicalClaimApprovalService, MedicalClaimApprovalService>();
        services.AddScoped<IWelfareFundSetupService, WelfareFundSetupService>();
        services.AddScoped<IEmployeeWelfareRequestService, EmployeeWelfareRequestService>();
        services.AddScoped<IWelfareAssistanceApprovalService, WelfareAssistanceApprovalService>();
        services.AddScoped<IEmployeeBenefitSummaryService, EmployeeBenefitSummaryService>();
        services.AddScoped<IInsuranceReportService, InsuranceReportService>();
        services.AddScoped<IMedicalClaimReportService, MedicalClaimReportService>();
        services.AddScoped<IWelfareExpenseReportService, WelfareExpenseReportService>();

        // Global report export framework. New modules only need to register an
        // IReportProvider and call App.report.register(...) on the page.
        services.AddScoped<IReportProvider, SalarySheetReportProvider>();
        services.AddScoped<IReportProvider, EmployeePayslipReportProvider>();
        services.AddScoped<IReportProvider, PayrollSummaryReportProvider>();
        services.AddScoped<IReportProvider, EmployeeBenefitSummaryReportProvider>();
        services.AddScoped<IReportProvider, BonusReportProvider>();
        services.AddScoped<IReportProvider, ProvidentFundReportProvider>();
        services.AddScoped<IReportProvider, GratuityReportProvider>();
        services.AddScoped<IReportProvider, EmployeeLoanReportProvider>();
        services.AddScoped<IReportProvider, InsuranceReportProvider>();
        services.AddScoped<IReportProvider, MedicalClaimReportProvider>();
        services.AddScoped<IReportProvider, WelfareExpenseReportProvider>();

        // Metadata-driven HRM analytics report exports (one provider per page key).
        foreach (var definition in HrmAnalyticsReportCatalog.All)
        {
            var reportKey = definition.Key;
            services.AddScoped<IReportProvider>(provider => new HrmAnalyticsReportProvider(
                reportKey,
                provider.GetRequiredService<IHrmAnalyticsReportService>()));
        }

        services.AddScoped<IReportProviderRegistry, ReportProviderRegistry>();
        services.AddScoped<IReportExportService, ReportExportService>();

        services.AddScoped<IChartOfAccountsService, ChartOfAccountsService>();
        services.AddScoped<IVoucherEntriesService, VoucherEntriesService>();
        services.AddScoped<IGeneralLedgerService, GeneralLedgerService>();
        services.AddScoped<ITrialBalanceService, TrialBalanceService>();
        services.AddScoped<IFinancialStatementsService, FinancialStatementsService>();

        services.AddScoped<IDeliverySettingsService, DeliverySettingsService>();
        services.AddScoped<IAutomationSheetService, AutomationSheetService>();
        services.AddScoped<IAutomationSheetIngestService, AutomationSheetIngestService>();
        services.AddScoped<IFacebookMessengerService, FacebookMessengerService>();
        services.AddScoped<IFacebookMessengerIngestService, FacebookMessengerIngestService>();

        return services;
    }
}
