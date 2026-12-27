using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHrmOrganizationSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmWelfareFundSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmWelfareFundSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmWelfareFundSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmWeeklyOffSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmWeeklyOffSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmWeeklyOffSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmShiftSchedules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmShiftSchedules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmShiftSchedules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmShifts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmShifts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmShifts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmShiftRotations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmShiftRotations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmShiftRotations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmShiftRotationItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmShiftRotationItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmShiftRotationItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmSalaryStructures",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmSalaryStructures",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmSalaryStructureItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmSalaryStructureItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmSalaryStructureItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmSalaryIncrementAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmSalaryIncrementAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmSalaryComponents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmSalaryComponents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmSalaryComponents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmProvidentFundSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmProvidentFundSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmProvidentFundSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmPayrollRuns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmPayrollRuns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmPayrollRunLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmPayrollRunLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmPayrollRunLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmPayrollPolicyRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmPayrollPolicyRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmPayrollInputs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmPayrollInputs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmPayrollDeductionAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmPayrollDeductionAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmOvertimeRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmOvertimeRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmOvertimeRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmOvertimePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmOvertimePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmOvertimePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmOvertimeEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmOvertimeEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmOvertimeEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmOvertimeAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmOvertimeAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmOvertimeAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmOfficeTimeSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmOfficeTimeSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmOfficeTimeSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmMedicalClaimEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmMedicalClaimEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmMedicalBenefitSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmMedicalBenefitSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmMedicalBenefitSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveYearSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveYearSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveYearSettings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveSupportingDocuments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveSupportingDocuments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveSupportingDocuments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveReasons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveReasons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveReasons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeavePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeavePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeavePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveOpeningBalances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveOpeningBalances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveOpeningBalances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveManualCorrections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveManualCorrections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveManualCorrections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveEntitlements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveEntitlements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveEntitlements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveEncashmentRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveEncashmentRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveEncashmentRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveDayTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveDayTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveDayTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveCarryForwardRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveCarryForwardRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveCarryForwardRules",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveBalanceAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveBalanceAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveBalanceAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveApprovals",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveApprovals",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveApprovals",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveApprovalLevels",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveApprovalLevels",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveApprovalLevels",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveApplications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveApplications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveApplications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveAdjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmLeaveAdjustmentReasons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmLeaveAdjustmentReasons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmLeaveAdjustmentReasons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmJobGrades",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmJobGrades",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmJobGrades",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmInsurancePolicySetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmInsurancePolicySetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmInsurancePolicySetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmInsuranceClaims",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmInsuranceClaims",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmHolidayCalendars",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmHolidayCalendars",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmHolidayCalendars",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmGratuitySettlements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmGratuitySettlements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmGratuityPolicySetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmGratuityPolicySetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmGratuityPolicySetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmGratuityCalculations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmGratuityCalculations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmFestivalBonusEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmFestivalBonusEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeWelfareRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeWelfareRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeTypes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeTransfers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeTransfers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeTransfers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeTerminations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeTerminations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeTerminations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeShiftAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeShiftAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeShiftAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeSalaryDetails",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeSalaryDetails",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeSalaryDetails",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeSalaryAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeSalaryAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeePromotions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeePromotions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeePromotions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeePfContributions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeePfContributions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeParents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeParents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeParents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeNominees",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeNominees",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeNominees",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeLoanRecoveries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeLoanRecoveries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeLoanApplications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeLoanApplications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeJobResponsibilities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeJobResponsibilities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeJobResponsibilities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeInsuranceEnrollments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeFiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeFiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeFiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeEmploymentRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeEmploymentRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeEmploymentRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeEmergencyContacts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeEmergencyContacts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeEmergencyContacts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeEducations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeEducations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeEducations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeChildren",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeChildren",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeChildren",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeBiometricMappings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeBiometricMappings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeBiometricMappings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeBenefitAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeBenefitAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmEmployeeAcademicRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmEmployeeAcademicRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmEmployeeAcademicRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmDesignations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmDesignations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmDesignations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmBonusSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmBonusSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmBonusSetups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmBonusIncentiveEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmBonusIncentiveEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendanceRegularizations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendanceRegularizations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendanceRegularizations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendancePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendancePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendancePolicies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendanceLocations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendanceLocations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendanceLocations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendanceImportBatches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendanceImportBatches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendanceImportBatches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendanceDevices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendanceDevices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendanceDevices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendanceDeviceLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendanceDeviceLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendanceDeviceLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendanceDeviceConnections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendanceDeviceConnections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendanceDeviceConnections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HrmWelfareFundSetups_BranchId",
                table: "HrmWelfareFundSetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmWelfareFundSetups_DepartmentId",
                table: "HrmWelfareFundSetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmWelfareFundSetups_SectionId",
                table: "HrmWelfareFundSetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmWelfareFundSetups_TenantId_BranchId",
                table: "HrmWelfareFundSetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmWelfareFundSetups_TenantId_DepartmentId",
                table: "HrmWelfareFundSetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmWelfareFundSetups_TenantId_SectionId",
                table: "HrmWelfareFundSetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmWeeklyOffSetups_BranchId",
                table: "HrmWeeklyOffSetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmWeeklyOffSetups_DepartmentId",
                table: "HrmWeeklyOffSetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmWeeklyOffSetups_SectionId",
                table: "HrmWeeklyOffSetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmWeeklyOffSetups_TenantId_BranchId",
                table: "HrmWeeklyOffSetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmWeeklyOffSetups_TenantId_DepartmentId",
                table: "HrmWeeklyOffSetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmWeeklyOffSetups_TenantId_SectionId",
                table: "HrmWeeklyOffSetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftSchedules_BranchId",
                table: "HrmShiftSchedules",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftSchedules_DepartmentId",
                table: "HrmShiftSchedules",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftSchedules_SectionId",
                table: "HrmShiftSchedules",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftSchedules_TenantId_BranchId",
                table: "HrmShiftSchedules",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftSchedules_TenantId_DepartmentId",
                table: "HrmShiftSchedules",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftSchedules_TenantId_SectionId",
                table: "HrmShiftSchedules",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShifts_BranchId",
                table: "HrmShifts",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShifts_DepartmentId",
                table: "HrmShifts",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShifts_SectionId",
                table: "HrmShifts",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShifts_TenantId_BranchId",
                table: "HrmShifts",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShifts_TenantId_DepartmentId",
                table: "HrmShifts",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShifts_TenantId_SectionId",
                table: "HrmShifts",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotations_BranchId",
                table: "HrmShiftRotations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotations_DepartmentId",
                table: "HrmShiftRotations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotations_SectionId",
                table: "HrmShiftRotations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotations_TenantId_BranchId",
                table: "HrmShiftRotations",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotations_TenantId_DepartmentId",
                table: "HrmShiftRotations",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotations_TenantId_SectionId",
                table: "HrmShiftRotations",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotationItems_BranchId",
                table: "HrmShiftRotationItems",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotationItems_DepartmentId",
                table: "HrmShiftRotationItems",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotationItems_SectionId",
                table: "HrmShiftRotationItems",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotationItems_TenantId_BranchId",
                table: "HrmShiftRotationItems",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotationItems_TenantId_DepartmentId",
                table: "HrmShiftRotationItems",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmShiftRotationItems_TenantId_SectionId",
                table: "HrmShiftRotationItems",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructures_DepartmentId",
                table: "HrmSalaryStructures",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructures_SectionId",
                table: "HrmSalaryStructures",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructures_TenantId_DepartmentId",
                table: "HrmSalaryStructures",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructures_TenantId_SectionId",
                table: "HrmSalaryStructures",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructureItems_BranchId",
                table: "HrmSalaryStructureItems",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructureItems_DepartmentId",
                table: "HrmSalaryStructureItems",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructureItems_SectionId",
                table: "HrmSalaryStructureItems",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructureItems_TenantId_BranchId",
                table: "HrmSalaryStructureItems",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructureItems_TenantId_DepartmentId",
                table: "HrmSalaryStructureItems",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryStructureItems_TenantId_SectionId",
                table: "HrmSalaryStructureItems",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryIncrementAdjustments_DepartmentId",
                table: "HrmSalaryIncrementAdjustments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryIncrementAdjustments_SectionId",
                table: "HrmSalaryIncrementAdjustments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryIncrementAdjustments_TenantId_DepartmentId",
                table: "HrmSalaryIncrementAdjustments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryIncrementAdjustments_TenantId_SectionId",
                table: "HrmSalaryIncrementAdjustments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryComponents_BranchId",
                table: "HrmSalaryComponents",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryComponents_DepartmentId",
                table: "HrmSalaryComponents",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryComponents_SectionId",
                table: "HrmSalaryComponents",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryComponents_TenantId_BranchId",
                table: "HrmSalaryComponents",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryComponents_TenantId_DepartmentId",
                table: "HrmSalaryComponents",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmSalaryComponents_TenantId_SectionId",
                table: "HrmSalaryComponents",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_BranchId",
                table: "HrmProvidentFundSetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_DepartmentId",
                table: "HrmProvidentFundSetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_SectionId",
                table: "HrmProvidentFundSetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_BranchId",
                table: "HrmProvidentFundSetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_DepartmentId",
                table: "HrmProvidentFundSetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_SectionId",
                table: "HrmProvidentFundSetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRuns_DepartmentId",
                table: "HrmPayrollRuns",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRuns_SectionId",
                table: "HrmPayrollRuns",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRuns_TenantId_DepartmentId",
                table: "HrmPayrollRuns",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRuns_TenantId_SectionId",
                table: "HrmPayrollRuns",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRunLines_BranchId",
                table: "HrmPayrollRunLines",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRunLines_DepartmentId",
                table: "HrmPayrollRunLines",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRunLines_SectionId",
                table: "HrmPayrollRunLines",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRunLines_TenantId_BranchId",
                table: "HrmPayrollRunLines",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRunLines_TenantId_DepartmentId",
                table: "HrmPayrollRunLines",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollRunLines_TenantId_SectionId",
                table: "HrmPayrollRunLines",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollPolicyRules_DepartmentId",
                table: "HrmPayrollPolicyRules",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollPolicyRules_SectionId",
                table: "HrmPayrollPolicyRules",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollPolicyRules_TenantId_DepartmentId",
                table: "HrmPayrollPolicyRules",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollPolicyRules_TenantId_SectionId",
                table: "HrmPayrollPolicyRules",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollInputs_DepartmentId",
                table: "HrmPayrollInputs",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollInputs_SectionId",
                table: "HrmPayrollInputs",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollInputs_TenantId_DepartmentId",
                table: "HrmPayrollInputs",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollInputs_TenantId_SectionId",
                table: "HrmPayrollInputs",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollDeductionAdjustments_DepartmentId",
                table: "HrmPayrollDeductionAdjustments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollDeductionAdjustments_SectionId",
                table: "HrmPayrollDeductionAdjustments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollDeductionAdjustments_TenantId_DepartmentId",
                table: "HrmPayrollDeductionAdjustments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmPayrollDeductionAdjustments_TenantId_SectionId",
                table: "HrmPayrollDeductionAdjustments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_BranchId",
                table: "HrmOvertimeRequests",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_DepartmentId",
                table: "HrmOvertimeRequests",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_SectionId",
                table: "HrmOvertimeRequests",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_TenantId_BranchId",
                table: "HrmOvertimeRequests",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_TenantId_DepartmentId",
                table: "HrmOvertimeRequests",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_TenantId_SectionId",
                table: "HrmOvertimeRequests",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimePolicies_BranchId",
                table: "HrmOvertimePolicies",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimePolicies_DepartmentId",
                table: "HrmOvertimePolicies",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimePolicies_SectionId",
                table: "HrmOvertimePolicies",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimePolicies_TenantId_BranchId",
                table: "HrmOvertimePolicies",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimePolicies_TenantId_DepartmentId",
                table: "HrmOvertimePolicies",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimePolicies_TenantId_SectionId",
                table: "HrmOvertimePolicies",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_BranchId",
                table: "HrmOvertimeEntries",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_DepartmentId",
                table: "HrmOvertimeEntries",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_SectionId",
                table: "HrmOvertimeEntries",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_TenantId_BranchId",
                table: "HrmOvertimeEntries",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_TenantId_DepartmentId",
                table: "HrmOvertimeEntries",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_TenantId_SectionId",
                table: "HrmOvertimeEntries",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_BranchId",
                table: "HrmOvertimeAdjustments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_DepartmentId",
                table: "HrmOvertimeAdjustments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_SectionId",
                table: "HrmOvertimeAdjustments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_BranchId",
                table: "HrmOvertimeAdjustments",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_DepartmentId",
                table: "HrmOvertimeAdjustments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_SectionId",
                table: "HrmOvertimeAdjustments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOfficeTimeSetups_BranchId",
                table: "HrmOfficeTimeSetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOfficeTimeSetups_DepartmentId",
                table: "HrmOfficeTimeSetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOfficeTimeSetups_SectionId",
                table: "HrmOfficeTimeSetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOfficeTimeSetups_TenantId_BranchId",
                table: "HrmOfficeTimeSetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOfficeTimeSetups_TenantId_DepartmentId",
                table: "HrmOfficeTimeSetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOfficeTimeSetups_TenantId_SectionId",
                table: "HrmOfficeTimeSetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalClaimEntries_DepartmentId",
                table: "HrmMedicalClaimEntries",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalClaimEntries_SectionId",
                table: "HrmMedicalClaimEntries",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalClaimEntries_TenantId_DepartmentId",
                table: "HrmMedicalClaimEntries",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalClaimEntries_TenantId_SectionId",
                table: "HrmMedicalClaimEntries",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalBenefitSetups_BranchId",
                table: "HrmMedicalBenefitSetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalBenefitSetups_DepartmentId",
                table: "HrmMedicalBenefitSetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalBenefitSetups_SectionId",
                table: "HrmMedicalBenefitSetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalBenefitSetups_TenantId_BranchId",
                table: "HrmMedicalBenefitSetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalBenefitSetups_TenantId_DepartmentId",
                table: "HrmMedicalBenefitSetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmMedicalBenefitSetups_TenantId_SectionId",
                table: "HrmMedicalBenefitSetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveYearSettings_BranchId",
                table: "HrmLeaveYearSettings",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveYearSettings_DepartmentId",
                table: "HrmLeaveYearSettings",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveYearSettings_SectionId",
                table: "HrmLeaveYearSettings",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveYearSettings_TenantId_BranchId",
                table: "HrmLeaveYearSettings",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveYearSettings_TenantId_DepartmentId",
                table: "HrmLeaveYearSettings",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveYearSettings_TenantId_SectionId",
                table: "HrmLeaveYearSettings",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveTypes_BranchId",
                table: "HrmLeaveTypes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveTypes_DepartmentId",
                table: "HrmLeaveTypes",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveTypes_SectionId",
                table: "HrmLeaveTypes",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveTypes_TenantId_BranchId",
                table: "HrmLeaveTypes",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveTypes_TenantId_DepartmentId",
                table: "HrmLeaveTypes",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveTypes_TenantId_SectionId",
                table: "HrmLeaveTypes",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveSupportingDocuments_BranchId",
                table: "HrmLeaveSupportingDocuments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveSupportingDocuments_DepartmentId",
                table: "HrmLeaveSupportingDocuments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveSupportingDocuments_SectionId",
                table: "HrmLeaveSupportingDocuments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveSupportingDocuments_TenantId_BranchId",
                table: "HrmLeaveSupportingDocuments",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveSupportingDocuments_TenantId_DepartmentId",
                table: "HrmLeaveSupportingDocuments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveSupportingDocuments_TenantId_SectionId",
                table: "HrmLeaveSupportingDocuments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveReasons_BranchId",
                table: "HrmLeaveReasons",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveReasons_DepartmentId",
                table: "HrmLeaveReasons",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveReasons_SectionId",
                table: "HrmLeaveReasons",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveReasons_TenantId_BranchId",
                table: "HrmLeaveReasons",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveReasons_TenantId_DepartmentId",
                table: "HrmLeaveReasons",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveReasons_TenantId_SectionId",
                table: "HrmLeaveReasons",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeavePolicies_BranchId",
                table: "HrmLeavePolicies",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeavePolicies_DepartmentId",
                table: "HrmLeavePolicies",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeavePolicies_SectionId",
                table: "HrmLeavePolicies",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeavePolicies_TenantId_BranchId",
                table: "HrmLeavePolicies",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeavePolicies_TenantId_DepartmentId",
                table: "HrmLeavePolicies",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeavePolicies_TenantId_SectionId",
                table: "HrmLeavePolicies",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveOpeningBalances_BranchId",
                table: "HrmLeaveOpeningBalances",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveOpeningBalances_DepartmentId",
                table: "HrmLeaveOpeningBalances",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveOpeningBalances_SectionId",
                table: "HrmLeaveOpeningBalances",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveOpeningBalances_TenantId_BranchId",
                table: "HrmLeaveOpeningBalances",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveOpeningBalances_TenantId_DepartmentId",
                table: "HrmLeaveOpeningBalances",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveOpeningBalances_TenantId_SectionId",
                table: "HrmLeaveOpeningBalances",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveManualCorrections_BranchId",
                table: "HrmLeaveManualCorrections",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveManualCorrections_DepartmentId",
                table: "HrmLeaveManualCorrections",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveManualCorrections_SectionId",
                table: "HrmLeaveManualCorrections",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveManualCorrections_TenantId_BranchId",
                table: "HrmLeaveManualCorrections",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveManualCorrections_TenantId_DepartmentId",
                table: "HrmLeaveManualCorrections",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveManualCorrections_TenantId_SectionId",
                table: "HrmLeaveManualCorrections",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_BranchId",
                table: "HrmLeaveEntitlements",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_DepartmentId",
                table: "HrmLeaveEntitlements",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_SectionId",
                table: "HrmLeaveEntitlements",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_BranchId",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_DepartmentId",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_SectionId",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEncashmentRules_BranchId",
                table: "HrmLeaveEncashmentRules",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEncashmentRules_DepartmentId",
                table: "HrmLeaveEncashmentRules",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEncashmentRules_SectionId",
                table: "HrmLeaveEncashmentRules",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEncashmentRules_TenantId_BranchId",
                table: "HrmLeaveEncashmentRules",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEncashmentRules_TenantId_DepartmentId",
                table: "HrmLeaveEncashmentRules",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEncashmentRules_TenantId_SectionId",
                table: "HrmLeaveEncashmentRules",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveDayTypes_BranchId",
                table: "HrmLeaveDayTypes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveDayTypes_DepartmentId",
                table: "HrmLeaveDayTypes",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveDayTypes_SectionId",
                table: "HrmLeaveDayTypes",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveDayTypes_TenantId_BranchId",
                table: "HrmLeaveDayTypes",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveDayTypes_TenantId_DepartmentId",
                table: "HrmLeaveDayTypes",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveDayTypes_TenantId_SectionId",
                table: "HrmLeaveDayTypes",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveCarryForwardRules_BranchId",
                table: "HrmLeaveCarryForwardRules",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveCarryForwardRules_DepartmentId",
                table: "HrmLeaveCarryForwardRules",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveCarryForwardRules_SectionId",
                table: "HrmLeaveCarryForwardRules",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveCarryForwardRules_TenantId_BranchId",
                table: "HrmLeaveCarryForwardRules",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveCarryForwardRules_TenantId_DepartmentId",
                table: "HrmLeaveCarryForwardRules",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveCarryForwardRules_TenantId_SectionId",
                table: "HrmLeaveCarryForwardRules",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveBalanceAdjustments_BranchId",
                table: "HrmLeaveBalanceAdjustments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveBalanceAdjustments_DepartmentId",
                table: "HrmLeaveBalanceAdjustments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveBalanceAdjustments_SectionId",
                table: "HrmLeaveBalanceAdjustments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveBalanceAdjustments_TenantId_BranchId",
                table: "HrmLeaveBalanceAdjustments",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveBalanceAdjustments_TenantId_DepartmentId",
                table: "HrmLeaveBalanceAdjustments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveBalanceAdjustments_TenantId_SectionId",
                table: "HrmLeaveBalanceAdjustments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovals_BranchId",
                table: "HrmLeaveApprovals",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovals_DepartmentId",
                table: "HrmLeaveApprovals",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovals_SectionId",
                table: "HrmLeaveApprovals",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovals_TenantId_BranchId",
                table: "HrmLeaveApprovals",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovals_TenantId_DepartmentId",
                table: "HrmLeaveApprovals",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovals_TenantId_SectionId",
                table: "HrmLeaveApprovals",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovalLevels_BranchId",
                table: "HrmLeaveApprovalLevels",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovalLevels_DepartmentId",
                table: "HrmLeaveApprovalLevels",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovalLevels_SectionId",
                table: "HrmLeaveApprovalLevels",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovalLevels_TenantId_BranchId",
                table: "HrmLeaveApprovalLevels",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovalLevels_TenantId_DepartmentId",
                table: "HrmLeaveApprovalLevels",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApprovalLevels_TenantId_SectionId",
                table: "HrmLeaveApprovalLevels",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApplications_BranchId",
                table: "HrmLeaveApplications",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApplications_DepartmentId",
                table: "HrmLeaveApplications",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApplications_SectionId",
                table: "HrmLeaveApplications",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApplications_TenantId_BranchId",
                table: "HrmLeaveApplications",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApplications_TenantId_DepartmentId",
                table: "HrmLeaveApplications",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveApplications_TenantId_SectionId",
                table: "HrmLeaveApplications",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustments_BranchId",
                table: "HrmLeaveAdjustments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustments_DepartmentId",
                table: "HrmLeaveAdjustments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustments_SectionId",
                table: "HrmLeaveAdjustments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustments_TenantId_BranchId",
                table: "HrmLeaveAdjustments",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustments_TenantId_DepartmentId",
                table: "HrmLeaveAdjustments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustments_TenantId_SectionId",
                table: "HrmLeaveAdjustments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustmentReasons_BranchId",
                table: "HrmLeaveAdjustmentReasons",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustmentReasons_DepartmentId",
                table: "HrmLeaveAdjustmentReasons",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustmentReasons_SectionId",
                table: "HrmLeaveAdjustmentReasons",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustmentReasons_TenantId_BranchId",
                table: "HrmLeaveAdjustmentReasons",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustmentReasons_TenantId_DepartmentId",
                table: "HrmLeaveAdjustmentReasons",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveAdjustmentReasons_TenantId_SectionId",
                table: "HrmLeaveAdjustmentReasons",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmJobGrades_BranchId",
                table: "HrmJobGrades",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmJobGrades_DepartmentId",
                table: "HrmJobGrades",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmJobGrades_SectionId",
                table: "HrmJobGrades",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmJobGrades_TenantId_BranchId",
                table: "HrmJobGrades",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmJobGrades_TenantId_DepartmentId",
                table: "HrmJobGrades",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmJobGrades_TenantId_SectionId",
                table: "HrmJobGrades",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsurancePolicySetups_BranchId",
                table: "HrmInsurancePolicySetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsurancePolicySetups_DepartmentId",
                table: "HrmInsurancePolicySetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsurancePolicySetups_SectionId",
                table: "HrmInsurancePolicySetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsurancePolicySetups_TenantId_BranchId",
                table: "HrmInsurancePolicySetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsurancePolicySetups_TenantId_DepartmentId",
                table: "HrmInsurancePolicySetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsurancePolicySetups_TenantId_SectionId",
                table: "HrmInsurancePolicySetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsuranceClaims_DepartmentId",
                table: "HrmInsuranceClaims",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsuranceClaims_SectionId",
                table: "HrmInsuranceClaims",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsuranceClaims_TenantId_DepartmentId",
                table: "HrmInsuranceClaims",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmInsuranceClaims_TenantId_SectionId",
                table: "HrmInsuranceClaims",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmHolidayCalendars_BranchId",
                table: "HrmHolidayCalendars",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmHolidayCalendars_DepartmentId",
                table: "HrmHolidayCalendars",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmHolidayCalendars_SectionId",
                table: "HrmHolidayCalendars",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmHolidayCalendars_TenantId_BranchId",
                table: "HrmHolidayCalendars",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmHolidayCalendars_TenantId_DepartmentId",
                table: "HrmHolidayCalendars",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmHolidayCalendars_TenantId_SectionId",
                table: "HrmHolidayCalendars",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_DepartmentId",
                table: "HrmGratuitySettlements",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_SectionId",
                table: "HrmGratuitySettlements",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_TenantId_DepartmentId",
                table: "HrmGratuitySettlements",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_TenantId_SectionId",
                table: "HrmGratuitySettlements",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_BranchId",
                table: "HrmGratuityPolicySetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_DepartmentId",
                table: "HrmGratuityPolicySetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_SectionId",
                table: "HrmGratuityPolicySetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_BranchId",
                table: "HrmGratuityPolicySetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_DepartmentId",
                table: "HrmGratuityPolicySetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_SectionId",
                table: "HrmGratuityPolicySetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_DepartmentId",
                table: "HrmGratuityCalculations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_SectionId",
                table: "HrmGratuityCalculations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_TenantId_DepartmentId",
                table: "HrmGratuityCalculations",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_TenantId_SectionId",
                table: "HrmGratuityCalculations",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_DepartmentId",
                table: "HrmFestivalBonusEntries",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_SectionId",
                table: "HrmFestivalBonusEntries",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_DepartmentId",
                table: "HrmFestivalBonusEntries",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_SectionId",
                table: "HrmFestivalBonusEntries",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeWelfareRequests_DepartmentId",
                table: "HrmEmployeeWelfareRequests",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeWelfareRequests_SectionId",
                table: "HrmEmployeeWelfareRequests",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeWelfareRequests_TenantId_DepartmentId",
                table: "HrmEmployeeWelfareRequests",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeWelfareRequests_TenantId_SectionId",
                table: "HrmEmployeeWelfareRequests",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTypes_BranchId",
                table: "HrmEmployeeTypes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTypes_DepartmentId",
                table: "HrmEmployeeTypes",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTypes_SectionId",
                table: "HrmEmployeeTypes",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTypes_TenantId_BranchId",
                table: "HrmEmployeeTypes",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTypes_TenantId_DepartmentId",
                table: "HrmEmployeeTypes",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTypes_TenantId_SectionId",
                table: "HrmEmployeeTypes",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_BranchId",
                table: "HrmEmployeeTransfers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_DepartmentId",
                table: "HrmEmployeeTransfers",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_SectionId",
                table: "HrmEmployeeTransfers",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_BranchId",
                table: "HrmEmployeeTransfers",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_DepartmentId",
                table: "HrmEmployeeTransfers",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_SectionId",
                table: "HrmEmployeeTransfers",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_BranchId",
                table: "HrmEmployeeTerminations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_DepartmentId",
                table: "HrmEmployeeTerminations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_SectionId",
                table: "HrmEmployeeTerminations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_BranchId",
                table: "HrmEmployeeTerminations",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_DepartmentId",
                table: "HrmEmployeeTerminations",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_SectionId",
                table: "HrmEmployeeTerminations",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeShiftAssignments_BranchId",
                table: "HrmEmployeeShiftAssignments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeShiftAssignments_DepartmentId",
                table: "HrmEmployeeShiftAssignments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeShiftAssignments_SectionId",
                table: "HrmEmployeeShiftAssignments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeShiftAssignments_TenantId_BranchId",
                table: "HrmEmployeeShiftAssignments",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeShiftAssignments_TenantId_DepartmentId",
                table: "HrmEmployeeShiftAssignments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeShiftAssignments_TenantId_SectionId",
                table: "HrmEmployeeShiftAssignments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryDetails_BranchId",
                table: "HrmEmployeeSalaryDetails",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryDetails_DepartmentId",
                table: "HrmEmployeeSalaryDetails",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryDetails_SectionId",
                table: "HrmEmployeeSalaryDetails",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryDetails_TenantId_BranchId",
                table: "HrmEmployeeSalaryDetails",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryDetails_TenantId_DepartmentId",
                table: "HrmEmployeeSalaryDetails",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryDetails_TenantId_SectionId",
                table: "HrmEmployeeSalaryDetails",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryAssignments_DepartmentId",
                table: "HrmEmployeeSalaryAssignments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryAssignments_SectionId",
                table: "HrmEmployeeSalaryAssignments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryAssignments_TenantId_DepartmentId",
                table: "HrmEmployeeSalaryAssignments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeSalaryAssignments_TenantId_SectionId",
                table: "HrmEmployeeSalaryAssignments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_BranchId",
                table: "HrmEmployeePromotions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_DepartmentId",
                table: "HrmEmployeePromotions",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_SectionId",
                table: "HrmEmployeePromotions",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_TenantId_BranchId",
                table: "HrmEmployeePromotions",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_TenantId_DepartmentId",
                table: "HrmEmployeePromotions",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_TenantId_SectionId",
                table: "HrmEmployeePromotions",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_DepartmentId",
                table: "HrmEmployeePfContributions",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_SectionId",
                table: "HrmEmployeePfContributions",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_DepartmentId",
                table: "HrmEmployeePfContributions",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_SectionId",
                table: "HrmEmployeePfContributions",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeParents_BranchId",
                table: "HrmEmployeeParents",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeParents_DepartmentId",
                table: "HrmEmployeeParents",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeParents_SectionId",
                table: "HrmEmployeeParents",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeParents_TenantId_BranchId",
                table: "HrmEmployeeParents",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeParents_TenantId_DepartmentId",
                table: "HrmEmployeeParents",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeParents_TenantId_SectionId",
                table: "HrmEmployeeParents",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_BranchId",
                table: "HrmEmployeeNominees",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_DepartmentId",
                table: "HrmEmployeeNominees",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_SectionId",
                table: "HrmEmployeeNominees",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_TenantId_BranchId",
                table: "HrmEmployeeNominees",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_TenantId_DepartmentId",
                table: "HrmEmployeeNominees",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_TenantId_SectionId",
                table: "HrmEmployeeNominees",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_DepartmentId",
                table: "HrmEmployeeLoanRecoveries",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_SectionId",
                table: "HrmEmployeeLoanRecoveries",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_TenantId_DepartmentId",
                table: "HrmEmployeeLoanRecoveries",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_TenantId_SectionId",
                table: "HrmEmployeeLoanRecoveries",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_DepartmentId",
                table: "HrmEmployeeLoanApplications",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_SectionId",
                table: "HrmEmployeeLoanApplications",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_DepartmentId",
                table: "HrmEmployeeLoanApplications",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_SectionId",
                table: "HrmEmployeeLoanApplications",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeJobResponsibilities_BranchId",
                table: "HrmEmployeeJobResponsibilities",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeJobResponsibilities_DepartmentId",
                table: "HrmEmployeeJobResponsibilities",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeJobResponsibilities_SectionId",
                table: "HrmEmployeeJobResponsibilities",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeJobResponsibilities_TenantId_BranchId",
                table: "HrmEmployeeJobResponsibilities",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeJobResponsibilities_TenantId_DepartmentId",
                table: "HrmEmployeeJobResponsibilities",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeJobResponsibilities_TenantId_SectionId",
                table: "HrmEmployeeJobResponsibilities",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_SectionId",
                table: "HrmEmployeeInsuranceEnrollments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_TenantId_DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_TenantId_SectionId",
                table: "HrmEmployeeInsuranceEnrollments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeFiles_BranchId",
                table: "HrmEmployeeFiles",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeFiles_DepartmentId",
                table: "HrmEmployeeFiles",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeFiles_SectionId",
                table: "HrmEmployeeFiles",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeFiles_TenantId_BranchId",
                table: "HrmEmployeeFiles",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeFiles_TenantId_DepartmentId",
                table: "HrmEmployeeFiles",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeFiles_TenantId_SectionId",
                table: "HrmEmployeeFiles",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmploymentRecords_BranchId",
                table: "HrmEmployeeEmploymentRecords",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmploymentRecords_DepartmentId",
                table: "HrmEmployeeEmploymentRecords",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmploymentRecords_SectionId",
                table: "HrmEmployeeEmploymentRecords",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmploymentRecords_TenantId_BranchId",
                table: "HrmEmployeeEmploymentRecords",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmploymentRecords_TenantId_DepartmentId",
                table: "HrmEmployeeEmploymentRecords",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmploymentRecords_TenantId_SectionId",
                table: "HrmEmployeeEmploymentRecords",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmergencyContacts_BranchId",
                table: "HrmEmployeeEmergencyContacts",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmergencyContacts_DepartmentId",
                table: "HrmEmployeeEmergencyContacts",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmergencyContacts_SectionId",
                table: "HrmEmployeeEmergencyContacts",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmergencyContacts_TenantId_BranchId",
                table: "HrmEmployeeEmergencyContacts",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmergencyContacts_TenantId_DepartmentId",
                table: "HrmEmployeeEmergencyContacts",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEmergencyContacts_TenantId_SectionId",
                table: "HrmEmployeeEmergencyContacts",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEducations_BranchId",
                table: "HrmEmployeeEducations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEducations_DepartmentId",
                table: "HrmEmployeeEducations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEducations_SectionId",
                table: "HrmEmployeeEducations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEducations_TenantId_BranchId",
                table: "HrmEmployeeEducations",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEducations_TenantId_DepartmentId",
                table: "HrmEmployeeEducations",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeEducations_TenantId_SectionId",
                table: "HrmEmployeeEducations",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeChildren_BranchId",
                table: "HrmEmployeeChildren",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeChildren_DepartmentId",
                table: "HrmEmployeeChildren",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeChildren_SectionId",
                table: "HrmEmployeeChildren",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeChildren_TenantId_BranchId",
                table: "HrmEmployeeChildren",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeChildren_TenantId_DepartmentId",
                table: "HrmEmployeeChildren",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeChildren_TenantId_SectionId",
                table: "HrmEmployeeChildren",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_BranchId",
                table: "HrmEmployeeBiometricMappings",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_DepartmentId",
                table: "HrmEmployeeBiometricMappings",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_SectionId",
                table: "HrmEmployeeBiometricMappings",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_BranchId",
                table: "HrmEmployeeBiometricMappings",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_DepartmentId",
                table: "HrmEmployeeBiometricMappings",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_SectionId",
                table: "HrmEmployeeBiometricMappings",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_DepartmentId",
                table: "HrmEmployeeBenefitAssignments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_SectionId",
                table: "HrmEmployeeBenefitAssignments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_TenantId_DepartmentId",
                table: "HrmEmployeeBenefitAssignments",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_TenantId_SectionId",
                table: "HrmEmployeeBenefitAssignments",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeAcademicRecords_BranchId",
                table: "HrmEmployeeAcademicRecords",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeAcademicRecords_DepartmentId",
                table: "HrmEmployeeAcademicRecords",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeAcademicRecords_SectionId",
                table: "HrmEmployeeAcademicRecords",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeAcademicRecords_TenantId_BranchId",
                table: "HrmEmployeeAcademicRecords",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeAcademicRecords_TenantId_DepartmentId",
                table: "HrmEmployeeAcademicRecords",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeAcademicRecords_TenantId_SectionId",
                table: "HrmEmployeeAcademicRecords",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmDesignations_BranchId",
                table: "HrmDesignations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmDesignations_DepartmentId",
                table: "HrmDesignations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmDesignations_SectionId",
                table: "HrmDesignations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmDesignations_TenantId_BranchId",
                table: "HrmDesignations",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmDesignations_TenantId_DepartmentId",
                table: "HrmDesignations",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmDesignations_TenantId_SectionId",
                table: "HrmDesignations",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_BranchId",
                table: "HrmBonusSetups",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_DepartmentId",
                table: "HrmBonusSetups",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_SectionId",
                table: "HrmBonusSetups",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_TenantId_BranchId",
                table: "HrmBonusSetups",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_TenantId_DepartmentId",
                table: "HrmBonusSetups",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_TenantId_SectionId",
                table: "HrmBonusSetups",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusIncentiveEntries_DepartmentId",
                table: "HrmBonusIncentiveEntries",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusIncentiveEntries_SectionId",
                table: "HrmBonusIncentiveEntries",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusIncentiveEntries_TenantId_DepartmentId",
                table: "HrmBonusIncentiveEntries",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusIncentiveEntries_TenantId_SectionId",
                table: "HrmBonusIncentiveEntries",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRegularizations_BranchId",
                table: "HrmAttendanceRegularizations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRegularizations_DepartmentId",
                table: "HrmAttendanceRegularizations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRegularizations_SectionId",
                table: "HrmAttendanceRegularizations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRegularizations_TenantId_BranchId",
                table: "HrmAttendanceRegularizations",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRegularizations_TenantId_DepartmentId",
                table: "HrmAttendanceRegularizations",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRegularizations_TenantId_SectionId",
                table: "HrmAttendanceRegularizations",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePolicies_BranchId",
                table: "HrmAttendancePolicies",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePolicies_DepartmentId",
                table: "HrmAttendancePolicies",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePolicies_SectionId",
                table: "HrmAttendancePolicies",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePolicies_TenantId_BranchId",
                table: "HrmAttendancePolicies",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePolicies_TenantId_DepartmentId",
                table: "HrmAttendancePolicies",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePolicies_TenantId_SectionId",
                table: "HrmAttendancePolicies",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceLocations_BranchId",
                table: "HrmAttendanceLocations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceLocations_DepartmentId",
                table: "HrmAttendanceLocations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceLocations_SectionId",
                table: "HrmAttendanceLocations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceLocations_TenantId_BranchId",
                table: "HrmAttendanceLocations",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceLocations_TenantId_DepartmentId",
                table: "HrmAttendanceLocations",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceLocations_TenantId_SectionId",
                table: "HrmAttendanceLocations",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceImportBatches_BranchId",
                table: "HrmAttendanceImportBatches",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceImportBatches_DepartmentId",
                table: "HrmAttendanceImportBatches",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceImportBatches_SectionId",
                table: "HrmAttendanceImportBatches",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceImportBatches_TenantId_BranchId",
                table: "HrmAttendanceImportBatches",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceImportBatches_TenantId_DepartmentId",
                table: "HrmAttendanceImportBatches",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceImportBatches_TenantId_SectionId",
                table: "HrmAttendanceImportBatches",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDevices_BranchId",
                table: "HrmAttendanceDevices",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDevices_DepartmentId",
                table: "HrmAttendanceDevices",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDevices_SectionId",
                table: "HrmAttendanceDevices",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDevices_TenantId_BranchId",
                table: "HrmAttendanceDevices",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDevices_TenantId_DepartmentId",
                table: "HrmAttendanceDevices",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDevices_TenantId_SectionId",
                table: "HrmAttendanceDevices",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceLogs_BranchId",
                table: "HrmAttendanceDeviceLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceLogs_DepartmentId",
                table: "HrmAttendanceDeviceLogs",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceLogs_SectionId",
                table: "HrmAttendanceDeviceLogs",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceLogs_TenantId_BranchId",
                table: "HrmAttendanceDeviceLogs",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceLogs_TenantId_DepartmentId",
                table: "HrmAttendanceDeviceLogs",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceLogs_TenantId_SectionId",
                table: "HrmAttendanceDeviceLogs",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_BranchId",
                table: "HrmAttendanceDeviceConnections",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_DepartmentId",
                table: "HrmAttendanceDeviceConnections",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_SectionId",
                table: "HrmAttendanceDeviceConnections",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_BranchId",
                table: "HrmAttendanceDeviceConnections",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_DepartmentId",
                table: "HrmAttendanceDeviceConnections",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_SectionId",
                table: "HrmAttendanceDeviceConnections",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDeviceConnections_Departments_DepartmentId",
                table: "HrmAttendanceDeviceConnections",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDeviceConnections_HrmBranches_BranchId",
                table: "HrmAttendanceDeviceConnections",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDeviceConnections_HrmSections_SectionId",
                table: "HrmAttendanceDeviceConnections",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDeviceLogs_Departments_DepartmentId",
                table: "HrmAttendanceDeviceLogs",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDeviceLogs_HrmBranches_BranchId",
                table: "HrmAttendanceDeviceLogs",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDeviceLogs_HrmSections_SectionId",
                table: "HrmAttendanceDeviceLogs",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDevices_Departments_DepartmentId",
                table: "HrmAttendanceDevices",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDevices_HrmBranches_BranchId",
                table: "HrmAttendanceDevices",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceDevices_HrmSections_SectionId",
                table: "HrmAttendanceDevices",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceImportBatches_Departments_DepartmentId",
                table: "HrmAttendanceImportBatches",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceImportBatches_HrmBranches_BranchId",
                table: "HrmAttendanceImportBatches",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceImportBatches_HrmSections_SectionId",
                table: "HrmAttendanceImportBatches",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceLocations_Departments_DepartmentId",
                table: "HrmAttendanceLocations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceLocations_HrmBranches_BranchId",
                table: "HrmAttendanceLocations",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceLocations_HrmSections_SectionId",
                table: "HrmAttendanceLocations",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendancePolicies_Departments_DepartmentId",
                table: "HrmAttendancePolicies",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendancePolicies_HrmBranches_BranchId",
                table: "HrmAttendancePolicies",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendancePolicies_HrmSections_SectionId",
                table: "HrmAttendancePolicies",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceRegularizations_Departments_DepartmentId",
                table: "HrmAttendanceRegularizations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceRegularizations_HrmBranches_BranchId",
                table: "HrmAttendanceRegularizations",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceRegularizations_HrmSections_SectionId",
                table: "HrmAttendanceRegularizations",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmBonusIncentiveEntries_Departments_DepartmentId",
                table: "HrmBonusIncentiveEntries",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmBonusIncentiveEntries_HrmSections_SectionId",
                table: "HrmBonusIncentiveEntries",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmBonusSetups_Departments_DepartmentId",
                table: "HrmBonusSetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmBonusSetups_HrmBranches_BranchId",
                table: "HrmBonusSetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmBonusSetups_HrmSections_SectionId",
                table: "HrmBonusSetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmDesignations_Departments_DepartmentId",
                table: "HrmDesignations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmDesignations_HrmBranches_BranchId",
                table: "HrmDesignations",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmDesignations_HrmSections_SectionId",
                table: "HrmDesignations",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeAcademicRecords_Departments_DepartmentId",
                table: "HrmEmployeeAcademicRecords",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeAcademicRecords_HrmBranches_BranchId",
                table: "HrmEmployeeAcademicRecords",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeAcademicRecords_HrmSections_SectionId",
                table: "HrmEmployeeAcademicRecords",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeBenefitAssignments_Departments_DepartmentId",
                table: "HrmEmployeeBenefitAssignments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeBenefitAssignments_HrmSections_SectionId",
                table: "HrmEmployeeBenefitAssignments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeBiometricMappings_Departments_DepartmentId",
                table: "HrmEmployeeBiometricMappings",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeBiometricMappings_HrmBranches_BranchId",
                table: "HrmEmployeeBiometricMappings",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeBiometricMappings_HrmSections_SectionId",
                table: "HrmEmployeeBiometricMappings",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeChildren_Departments_DepartmentId",
                table: "HrmEmployeeChildren",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeChildren_HrmBranches_BranchId",
                table: "HrmEmployeeChildren",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeChildren_HrmSections_SectionId",
                table: "HrmEmployeeChildren",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEducations_Departments_DepartmentId",
                table: "HrmEmployeeEducations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEducations_HrmBranches_BranchId",
                table: "HrmEmployeeEducations",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEducations_HrmSections_SectionId",
                table: "HrmEmployeeEducations",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEmergencyContacts_Departments_DepartmentId",
                table: "HrmEmployeeEmergencyContacts",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEmergencyContacts_HrmBranches_BranchId",
                table: "HrmEmployeeEmergencyContacts",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEmergencyContacts_HrmSections_SectionId",
                table: "HrmEmployeeEmergencyContacts",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEmploymentRecords_Departments_DepartmentId",
                table: "HrmEmployeeEmploymentRecords",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEmploymentRecords_HrmBranches_BranchId",
                table: "HrmEmployeeEmploymentRecords",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeEmploymentRecords_HrmSections_SectionId",
                table: "HrmEmployeeEmploymentRecords",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeFiles_Departments_DepartmentId",
                table: "HrmEmployeeFiles",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeFiles_HrmBranches_BranchId",
                table: "HrmEmployeeFiles",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeFiles_HrmSections_SectionId",
                table: "HrmEmployeeFiles",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeInsuranceEnrollments_Departments_DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeInsuranceEnrollments_HrmSections_SectionId",
                table: "HrmEmployeeInsuranceEnrollments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeJobResponsibilities_Departments_DepartmentId",
                table: "HrmEmployeeJobResponsibilities",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeJobResponsibilities_HrmBranches_BranchId",
                table: "HrmEmployeeJobResponsibilities",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeJobResponsibilities_HrmSections_SectionId",
                table: "HrmEmployeeJobResponsibilities",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeLoanApplications_Departments_DepartmentId",
                table: "HrmEmployeeLoanApplications",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeLoanApplications_HrmSections_SectionId",
                table: "HrmEmployeeLoanApplications",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeLoanRecoveries_Departments_DepartmentId",
                table: "HrmEmployeeLoanRecoveries",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeLoanRecoveries_HrmSections_SectionId",
                table: "HrmEmployeeLoanRecoveries",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeNominees_Departments_DepartmentId",
                table: "HrmEmployeeNominees",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeNominees_HrmBranches_BranchId",
                table: "HrmEmployeeNominees",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeNominees_HrmSections_SectionId",
                table: "HrmEmployeeNominees",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeParents_Departments_DepartmentId",
                table: "HrmEmployeeParents",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeParents_HrmBranches_BranchId",
                table: "HrmEmployeeParents",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeParents_HrmSections_SectionId",
                table: "HrmEmployeeParents",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeePfContributions_Departments_DepartmentId",
                table: "HrmEmployeePfContributions",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeePfContributions_HrmSections_SectionId",
                table: "HrmEmployeePfContributions",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeePromotions_Departments_DepartmentId",
                table: "HrmEmployeePromotions",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeePromotions_HrmBranches_BranchId",
                table: "HrmEmployeePromotions",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeePromotions_HrmSections_SectionId",
                table: "HrmEmployeePromotions",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeSalaryAssignments_Departments_DepartmentId",
                table: "HrmEmployeeSalaryAssignments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeSalaryAssignments_HrmSections_SectionId",
                table: "HrmEmployeeSalaryAssignments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeSalaryDetails_Departments_DepartmentId",
                table: "HrmEmployeeSalaryDetails",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeSalaryDetails_HrmBranches_BranchId",
                table: "HrmEmployeeSalaryDetails",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeSalaryDetails_HrmSections_SectionId",
                table: "HrmEmployeeSalaryDetails",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeShiftAssignments_Departments_DepartmentId",
                table: "HrmEmployeeShiftAssignments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeShiftAssignments_HrmBranches_BranchId",
                table: "HrmEmployeeShiftAssignments",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeShiftAssignments_HrmSections_SectionId",
                table: "HrmEmployeeShiftAssignments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTerminations_Departments_DepartmentId",
                table: "HrmEmployeeTerminations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTerminations_HrmBranches_BranchId",
                table: "HrmEmployeeTerminations",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTerminations_HrmSections_SectionId",
                table: "HrmEmployeeTerminations",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTransfers_Departments_DepartmentId",
                table: "HrmEmployeeTransfers",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTransfers_HrmBranches_BranchId",
                table: "HrmEmployeeTransfers",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTransfers_HrmSections_SectionId",
                table: "HrmEmployeeTransfers",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTypes_Departments_DepartmentId",
                table: "HrmEmployeeTypes",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTypes_HrmBranches_BranchId",
                table: "HrmEmployeeTypes",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeTypes_HrmSections_SectionId",
                table: "HrmEmployeeTypes",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeWelfareRequests_Departments_DepartmentId",
                table: "HrmEmployeeWelfareRequests",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmEmployeeWelfareRequests_HrmSections_SectionId",
                table: "HrmEmployeeWelfareRequests",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmFestivalBonusEntries_Departments_DepartmentId",
                table: "HrmFestivalBonusEntries",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmFestivalBonusEntries_HrmSections_SectionId",
                table: "HrmFestivalBonusEntries",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmGratuityCalculations_Departments_DepartmentId",
                table: "HrmGratuityCalculations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmGratuityCalculations_HrmSections_SectionId",
                table: "HrmGratuityCalculations",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmGratuityPolicySetups_Departments_DepartmentId",
                table: "HrmGratuityPolicySetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmGratuityPolicySetups_HrmBranches_BranchId",
                table: "HrmGratuityPolicySetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmGratuityPolicySetups_HrmSections_SectionId",
                table: "HrmGratuityPolicySetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmGratuitySettlements_Departments_DepartmentId",
                table: "HrmGratuitySettlements",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmGratuitySettlements_HrmSections_SectionId",
                table: "HrmGratuitySettlements",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmHolidayCalendars_Departments_DepartmentId",
                table: "HrmHolidayCalendars",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmHolidayCalendars_HrmBranches_BranchId",
                table: "HrmHolidayCalendars",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmHolidayCalendars_HrmSections_SectionId",
                table: "HrmHolidayCalendars",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmInsuranceClaims_Departments_DepartmentId",
                table: "HrmInsuranceClaims",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmInsuranceClaims_HrmSections_SectionId",
                table: "HrmInsuranceClaims",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmInsurancePolicySetups_Departments_DepartmentId",
                table: "HrmInsurancePolicySetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmInsurancePolicySetups_HrmBranches_BranchId",
                table: "HrmInsurancePolicySetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmInsurancePolicySetups_HrmSections_SectionId",
                table: "HrmInsurancePolicySetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmJobGrades_Departments_DepartmentId",
                table: "HrmJobGrades",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmJobGrades_HrmBranches_BranchId",
                table: "HrmJobGrades",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmJobGrades_HrmSections_SectionId",
                table: "HrmJobGrades",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveAdjustmentReasons_Departments_DepartmentId",
                table: "HrmLeaveAdjustmentReasons",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveAdjustmentReasons_HrmBranches_BranchId",
                table: "HrmLeaveAdjustmentReasons",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveAdjustmentReasons_HrmSections_SectionId",
                table: "HrmLeaveAdjustmentReasons",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveAdjustments_Departments_DepartmentId",
                table: "HrmLeaveAdjustments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveAdjustments_HrmBranches_BranchId",
                table: "HrmLeaveAdjustments",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveAdjustments_HrmSections_SectionId",
                table: "HrmLeaveAdjustments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApplications_Departments_DepartmentId",
                table: "HrmLeaveApplications",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApplications_HrmBranches_BranchId",
                table: "HrmLeaveApplications",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApplications_HrmSections_SectionId",
                table: "HrmLeaveApplications",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApprovalLevels_Departments_DepartmentId",
                table: "HrmLeaveApprovalLevels",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApprovalLevels_HrmBranches_BranchId",
                table: "HrmLeaveApprovalLevels",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApprovalLevels_HrmSections_SectionId",
                table: "HrmLeaveApprovalLevels",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApprovals_Departments_DepartmentId",
                table: "HrmLeaveApprovals",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApprovals_HrmBranches_BranchId",
                table: "HrmLeaveApprovals",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveApprovals_HrmSections_SectionId",
                table: "HrmLeaveApprovals",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveBalanceAdjustments_Departments_DepartmentId",
                table: "HrmLeaveBalanceAdjustments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveBalanceAdjustments_HrmBranches_BranchId",
                table: "HrmLeaveBalanceAdjustments",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveBalanceAdjustments_HrmSections_SectionId",
                table: "HrmLeaveBalanceAdjustments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveCarryForwardRules_Departments_DepartmentId",
                table: "HrmLeaveCarryForwardRules",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveCarryForwardRules_HrmBranches_BranchId",
                table: "HrmLeaveCarryForwardRules",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveCarryForwardRules_HrmSections_SectionId",
                table: "HrmLeaveCarryForwardRules",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveDayTypes_Departments_DepartmentId",
                table: "HrmLeaveDayTypes",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveDayTypes_HrmBranches_BranchId",
                table: "HrmLeaveDayTypes",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveDayTypes_HrmSections_SectionId",
                table: "HrmLeaveDayTypes",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveEncashmentRules_Departments_DepartmentId",
                table: "HrmLeaveEncashmentRules",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveEncashmentRules_HrmBranches_BranchId",
                table: "HrmLeaveEncashmentRules",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveEncashmentRules_HrmSections_SectionId",
                table: "HrmLeaveEncashmentRules",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveEntitlements_Departments_DepartmentId",
                table: "HrmLeaveEntitlements",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveEntitlements_HrmBranches_BranchId",
                table: "HrmLeaveEntitlements",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveEntitlements_HrmSections_SectionId",
                table: "HrmLeaveEntitlements",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveManualCorrections_Departments_DepartmentId",
                table: "HrmLeaveManualCorrections",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveManualCorrections_HrmBranches_BranchId",
                table: "HrmLeaveManualCorrections",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveManualCorrections_HrmSections_SectionId",
                table: "HrmLeaveManualCorrections",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveOpeningBalances_Departments_DepartmentId",
                table: "HrmLeaveOpeningBalances",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveOpeningBalances_HrmBranches_BranchId",
                table: "HrmLeaveOpeningBalances",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveOpeningBalances_HrmSections_SectionId",
                table: "HrmLeaveOpeningBalances",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeavePolicies_Departments_DepartmentId",
                table: "HrmLeavePolicies",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeavePolicies_HrmBranches_BranchId",
                table: "HrmLeavePolicies",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeavePolicies_HrmSections_SectionId",
                table: "HrmLeavePolicies",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveReasons_Departments_DepartmentId",
                table: "HrmLeaveReasons",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveReasons_HrmBranches_BranchId",
                table: "HrmLeaveReasons",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveReasons_HrmSections_SectionId",
                table: "HrmLeaveReasons",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveSupportingDocuments_Departments_DepartmentId",
                table: "HrmLeaveSupportingDocuments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveSupportingDocuments_HrmBranches_BranchId",
                table: "HrmLeaveSupportingDocuments",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveSupportingDocuments_HrmSections_SectionId",
                table: "HrmLeaveSupportingDocuments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveTypes_Departments_DepartmentId",
                table: "HrmLeaveTypes",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveTypes_HrmBranches_BranchId",
                table: "HrmLeaveTypes",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveTypes_HrmSections_SectionId",
                table: "HrmLeaveTypes",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveYearSettings_Departments_DepartmentId",
                table: "HrmLeaveYearSettings",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveYearSettings_HrmBranches_BranchId",
                table: "HrmLeaveYearSettings",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveYearSettings_HrmSections_SectionId",
                table: "HrmLeaveYearSettings",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmMedicalBenefitSetups_Departments_DepartmentId",
                table: "HrmMedicalBenefitSetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmMedicalBenefitSetups_HrmBranches_BranchId",
                table: "HrmMedicalBenefitSetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmMedicalBenefitSetups_HrmSections_SectionId",
                table: "HrmMedicalBenefitSetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmMedicalClaimEntries_Departments_DepartmentId",
                table: "HrmMedicalClaimEntries",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmMedicalClaimEntries_HrmSections_SectionId",
                table: "HrmMedicalClaimEntries",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOfficeTimeSetups_Departments_DepartmentId",
                table: "HrmOfficeTimeSetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOfficeTimeSetups_HrmBranches_BranchId",
                table: "HrmOfficeTimeSetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOfficeTimeSetups_HrmSections_SectionId",
                table: "HrmOfficeTimeSetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeAdjustments_Departments_DepartmentId",
                table: "HrmOvertimeAdjustments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeAdjustments_HrmBranches_BranchId",
                table: "HrmOvertimeAdjustments",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeAdjustments_HrmSections_SectionId",
                table: "HrmOvertimeAdjustments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeEntries_Departments_DepartmentId",
                table: "HrmOvertimeEntries",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeEntries_HrmBranches_BranchId",
                table: "HrmOvertimeEntries",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeEntries_HrmSections_SectionId",
                table: "HrmOvertimeEntries",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimePolicies_Departments_DepartmentId",
                table: "HrmOvertimePolicies",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimePolicies_HrmBranches_BranchId",
                table: "HrmOvertimePolicies",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimePolicies_HrmSections_SectionId",
                table: "HrmOvertimePolicies",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeRequests_Departments_DepartmentId",
                table: "HrmOvertimeRequests",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeRequests_HrmBranches_BranchId",
                table: "HrmOvertimeRequests",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmOvertimeRequests_HrmSections_SectionId",
                table: "HrmOvertimeRequests",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollDeductionAdjustments_Departments_DepartmentId",
                table: "HrmPayrollDeductionAdjustments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollDeductionAdjustments_HrmSections_SectionId",
                table: "HrmPayrollDeductionAdjustments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollInputs_Departments_DepartmentId",
                table: "HrmPayrollInputs",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollInputs_HrmSections_SectionId",
                table: "HrmPayrollInputs",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollPolicyRules_Departments_DepartmentId",
                table: "HrmPayrollPolicyRules",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollPolicyRules_HrmSections_SectionId",
                table: "HrmPayrollPolicyRules",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollRunLines_Departments_DepartmentId",
                table: "HrmPayrollRunLines",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollRunLines_HrmBranches_BranchId",
                table: "HrmPayrollRunLines",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollRunLines_HrmSections_SectionId",
                table: "HrmPayrollRunLines",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollRuns_Departments_DepartmentId",
                table: "HrmPayrollRuns",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmPayrollRuns_HrmSections_SectionId",
                table: "HrmPayrollRuns",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmProvidentFundSetups_Departments_DepartmentId",
                table: "HrmProvidentFundSetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmProvidentFundSetups_HrmBranches_BranchId",
                table: "HrmProvidentFundSetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmProvidentFundSetups_HrmSections_SectionId",
                table: "HrmProvidentFundSetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryComponents_Departments_DepartmentId",
                table: "HrmSalaryComponents",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryComponents_HrmBranches_BranchId",
                table: "HrmSalaryComponents",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryComponents_HrmSections_SectionId",
                table: "HrmSalaryComponents",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryIncrementAdjustments_Departments_DepartmentId",
                table: "HrmSalaryIncrementAdjustments",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryIncrementAdjustments_HrmSections_SectionId",
                table: "HrmSalaryIncrementAdjustments",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryStructureItems_Departments_DepartmentId",
                table: "HrmSalaryStructureItems",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryStructureItems_HrmBranches_BranchId",
                table: "HrmSalaryStructureItems",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryStructureItems_HrmSections_SectionId",
                table: "HrmSalaryStructureItems",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryStructures_Departments_DepartmentId",
                table: "HrmSalaryStructures",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmSalaryStructures_HrmSections_SectionId",
                table: "HrmSalaryStructures",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftRotationItems_Departments_DepartmentId",
                table: "HrmShiftRotationItems",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftRotationItems_HrmBranches_BranchId",
                table: "HrmShiftRotationItems",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftRotationItems_HrmSections_SectionId",
                table: "HrmShiftRotationItems",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftRotations_Departments_DepartmentId",
                table: "HrmShiftRotations",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftRotations_HrmBranches_BranchId",
                table: "HrmShiftRotations",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftRotations_HrmSections_SectionId",
                table: "HrmShiftRotations",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShifts_Departments_DepartmentId",
                table: "HrmShifts",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShifts_HrmBranches_BranchId",
                table: "HrmShifts",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShifts_HrmSections_SectionId",
                table: "HrmShifts",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftSchedules_Departments_DepartmentId",
                table: "HrmShiftSchedules",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftSchedules_HrmBranches_BranchId",
                table: "HrmShiftSchedules",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmShiftSchedules_HrmSections_SectionId",
                table: "HrmShiftSchedules",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmWeeklyOffSetups_Departments_DepartmentId",
                table: "HrmWeeklyOffSetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmWeeklyOffSetups_HrmBranches_BranchId",
                table: "HrmWeeklyOffSetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmWeeklyOffSetups_HrmSections_SectionId",
                table: "HrmWeeklyOffSetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmWelfareFundSetups_Departments_DepartmentId",
                table: "HrmWelfareFundSetups",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmWelfareFundSetups_HrmBranches_BranchId",
                table: "HrmWelfareFundSetups",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmWelfareFundSetups_HrmSections_SectionId",
                table: "HrmWelfareFundSetups",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDeviceConnections_Departments_DepartmentId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDeviceConnections_HrmBranches_BranchId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDeviceConnections_HrmSections_SectionId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDeviceLogs_Departments_DepartmentId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDeviceLogs_HrmBranches_BranchId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDeviceLogs_HrmSections_SectionId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDevices_Departments_DepartmentId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDevices_HrmBranches_BranchId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceDevices_HrmSections_SectionId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceImportBatches_Departments_DepartmentId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceImportBatches_HrmBranches_BranchId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceImportBatches_HrmSections_SectionId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceLocations_Departments_DepartmentId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceLocations_HrmBranches_BranchId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceLocations_HrmSections_SectionId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendancePolicies_Departments_DepartmentId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendancePolicies_HrmBranches_BranchId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendancePolicies_HrmSections_SectionId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceRegularizations_Departments_DepartmentId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceRegularizations_HrmBranches_BranchId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceRegularizations_HrmSections_SectionId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmBonusIncentiveEntries_Departments_DepartmentId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmBonusIncentiveEntries_HrmSections_SectionId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmBonusSetups_Departments_DepartmentId",
                table: "HrmBonusSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmBonusSetups_HrmBranches_BranchId",
                table: "HrmBonusSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmBonusSetups_HrmSections_SectionId",
                table: "HrmBonusSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmDesignations_Departments_DepartmentId",
                table: "HrmDesignations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmDesignations_HrmBranches_BranchId",
                table: "HrmDesignations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmDesignations_HrmSections_SectionId",
                table: "HrmDesignations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeAcademicRecords_Departments_DepartmentId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeAcademicRecords_HrmBranches_BranchId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeAcademicRecords_HrmSections_SectionId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeBenefitAssignments_Departments_DepartmentId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeBenefitAssignments_HrmSections_SectionId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeBiometricMappings_Departments_DepartmentId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeBiometricMappings_HrmBranches_BranchId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeBiometricMappings_HrmSections_SectionId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeChildren_Departments_DepartmentId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeChildren_HrmBranches_BranchId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeChildren_HrmSections_SectionId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEducations_Departments_DepartmentId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEducations_HrmBranches_BranchId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEducations_HrmSections_SectionId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEmergencyContacts_Departments_DepartmentId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEmergencyContacts_HrmBranches_BranchId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEmergencyContacts_HrmSections_SectionId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEmploymentRecords_Departments_DepartmentId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEmploymentRecords_HrmBranches_BranchId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeEmploymentRecords_HrmSections_SectionId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeFiles_Departments_DepartmentId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeFiles_HrmBranches_BranchId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeFiles_HrmSections_SectionId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeInsuranceEnrollments_Departments_DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeInsuranceEnrollments_HrmSections_SectionId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeJobResponsibilities_Departments_DepartmentId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeJobResponsibilities_HrmBranches_BranchId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeJobResponsibilities_HrmSections_SectionId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeLoanApplications_Departments_DepartmentId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeLoanApplications_HrmSections_SectionId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeLoanRecoveries_Departments_DepartmentId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeLoanRecoveries_HrmSections_SectionId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeNominees_Departments_DepartmentId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeNominees_HrmBranches_BranchId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeNominees_HrmSections_SectionId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeParents_Departments_DepartmentId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeParents_HrmBranches_BranchId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeParents_HrmSections_SectionId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeePfContributions_Departments_DepartmentId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeePfContributions_HrmSections_SectionId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeePromotions_Departments_DepartmentId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeePromotions_HrmBranches_BranchId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeePromotions_HrmSections_SectionId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeSalaryAssignments_Departments_DepartmentId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeSalaryAssignments_HrmSections_SectionId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeSalaryDetails_Departments_DepartmentId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeSalaryDetails_HrmBranches_BranchId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeSalaryDetails_HrmSections_SectionId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeShiftAssignments_Departments_DepartmentId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeShiftAssignments_HrmBranches_BranchId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeShiftAssignments_HrmSections_SectionId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTerminations_Departments_DepartmentId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTerminations_HrmBranches_BranchId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTerminations_HrmSections_SectionId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTransfers_Departments_DepartmentId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTransfers_HrmBranches_BranchId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTransfers_HrmSections_SectionId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTypes_Departments_DepartmentId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTypes_HrmBranches_BranchId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeTypes_HrmSections_SectionId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeWelfareRequests_Departments_DepartmentId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmEmployeeWelfareRequests_HrmSections_SectionId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmFestivalBonusEntries_Departments_DepartmentId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmFestivalBonusEntries_HrmSections_SectionId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmGratuityCalculations_Departments_DepartmentId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmGratuityCalculations_HrmSections_SectionId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmGratuityPolicySetups_Departments_DepartmentId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmGratuityPolicySetups_HrmBranches_BranchId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmGratuityPolicySetups_HrmSections_SectionId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmGratuitySettlements_Departments_DepartmentId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmGratuitySettlements_HrmSections_SectionId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmHolidayCalendars_Departments_DepartmentId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmHolidayCalendars_HrmBranches_BranchId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmHolidayCalendars_HrmSections_SectionId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmInsuranceClaims_Departments_DepartmentId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmInsuranceClaims_HrmSections_SectionId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmInsurancePolicySetups_Departments_DepartmentId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmInsurancePolicySetups_HrmBranches_BranchId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmInsurancePolicySetups_HrmSections_SectionId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmJobGrades_Departments_DepartmentId",
                table: "HrmJobGrades");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmJobGrades_HrmBranches_BranchId",
                table: "HrmJobGrades");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmJobGrades_HrmSections_SectionId",
                table: "HrmJobGrades");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveAdjustmentReasons_Departments_DepartmentId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveAdjustmentReasons_HrmBranches_BranchId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveAdjustmentReasons_HrmSections_SectionId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveAdjustments_Departments_DepartmentId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveAdjustments_HrmBranches_BranchId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveAdjustments_HrmSections_SectionId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApplications_Departments_DepartmentId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApplications_HrmBranches_BranchId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApplications_HrmSections_SectionId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApprovalLevels_Departments_DepartmentId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApprovalLevels_HrmBranches_BranchId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApprovalLevels_HrmSections_SectionId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApprovals_Departments_DepartmentId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApprovals_HrmBranches_BranchId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveApprovals_HrmSections_SectionId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveBalanceAdjustments_Departments_DepartmentId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveBalanceAdjustments_HrmBranches_BranchId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveBalanceAdjustments_HrmSections_SectionId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveCarryForwardRules_Departments_DepartmentId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveCarryForwardRules_HrmBranches_BranchId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveCarryForwardRules_HrmSections_SectionId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveDayTypes_Departments_DepartmentId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveDayTypes_HrmBranches_BranchId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveDayTypes_HrmSections_SectionId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveEncashmentRules_Departments_DepartmentId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveEncashmentRules_HrmBranches_BranchId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveEncashmentRules_HrmSections_SectionId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveEntitlements_Departments_DepartmentId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveEntitlements_HrmBranches_BranchId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveEntitlements_HrmSections_SectionId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveManualCorrections_Departments_DepartmentId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveManualCorrections_HrmBranches_BranchId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveManualCorrections_HrmSections_SectionId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveOpeningBalances_Departments_DepartmentId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveOpeningBalances_HrmBranches_BranchId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveOpeningBalances_HrmSections_SectionId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeavePolicies_Departments_DepartmentId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeavePolicies_HrmBranches_BranchId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeavePolicies_HrmSections_SectionId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveReasons_Departments_DepartmentId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveReasons_HrmBranches_BranchId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveReasons_HrmSections_SectionId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveSupportingDocuments_Departments_DepartmentId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveSupportingDocuments_HrmBranches_BranchId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveSupportingDocuments_HrmSections_SectionId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveTypes_Departments_DepartmentId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveTypes_HrmBranches_BranchId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveTypes_HrmSections_SectionId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveYearSettings_Departments_DepartmentId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveYearSettings_HrmBranches_BranchId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveYearSettings_HrmSections_SectionId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmMedicalBenefitSetups_Departments_DepartmentId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmMedicalBenefitSetups_HrmBranches_BranchId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmMedicalBenefitSetups_HrmSections_SectionId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmMedicalClaimEntries_Departments_DepartmentId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmMedicalClaimEntries_HrmSections_SectionId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOfficeTimeSetups_Departments_DepartmentId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOfficeTimeSetups_HrmBranches_BranchId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOfficeTimeSetups_HrmSections_SectionId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeAdjustments_Departments_DepartmentId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeAdjustments_HrmBranches_BranchId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeAdjustments_HrmSections_SectionId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeEntries_Departments_DepartmentId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeEntries_HrmBranches_BranchId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeEntries_HrmSections_SectionId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimePolicies_Departments_DepartmentId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimePolicies_HrmBranches_BranchId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimePolicies_HrmSections_SectionId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeRequests_Departments_DepartmentId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeRequests_HrmBranches_BranchId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmOvertimeRequests_HrmSections_SectionId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollDeductionAdjustments_Departments_DepartmentId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollDeductionAdjustments_HrmSections_SectionId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollInputs_Departments_DepartmentId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollInputs_HrmSections_SectionId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollPolicyRules_Departments_DepartmentId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollPolicyRules_HrmSections_SectionId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollRunLines_Departments_DepartmentId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollRunLines_HrmBranches_BranchId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollRunLines_HrmSections_SectionId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollRuns_Departments_DepartmentId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmPayrollRuns_HrmSections_SectionId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmProvidentFundSetups_Departments_DepartmentId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmProvidentFundSetups_HrmBranches_BranchId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmProvidentFundSetups_HrmSections_SectionId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryComponents_Departments_DepartmentId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryComponents_HrmBranches_BranchId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryComponents_HrmSections_SectionId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryIncrementAdjustments_Departments_DepartmentId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryIncrementAdjustments_HrmSections_SectionId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryStructureItems_Departments_DepartmentId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryStructureItems_HrmBranches_BranchId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryStructureItems_HrmSections_SectionId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryStructures_Departments_DepartmentId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmSalaryStructures_HrmSections_SectionId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftRotationItems_Departments_DepartmentId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftRotationItems_HrmBranches_BranchId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftRotationItems_HrmSections_SectionId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftRotations_Departments_DepartmentId",
                table: "HrmShiftRotations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftRotations_HrmBranches_BranchId",
                table: "HrmShiftRotations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftRotations_HrmSections_SectionId",
                table: "HrmShiftRotations");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShifts_Departments_DepartmentId",
                table: "HrmShifts");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShifts_HrmBranches_BranchId",
                table: "HrmShifts");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShifts_HrmSections_SectionId",
                table: "HrmShifts");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftSchedules_Departments_DepartmentId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftSchedules_HrmBranches_BranchId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmShiftSchedules_HrmSections_SectionId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmWeeklyOffSetups_Departments_DepartmentId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmWeeklyOffSetups_HrmBranches_BranchId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmWeeklyOffSetups_HrmSections_SectionId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmWelfareFundSetups_Departments_DepartmentId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmWelfareFundSetups_HrmBranches_BranchId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmWelfareFundSetups_HrmSections_SectionId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWelfareFundSetups_BranchId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWelfareFundSetups_DepartmentId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWelfareFundSetups_SectionId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWelfareFundSetups_TenantId_BranchId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWelfareFundSetups_TenantId_DepartmentId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWelfareFundSetups_TenantId_SectionId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWeeklyOffSetups_BranchId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWeeklyOffSetups_DepartmentId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWeeklyOffSetups_SectionId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWeeklyOffSetups_TenantId_BranchId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWeeklyOffSetups_TenantId_DepartmentId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmWeeklyOffSetups_TenantId_SectionId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftSchedules_BranchId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftSchedules_DepartmentId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftSchedules_SectionId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftSchedules_TenantId_BranchId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftSchedules_TenantId_DepartmentId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftSchedules_TenantId_SectionId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropIndex(
                name: "IX_HrmShifts_BranchId",
                table: "HrmShifts");

            migrationBuilder.DropIndex(
                name: "IX_HrmShifts_DepartmentId",
                table: "HrmShifts");

            migrationBuilder.DropIndex(
                name: "IX_HrmShifts_SectionId",
                table: "HrmShifts");

            migrationBuilder.DropIndex(
                name: "IX_HrmShifts_TenantId_BranchId",
                table: "HrmShifts");

            migrationBuilder.DropIndex(
                name: "IX_HrmShifts_TenantId_DepartmentId",
                table: "HrmShifts");

            migrationBuilder.DropIndex(
                name: "IX_HrmShifts_TenantId_SectionId",
                table: "HrmShifts");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotations_BranchId",
                table: "HrmShiftRotations");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotations_DepartmentId",
                table: "HrmShiftRotations");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotations_SectionId",
                table: "HrmShiftRotations");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotations_TenantId_BranchId",
                table: "HrmShiftRotations");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotations_TenantId_DepartmentId",
                table: "HrmShiftRotations");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotations_TenantId_SectionId",
                table: "HrmShiftRotations");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotationItems_BranchId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotationItems_DepartmentId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotationItems_SectionId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotationItems_TenantId_BranchId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotationItems_TenantId_DepartmentId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmShiftRotationItems_TenantId_SectionId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructures_DepartmentId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructures_SectionId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructures_TenantId_DepartmentId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructures_TenantId_SectionId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructureItems_BranchId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructureItems_DepartmentId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructureItems_SectionId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructureItems_TenantId_BranchId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructureItems_TenantId_DepartmentId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryStructureItems_TenantId_SectionId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryIncrementAdjustments_DepartmentId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryIncrementAdjustments_SectionId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryIncrementAdjustments_TenantId_DepartmentId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryIncrementAdjustments_TenantId_SectionId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryComponents_BranchId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryComponents_DepartmentId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryComponents_SectionId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryComponents_TenantId_BranchId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryComponents_TenantId_DepartmentId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropIndex(
                name: "IX_HrmSalaryComponents_TenantId_SectionId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropIndex(
                name: "IX_HrmProvidentFundSetups_BranchId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmProvidentFundSetups_DepartmentId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmProvidentFundSetups_SectionId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_BranchId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_DepartmentId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_SectionId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRuns_DepartmentId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRuns_SectionId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRuns_TenantId_DepartmentId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRuns_TenantId_SectionId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRunLines_BranchId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRunLines_DepartmentId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRunLines_SectionId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRunLines_TenantId_BranchId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRunLines_TenantId_DepartmentId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollRunLines_TenantId_SectionId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollPolicyRules_DepartmentId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollPolicyRules_SectionId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollPolicyRules_TenantId_DepartmentId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollPolicyRules_TenantId_SectionId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollInputs_DepartmentId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollInputs_SectionId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollInputs_TenantId_DepartmentId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollInputs_TenantId_SectionId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollDeductionAdjustments_DepartmentId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollDeductionAdjustments_SectionId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollDeductionAdjustments_TenantId_DepartmentId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmPayrollDeductionAdjustments_TenantId_SectionId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeRequests_BranchId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeRequests_DepartmentId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeRequests_SectionId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeRequests_TenantId_BranchId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeRequests_TenantId_DepartmentId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeRequests_TenantId_SectionId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimePolicies_BranchId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimePolicies_DepartmentId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimePolicies_SectionId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimePolicies_TenantId_BranchId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimePolicies_TenantId_DepartmentId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimePolicies_TenantId_SectionId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeEntries_BranchId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeEntries_DepartmentId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeEntries_SectionId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeEntries_TenantId_BranchId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeEntries_TenantId_DepartmentId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeEntries_TenantId_SectionId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeAdjustments_BranchId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeAdjustments_DepartmentId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeAdjustments_SectionId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_BranchId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_DepartmentId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_SectionId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmOfficeTimeSetups_BranchId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmOfficeTimeSetups_DepartmentId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmOfficeTimeSetups_SectionId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmOfficeTimeSetups_TenantId_BranchId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmOfficeTimeSetups_TenantId_DepartmentId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmOfficeTimeSetups_TenantId_SectionId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalClaimEntries_DepartmentId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalClaimEntries_SectionId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalClaimEntries_TenantId_DepartmentId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalClaimEntries_TenantId_SectionId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalBenefitSetups_BranchId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalBenefitSetups_DepartmentId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalBenefitSetups_SectionId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalBenefitSetups_TenantId_BranchId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalBenefitSetups_TenantId_DepartmentId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmMedicalBenefitSetups_TenantId_SectionId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveYearSettings_BranchId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveYearSettings_DepartmentId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveYearSettings_SectionId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveYearSettings_TenantId_BranchId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveYearSettings_TenantId_DepartmentId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveYearSettings_TenantId_SectionId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveTypes_BranchId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveTypes_DepartmentId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveTypes_SectionId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveTypes_TenantId_BranchId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveTypes_TenantId_DepartmentId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveTypes_TenantId_SectionId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveSupportingDocuments_BranchId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveSupportingDocuments_DepartmentId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveSupportingDocuments_SectionId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveSupportingDocuments_TenantId_BranchId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveSupportingDocuments_TenantId_DepartmentId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveSupportingDocuments_TenantId_SectionId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveReasons_BranchId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveReasons_DepartmentId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveReasons_SectionId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveReasons_TenantId_BranchId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveReasons_TenantId_DepartmentId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveReasons_TenantId_SectionId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeavePolicies_BranchId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeavePolicies_DepartmentId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeavePolicies_SectionId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeavePolicies_TenantId_BranchId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeavePolicies_TenantId_DepartmentId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeavePolicies_TenantId_SectionId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveOpeningBalances_BranchId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveOpeningBalances_DepartmentId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveOpeningBalances_SectionId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveOpeningBalances_TenantId_BranchId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveOpeningBalances_TenantId_DepartmentId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveOpeningBalances_TenantId_SectionId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveManualCorrections_BranchId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveManualCorrections_DepartmentId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveManualCorrections_SectionId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveManualCorrections_TenantId_BranchId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveManualCorrections_TenantId_DepartmentId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveManualCorrections_TenantId_SectionId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEntitlements_BranchId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEntitlements_DepartmentId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEntitlements_SectionId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_BranchId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_DepartmentId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_SectionId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEncashmentRules_BranchId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEncashmentRules_DepartmentId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEncashmentRules_SectionId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEncashmentRules_TenantId_BranchId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEncashmentRules_TenantId_DepartmentId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveEncashmentRules_TenantId_SectionId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveDayTypes_BranchId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveDayTypes_DepartmentId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveDayTypes_SectionId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveDayTypes_TenantId_BranchId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveDayTypes_TenantId_DepartmentId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveDayTypes_TenantId_SectionId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveCarryForwardRules_BranchId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveCarryForwardRules_DepartmentId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveCarryForwardRules_SectionId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveCarryForwardRules_TenantId_BranchId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveCarryForwardRules_TenantId_DepartmentId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveCarryForwardRules_TenantId_SectionId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveBalanceAdjustments_BranchId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveBalanceAdjustments_DepartmentId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveBalanceAdjustments_SectionId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveBalanceAdjustments_TenantId_BranchId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveBalanceAdjustments_TenantId_DepartmentId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveBalanceAdjustments_TenantId_SectionId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovals_BranchId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovals_DepartmentId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovals_SectionId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovals_TenantId_BranchId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovals_TenantId_DepartmentId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovals_TenantId_SectionId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovalLevels_BranchId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovalLevels_DepartmentId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovalLevels_SectionId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovalLevels_TenantId_BranchId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovalLevels_TenantId_DepartmentId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApprovalLevels_TenantId_SectionId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApplications_BranchId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApplications_DepartmentId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApplications_SectionId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApplications_TenantId_BranchId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApplications_TenantId_DepartmentId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveApplications_TenantId_SectionId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustments_BranchId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustments_DepartmentId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustments_SectionId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustments_TenantId_BranchId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustments_TenantId_DepartmentId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustments_TenantId_SectionId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustmentReasons_BranchId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustmentReasons_DepartmentId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustmentReasons_SectionId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustmentReasons_TenantId_BranchId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustmentReasons_TenantId_DepartmentId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveAdjustmentReasons_TenantId_SectionId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropIndex(
                name: "IX_HrmJobGrades_BranchId",
                table: "HrmJobGrades");

            migrationBuilder.DropIndex(
                name: "IX_HrmJobGrades_DepartmentId",
                table: "HrmJobGrades");

            migrationBuilder.DropIndex(
                name: "IX_HrmJobGrades_SectionId",
                table: "HrmJobGrades");

            migrationBuilder.DropIndex(
                name: "IX_HrmJobGrades_TenantId_BranchId",
                table: "HrmJobGrades");

            migrationBuilder.DropIndex(
                name: "IX_HrmJobGrades_TenantId_DepartmentId",
                table: "HrmJobGrades");

            migrationBuilder.DropIndex(
                name: "IX_HrmJobGrades_TenantId_SectionId",
                table: "HrmJobGrades");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsurancePolicySetups_BranchId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsurancePolicySetups_DepartmentId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsurancePolicySetups_SectionId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsurancePolicySetups_TenantId_BranchId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsurancePolicySetups_TenantId_DepartmentId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsurancePolicySetups_TenantId_SectionId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsuranceClaims_DepartmentId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsuranceClaims_SectionId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsuranceClaims_TenantId_DepartmentId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropIndex(
                name: "IX_HrmInsuranceClaims_TenantId_SectionId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropIndex(
                name: "IX_HrmHolidayCalendars_BranchId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropIndex(
                name: "IX_HrmHolidayCalendars_DepartmentId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropIndex(
                name: "IX_HrmHolidayCalendars_SectionId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropIndex(
                name: "IX_HrmHolidayCalendars_TenantId_BranchId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropIndex(
                name: "IX_HrmHolidayCalendars_TenantId_DepartmentId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropIndex(
                name: "IX_HrmHolidayCalendars_TenantId_SectionId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuitySettlements_DepartmentId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuitySettlements_SectionId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuitySettlements_TenantId_DepartmentId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuitySettlements_TenantId_SectionId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityPolicySetups_BranchId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityPolicySetups_DepartmentId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityPolicySetups_SectionId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_BranchId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_DepartmentId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_SectionId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityCalculations_DepartmentId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityCalculations_SectionId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityCalculations_TenantId_DepartmentId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropIndex(
                name: "IX_HrmGratuityCalculations_TenantId_SectionId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropIndex(
                name: "IX_HrmFestivalBonusEntries_DepartmentId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmFestivalBonusEntries_SectionId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_DepartmentId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_SectionId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeWelfareRequests_DepartmentId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeWelfareRequests_SectionId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeWelfareRequests_TenantId_DepartmentId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeWelfareRequests_TenantId_SectionId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTypes_BranchId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTypes_DepartmentId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTypes_SectionId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTypes_TenantId_BranchId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTypes_TenantId_DepartmentId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTypes_TenantId_SectionId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTransfers_BranchId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTransfers_DepartmentId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTransfers_SectionId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_BranchId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_DepartmentId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_SectionId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTerminations_BranchId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTerminations_DepartmentId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTerminations_SectionId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_BranchId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_DepartmentId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_SectionId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeShiftAssignments_BranchId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeShiftAssignments_DepartmentId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeShiftAssignments_SectionId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeShiftAssignments_TenantId_BranchId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeShiftAssignments_TenantId_DepartmentId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeShiftAssignments_TenantId_SectionId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryDetails_BranchId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryDetails_DepartmentId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryDetails_SectionId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryDetails_TenantId_BranchId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryDetails_TenantId_DepartmentId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryDetails_TenantId_SectionId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryAssignments_DepartmentId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryAssignments_SectionId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryAssignments_TenantId_DepartmentId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeSalaryAssignments_TenantId_SectionId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePromotions_BranchId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePromotions_DepartmentId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePromotions_SectionId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePromotions_TenantId_BranchId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePromotions_TenantId_DepartmentId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePromotions_TenantId_SectionId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePfContributions_DepartmentId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePfContributions_SectionId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_DepartmentId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_SectionId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeParents_BranchId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeParents_DepartmentId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeParents_SectionId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeParents_TenantId_BranchId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeParents_TenantId_DepartmentId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeParents_TenantId_SectionId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeNominees_BranchId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeNominees_DepartmentId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeNominees_SectionId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeNominees_TenantId_BranchId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeNominees_TenantId_DepartmentId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeNominees_TenantId_SectionId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanRecoveries_DepartmentId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanRecoveries_SectionId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanRecoveries_TenantId_DepartmentId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanRecoveries_TenantId_SectionId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanApplications_DepartmentId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanApplications_SectionId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_DepartmentId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_SectionId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeJobResponsibilities_BranchId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeJobResponsibilities_DepartmentId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeJobResponsibilities_SectionId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeJobResponsibilities_TenantId_BranchId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeJobResponsibilities_TenantId_DepartmentId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeJobResponsibilities_TenantId_SectionId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_SectionId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_TenantId_DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeInsuranceEnrollments_TenantId_SectionId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeFiles_BranchId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeFiles_DepartmentId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeFiles_SectionId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeFiles_TenantId_BranchId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeFiles_TenantId_DepartmentId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeFiles_TenantId_SectionId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmploymentRecords_BranchId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmploymentRecords_DepartmentId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmploymentRecords_SectionId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmploymentRecords_TenantId_BranchId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmploymentRecords_TenantId_DepartmentId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmploymentRecords_TenantId_SectionId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmergencyContacts_BranchId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmergencyContacts_DepartmentId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmergencyContacts_SectionId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmergencyContacts_TenantId_BranchId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmergencyContacts_TenantId_DepartmentId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEmergencyContacts_TenantId_SectionId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEducations_BranchId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEducations_DepartmentId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEducations_SectionId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEducations_TenantId_BranchId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEducations_TenantId_DepartmentId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeEducations_TenantId_SectionId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeChildren_BranchId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeChildren_DepartmentId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeChildren_SectionId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeChildren_TenantId_BranchId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeChildren_TenantId_DepartmentId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeChildren_TenantId_SectionId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBiometricMappings_BranchId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBiometricMappings_DepartmentId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBiometricMappings_SectionId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_BranchId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_DepartmentId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_SectionId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBenefitAssignments_DepartmentId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBenefitAssignments_SectionId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBenefitAssignments_TenantId_DepartmentId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeBenefitAssignments_TenantId_SectionId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeAcademicRecords_BranchId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeAcademicRecords_DepartmentId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeAcademicRecords_SectionId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeAcademicRecords_TenantId_BranchId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeAcademicRecords_TenantId_DepartmentId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmEmployeeAcademicRecords_TenantId_SectionId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmDesignations_BranchId",
                table: "HrmDesignations");

            migrationBuilder.DropIndex(
                name: "IX_HrmDesignations_DepartmentId",
                table: "HrmDesignations");

            migrationBuilder.DropIndex(
                name: "IX_HrmDesignations_SectionId",
                table: "HrmDesignations");

            migrationBuilder.DropIndex(
                name: "IX_HrmDesignations_TenantId_BranchId",
                table: "HrmDesignations");

            migrationBuilder.DropIndex(
                name: "IX_HrmDesignations_TenantId_DepartmentId",
                table: "HrmDesignations");

            migrationBuilder.DropIndex(
                name: "IX_HrmDesignations_TenantId_SectionId",
                table: "HrmDesignations");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusSetups_BranchId",
                table: "HrmBonusSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusSetups_DepartmentId",
                table: "HrmBonusSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusSetups_SectionId",
                table: "HrmBonusSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusSetups_TenantId_BranchId",
                table: "HrmBonusSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusSetups_TenantId_DepartmentId",
                table: "HrmBonusSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusSetups_TenantId_SectionId",
                table: "HrmBonusSetups");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusIncentiveEntries_DepartmentId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusIncentiveEntries_SectionId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusIncentiveEntries_TenantId_DepartmentId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmBonusIncentiveEntries_TenantId_SectionId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRegularizations_BranchId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRegularizations_DepartmentId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRegularizations_SectionId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRegularizations_TenantId_BranchId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRegularizations_TenantId_DepartmentId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRegularizations_TenantId_SectionId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePolicies_BranchId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePolicies_DepartmentId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePolicies_SectionId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePolicies_TenantId_BranchId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePolicies_TenantId_DepartmentId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePolicies_TenantId_SectionId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceLocations_BranchId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceLocations_DepartmentId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceLocations_SectionId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceLocations_TenantId_BranchId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceLocations_TenantId_DepartmentId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceLocations_TenantId_SectionId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceImportBatches_BranchId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceImportBatches_DepartmentId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceImportBatches_SectionId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceImportBatches_TenantId_BranchId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceImportBatches_TenantId_DepartmentId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceImportBatches_TenantId_SectionId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDevices_BranchId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDevices_DepartmentId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDevices_SectionId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDevices_TenantId_BranchId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDevices_TenantId_DepartmentId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDevices_TenantId_SectionId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceLogs_BranchId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceLogs_DepartmentId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceLogs_SectionId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceLogs_TenantId_BranchId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceLogs_TenantId_DepartmentId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceLogs_TenantId_SectionId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceConnections_BranchId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceConnections_DepartmentId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceConnections_SectionId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_BranchId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_DepartmentId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_SectionId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmWelfareFundSetups");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmWeeklyOffSetups");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmShiftSchedules");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmShifts");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmShifts");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmShifts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmShiftRotations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmShiftRotations");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmShiftRotations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmShiftRotationItems");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmSalaryStructures");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmSalaryStructureItems");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmSalaryIncrementAdjustments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmSalaryComponents");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmProvidentFundSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmPayrollRuns");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmPayrollRunLines");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmPayrollPolicyRules");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmPayrollInputs");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmPayrollDeductionAdjustments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmOvertimeRequests");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmOvertimePolicies");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmOvertimeEntries");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmOvertimeAdjustments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmMedicalClaimEntries");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmMedicalBenefitSetups");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveYearSettings");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveTypes");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveSupportingDocuments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveReasons");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeavePolicies");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveManualCorrections");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveEntitlements");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveEncashmentRules");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveDayTypes");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveCarryForwardRules");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveBalanceAdjustments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveApprovals");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveApprovalLevels");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveApplications");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveAdjustments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmLeaveAdjustmentReasons");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmJobGrades");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmJobGrades");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmJobGrades");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmInsurancePolicySetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmInsuranceClaims");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmHolidayCalendars");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmGratuitySettlements");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmGratuityPolicySetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmGratuityCalculations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmFestivalBonusEntries");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeWelfareRequests");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeTypes");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeTransfers");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeTerminations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeShiftAssignments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeSalaryDetails");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeSalaryAssignments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeePromotions");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeePfContributions");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeParents");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeNominees");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeLoanApplications");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeJobResponsibilities");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeInsuranceEnrollments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeFiles");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeEmploymentRecords");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeEmergencyContacts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeEducations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeChildren");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeBiometricMappings");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmEmployeeAcademicRecords");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmDesignations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmDesignations");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmDesignations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmBonusSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmBonusSetups");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmBonusSetups");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmBonusIncentiveEntries");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendanceRegularizations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendancePolicies");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendanceLocations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendanceImportBatches");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendanceDevices");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendanceDeviceLogs");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendanceDeviceConnections");
        }
    }
}
