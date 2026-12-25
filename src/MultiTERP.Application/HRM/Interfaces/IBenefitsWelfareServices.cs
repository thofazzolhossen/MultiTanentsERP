using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IEmployeeBenefitAssignmentService
{
    Task<IReadOnlyList<EmployeeBenefitAssignmentDto>> GetAllAsync(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeBenefitAssignmentDto> CreateAsync(EmployeeBenefitAssignmentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeBenefitAssignmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeBenefitRegisterService
{
    Task<IReadOnlyList<EmployeeBenefitAssignmentDto>> GetAllAsync(
        Guid? branchId,
        string? benefitType,
        string? status,
        string? search,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IBonusSetupService
{
    Task<IReadOnlyList<BonusSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<BonusSetupDto> CreateAsync(BonusSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, BonusSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IFestivalBonusService
{
    Task<IReadOnlyList<FestivalBonusEntryDto>> GetAllAsync(
        int? bonusYear,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<FestivalBonusEntryDto> CreateAsync(FestivalBonusEntryRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, FestivalBonusEntryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FestivalBonusEntryDto> ApproveAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FestivalBonusEntryDto> MarkPaidAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IProvidentFundSetupService
{
    Task<IReadOnlyList<ProvidentFundSetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<ProvidentFundSetupDto> CreateAsync(ProvidentFundSetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, ProvidentFundSetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeePfContributionService
{
    Task<IReadOnlyList<EmployeePfContributionDto>> GetAllAsync(
        int? payYear,
        int? payMonth,
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeePfContributionDto> CreateAsync(EmployeePfContributionRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeePfContributionRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPfStatementService
{
    Task<IReadOnlyList<EmployeePfContributionDto>> GetAllAsync(
        int? payYear,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}

public interface IGratuityPolicySetupService
{
    Task<IReadOnlyList<GratuityPolicySetupDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<GratuityPolicySetupDto> CreateAsync(GratuityPolicySetupRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, GratuityPolicySetupRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IGratuityCalculationService
{
    Task<IReadOnlyList<GratuityCalculationDto>> GetAllAsync(
        Guid? branchId,
        Guid? employeeId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<GratuityCalculationDto> CreateAsync(GratuityCalculationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, GratuityCalculationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GratuityCalculationDto> ApproveAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IGratuitySettlementService
{
    Task<IReadOnlyList<GratuitySettlementDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<GratuitySettlementDto> CreateAsync(GratuitySettlementRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, GratuitySettlementRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GratuitySettlementDto> SettleAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeLoanApplicationService
{
    Task<IReadOnlyList<EmployeeLoanApplicationDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        string? loanType,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeLoanApplicationDto> CreateAsync(EmployeeLoanApplicationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, EmployeeLoanApplicationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IEmployeeLoanApprovalService
{
    Task<IReadOnlyList<EmployeeLoanApplicationDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeLoanApplicationDto> ApproveAsync(Guid id, LoanDecisionRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeLoanApplicationDto> RejectAsync(Guid id, LoanDecisionRequest request, CancellationToken cancellationToken = default);
}

public interface IEmployeeLoanDisbursementService
{
    Task<IReadOnlyList<EmployeeLoanApplicationDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeLoanApplicationDto> DisburseAsync(Guid id, EmployeeLoanDisbursementRequest request, CancellationToken cancellationToken = default);
}

public interface IEmployeeLoanRecoveryService
{
    Task<IReadOnlyList<EmployeeLoanRecoveryDto>> GetAllAsync(
        Guid? loanId,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default);
    Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<EmployeeLoanRecoveryDto> CreateAsync(EmployeeLoanRecoveryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
