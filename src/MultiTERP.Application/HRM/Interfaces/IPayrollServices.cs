using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface ISalaryComponentService
{
    Task<IReadOnlyList<SalaryComponentDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<SalaryComponentDto> CreateAsync(SalaryComponentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, SalaryComponentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ISalaryStructureService
{
    Task<IReadOnlyList<SalaryStructureDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<SalaryStructureDto> CreateAsync(SalaryStructureRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, SalaryStructureRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeSalaryAssignmentService
{
    Task<IReadOnlyList<EmployeeSalaryAssignmentDto>> GetAllAsync(
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeSalaryAssignmentDto> CreateAsync(EmployeeSalaryAssignmentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeSalaryAssignmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPayrollPolicyRuleService
{
    Task<IReadOnlyList<PayrollPolicyRuleDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PayrollPolicyRuleDto> CreateAsync(PayrollPolicyRuleRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, PayrollPolicyRuleRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ISalaryIncrementService
{
    Task<IReadOnlyList<SalaryIncrementAdjustmentDto>> GetAllAsync(
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<SalaryIncrementAdjustmentDto> CreateAsync(SalaryIncrementAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, SalaryIncrementAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task<SalaryIncrementAdjustmentDto> ApplyAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IBonusIncentiveService
{
    Task<IReadOnlyList<BonusIncentiveEntryDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<BonusIncentiveEntryDto> CreateAsync(BonusIncentiveEntryRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, BonusIncentiveEntryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPayrollDeductionService
{
    Task<IReadOnlyList<PayrollDeductionAdjustmentDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PayrollDeductionAdjustmentDto> CreateAsync(PayrollDeductionAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, PayrollDeductionAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPayrollInputService
{
    Task<IReadOnlyList<PayrollInputDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PayrollInputDto> CreateAsync(PayrollInputRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, PayrollInputRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PayrollInputImportResultDto> ImportFromAttendanceAsync(
        PayrollInputImportRequest request,
        CancellationToken cancellationToken = default);
}

public interface IPayrollProcessingService
{
    Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<PayrollRunDto?> GetRunAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollRunLineDto>> GetLinesAsync(Guid? runId, CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PayrollRunDto> CreateRunAsync(PayrollRunRequest request, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> ProcessRunAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteRunAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPayrollReviewService
{
    Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollRunLineDto>> GetLinesAsync(Guid? runId, CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PayrollRunDto> VerifyAsync(Guid id, PayrollDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface IPayrollApprovalService
{
    Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PayrollRunDto> ApproveAsync(Guid id, PayrollDecisionRequest request, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> RejectAsync(Guid id, PayrollDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface IPayrollDisbursementService
{
    Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(
        string? status,
        int? payYear,
        int? payMonth,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollRunLineDto>> GetLinesAsync(Guid? runId, CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<PayrollRunDto> DisburseAsync(Guid id, PayrollDisbursementRequest request, CancellationToken cancellationToken = default);
}

public interface ISalarySheetService
{
    Task<IReadOnlyList<PayrollRunLineDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        Guid? runId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IEmployeePayslipService
{
    Task<IReadOnlyList<PayslipReportRowDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        Guid? runId,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IPayrollSummaryService
{
    Task<IReadOnlyList<PayrollRunDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<PayrollLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}
