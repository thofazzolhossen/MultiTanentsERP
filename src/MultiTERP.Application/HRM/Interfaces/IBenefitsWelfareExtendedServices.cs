using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

// ---------- 6. Insurance Management ----------

public interface IInsurancePolicySetupService
{
    Task<IReadOnlyList<InsurancePolicySetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<InsurancePolicySetupDto> CreateAsync(InsurancePolicySetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, InsurancePolicySetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeInsuranceEnrollmentService
{
    Task<IReadOnlyList<EmployeeInsuranceEnrollmentDto>> GetAllAsync(
        Guid? branchId,
        Guid? policyId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeInsuranceEnrollmentDto> CreateAsync(EmployeeInsuranceEnrollmentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeInsuranceEnrollmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeInsuranceEnrollmentDto> ApproveAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeInsuranceEnrollmentDto> CancelAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IInsuranceClaimService
{
    Task<IReadOnlyList<InsuranceClaimDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        Guid? employeeId,
        string? claimType,
        string? search,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> CreateAsync(InsuranceClaimRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, InsuranceClaimRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> ApproveAsync(Guid id, InsuranceClaimDecisionRequest request, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> RejectAsync(Guid id, InsuranceClaimDecisionRequest request, CancellationToken cancellationToken = default);
    Task<InsuranceClaimDto> SettleAsync(Guid id, InsuranceClaimSettlementRequest request, CancellationToken cancellationToken = default);
}

// ---------- 7. Medical Benefits Management ----------

public interface IMedicalBenefitSetupService
{
    Task<IReadOnlyList<MedicalBenefitSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<MedicalBenefitSetupDto> CreateAsync(MedicalBenefitSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, MedicalBenefitSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IMedicalClaimEntryService
{
    Task<IReadOnlyList<MedicalClaimEntryDto>> GetAllAsync(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<MedicalClaimEntryDto> CreateAsync(MedicalClaimEntryRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, MedicalClaimEntryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IMedicalClaimApprovalService
{
    Task<IReadOnlyList<MedicalClaimEntryDto>> GetAllAsync(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<MedicalClaimEntryDto> ApproveAsync(Guid id, MedicalClaimDecisionRequest request, CancellationToken cancellationToken = default);
    Task<MedicalClaimEntryDto> RejectAsync(Guid id, MedicalClaimDecisionRequest request, CancellationToken cancellationToken = default);
    Task<MedicalClaimEntryDto> MarkPaidAsync(Guid id, MedicalClaimPaymentRequest request, CancellationToken cancellationToken = default);
}

// ---------- 8. Employee Welfare Management ----------

public interface IWelfareFundSetupService
{
    Task<IReadOnlyList<WelfareFundSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<WelfareFundSetupDto> CreateAsync(WelfareFundSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, WelfareFundSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeWelfareRequestService
{
    Task<IReadOnlyList<EmployeeWelfareRequestDto>> GetAllAsync(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeWelfareRequestDto> CreateAsync(EmployeeWelfareRequestInput input, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeWelfareRequestInput input, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IWelfareAssistanceApprovalService
{
    Task<IReadOnlyList<EmployeeWelfareRequestDto>> GetAllAsync(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeWelfareRequestDto> ApproveAsync(Guid id, WelfareRequestDecisionRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeWelfareRequestDto> RejectAsync(Guid id, WelfareRequestDecisionRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeWelfareRequestDto> DisburseAsync(Guid id, WelfareRequestDisbursementRequest request, CancellationToken cancellationToken = default);
}

// ---------- 9. Benefits & Welfare Reports ----------

public interface IEmployeeBenefitSummaryService
{
    Task<IReadOnlyList<EmployeeBenefitSummaryDto>> GetAllAsync(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IInsuranceReportService
{
    Task<IReadOnlyList<InsuranceReportRowDto>> GetAllAsync(
        Guid? branchId,
        Guid? policyId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IMedicalClaimReportService
{
    Task<IReadOnlyList<MedicalClaimEntryDto>> GetAllAsync(
        int? claimYear,
        Guid? branchId,
        Guid? employeeId,
        Guid? benefitId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IWelfareExpenseReportService
{
    Task<IReadOnlyList<EmployeeWelfareRequestDto>> GetAllAsync(
        int? year,
        Guid? branchId,
        Guid? employeeId,
        Guid? fundId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}
