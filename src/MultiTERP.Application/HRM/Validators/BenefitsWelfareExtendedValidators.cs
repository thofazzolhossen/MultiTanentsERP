using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class InsurancePolicySetupRequestValidator : AbstractValidator<InsurancePolicySetupRequest>
{
    public InsurancePolicySetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the policy name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the policy code.").MaximumLength(30);
        RuleFor(x => x.PolicyType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.InsurancePolicyTypes, out _))
            .WithMessage("Select a valid insurance policy type.");
        RuleFor(x => x.ProviderName).NotEmpty().WithMessage("Enter the insurance provider.").MaximumLength(160);
        RuleFor(x => x.CoverageAmount).GreaterThanOrEqualTo(0m).WithMessage("Coverage amount cannot be negative.");
        RuleFor(x => x.AnnualPremium).GreaterThanOrEqualTo(0m).WithMessage("Annual premium cannot be negative.");
        RuleFor(x => x.EmployeeContribution).GreaterThanOrEqualTo(0m).WithMessage("Employee contribution cannot be negative.");
        RuleFor(x => x.EmployerContribution).GreaterThanOrEqualTo(0m).WithMessage("Employer contribution cannot be negative.");
        RuleFor(x => x.ClaimLimit).GreaterThanOrEqualTo(0m).WithMessage("Claim limit cannot be negative.");
        RuleFor(x => x.EligibilityMonths).InclusiveBetween(0, 600).WithMessage("Eligibility months must be between 0 and 600.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.EffectiveTo)
            .Must((request, effectiveTo) => !effectiveTo.HasValue || effectiveTo.Value.Date >= request.EffectiveFrom.Date)
            .WithMessage("Effective to date cannot be earlier than the effective from date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class EmployeeInsuranceEnrollmentRequestValidator : AbstractValidator<EmployeeInsuranceEnrollmentRequest>
{
    public EmployeeInsuranceEnrollmentRequestValidator()
    {
        RuleFor(x => x.EnrollmentNo).MaximumLength(40);
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.InsurancePolicySetupId).NotEmpty().WithMessage("Select an insurance policy.");
        RuleFor(x => x.EnrollmentDate).NotEmpty().WithMessage("Select the enrollment date.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.EffectiveTo)
            .Must((request, effectiveTo) => !effectiveTo.HasValue || effectiveTo.Value.Date >= request.EffectiveFrom.Date)
            .WithMessage("Effective to date cannot be earlier than the effective from date.");
        RuleFor(x => x.CoverageAmount).GreaterThanOrEqualTo(0m).WithMessage("Coverage amount cannot be negative.");
        RuleFor(x => x.EmployeeContribution).GreaterThanOrEqualTo(0m).WithMessage("Employee contribution cannot be negative.");
        RuleFor(x => x.EmployerContribution).GreaterThanOrEqualTo(0m).WithMessage("Employer contribution cannot be negative.");
        RuleFor(x => x.NomineeName).MaximumLength(120);
        RuleFor(x => x.NomineeRelation).MaximumLength(60);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class InsuranceClaimRequestValidator : AbstractValidator<InsuranceClaimRequest>
{
    public InsuranceClaimRequestValidator()
    {
        RuleFor(x => x.ClaimNo).MaximumLength(40);
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.ClaimDate).NotEmpty().WithMessage("Select the claim date.");
        RuleFor(x => x.IncidentDate).NotEmpty().WithMessage("Select the incident date.");
        RuleFor(x => x.ClaimDate)
            .Must((request, claimDate) => claimDate.Date >= request.IncidentDate.Date)
            .WithMessage("Claim date cannot be earlier than the incident date.");
        RuleFor(x => x.ClaimType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.InsuranceClaimTypes, out _))
            .WithMessage("Select a valid insurance claim type.");
        RuleFor(x => x.ProviderName).NotEmpty().WithMessage("Enter the hospital / provider name.").MaximumLength(160);
        RuleFor(x => x.Diagnosis).NotEmpty().WithMessage("Enter the diagnosis / treatment details.").MaximumLength(500);
        RuleFor(x => x.ClaimAmount).GreaterThan(0m).WithMessage("Claim amount must be greater than zero.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class InsuranceClaimDecisionRequestValidator : AbstractValidator<InsuranceClaimDecisionRequest>
{
    public InsuranceClaimDecisionRequestValidator()
    {
        RuleFor(x => x.ApprovedAmount).GreaterThanOrEqualTo(0m).WithMessage("Approved amount cannot be negative.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class InsuranceClaimSettlementRequestValidator : AbstractValidator<InsuranceClaimSettlementRequest>
{
    public InsuranceClaimSettlementRequestValidator()
    {
        RuleFor(x => x.ReferenceNo).NotEmpty().WithMessage("Enter the settlement reference.").MaximumLength(100);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class MedicalBenefitSetupRequestValidator : AbstractValidator<MedicalBenefitSetupRequest>
{
    public MedicalBenefitSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the medical benefit name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the medical benefit code.").MaximumLength(30);
        RuleFor(x => x.BenefitType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.MedicalBenefitTypes, out _))
            .WithMessage("Select a valid medical benefit type.");
        RuleFor(x => x.AnnualLimit).GreaterThanOrEqualTo(0m).WithMessage("Annual limit cannot be negative.");
        RuleFor(x => x.PerVisitLimit).GreaterThanOrEqualTo(0m).WithMessage("Per-visit limit cannot be negative.");
        RuleFor(x => x.CoveragePercent).InclusiveBetween(0m, 100m).WithMessage("Coverage percentage must be between 0 and 100.");
        RuleFor(x => x.EligibilityMonths).InclusiveBetween(0, 600).WithMessage("Eligibility months must be between 0 and 600.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class MedicalClaimEntryRequestValidator : AbstractValidator<MedicalClaimEntryRequest>
{
    public MedicalClaimEntryRequestValidator()
    {
        RuleFor(x => x.ClaimNo).MaximumLength(40);
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.ClaimDate).NotEmpty().WithMessage("Select the claim date.");
        RuleFor(x => x.TreatmentDate).NotEmpty().WithMessage("Select the treatment date.");
        RuleFor(x => x.ClaimDate)
            .Must((request, claimDate) => claimDate.Date >= request.TreatmentDate.Date)
            .WithMessage("Claim date cannot be earlier than the treatment date.");
        RuleFor(x => x.ClaimType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.MedicalBenefitTypes, out _))
            .WithMessage("Select a valid medical claim type.");
        RuleFor(x => x.ProviderName).NotEmpty().WithMessage("Enter the hospital / clinic name.").MaximumLength(160);
        RuleFor(x => x.Diagnosis).NotEmpty().WithMessage("Enter the diagnosis.").MaximumLength(500);
        RuleFor(x => x.PatientName).MaximumLength(120);
        RuleFor(x => x.ClaimAmount).GreaterThan(0m).WithMessage("Claim amount must be greater than zero.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class MedicalClaimDecisionRequestValidator : AbstractValidator<MedicalClaimDecisionRequest>
{
    public MedicalClaimDecisionRequestValidator()
    {
        RuleFor(x => x.ApprovedAmount).GreaterThanOrEqualTo(0m).WithMessage("Approved amount cannot be negative.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class MedicalClaimPaymentRequestValidator : AbstractValidator<MedicalClaimPaymentRequest>
{
    public MedicalClaimPaymentRequestValidator()
    {
        RuleFor(x => x.PaymentReference).NotEmpty().WithMessage("Enter the payment reference.").MaximumLength(100);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class WelfareFundSetupRequestValidator : AbstractValidator<WelfareFundSetupRequest>
{
    public WelfareFundSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the welfare fund name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the welfare fund code.").MaximumLength(30);
        RuleFor(x => x.FundType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.WelfareFundTypes, out _))
            .WithMessage("Select a valid welfare fund type.");
        RuleFor(x => x.MonthlyEmployeeContribution).GreaterThanOrEqualTo(0m)
            .WithMessage("Monthly employee contribution cannot be negative.");
        RuleFor(x => x.MonthlyEmployerContribution).GreaterThanOrEqualTo(0m)
            .WithMessage("Monthly employer contribution cannot be negative.");
        RuleFor(x => x.OpeningBalance).GreaterThanOrEqualTo(0m).WithMessage("Opening balance cannot be negative.");
        RuleFor(x => x.MaximumAssistanceAmount).GreaterThanOrEqualTo(0m)
            .WithMessage("Maximum assistance amount cannot be negative.");
        RuleFor(x => x.EligibilityMonths).InclusiveBetween(0, 600).WithMessage("Eligibility months must be between 0 and 600.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class EmployeeWelfareRequestInputValidator : AbstractValidator<EmployeeWelfareRequestInput>
{
    public EmployeeWelfareRequestInputValidator()
    {
        RuleFor(x => x.RequestNo).MaximumLength(40);
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.WelfareFundSetupId).NotEmpty().WithMessage("Select a welfare fund.");
        RuleFor(x => x.AssistanceType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.WelfareAssistanceTypes, out _))
            .WithMessage("Select a valid assistance type.");
        RuleFor(x => x.RequestDate).NotEmpty().WithMessage("Select the request date.");
        RuleFor(x => x.RequiredDate)
            .Must((request, requiredDate) => !requiredDate.HasValue || requiredDate.Value.Date >= request.RequestDate.Date)
            .WithMessage("Required date cannot be earlier than the request date.");
        RuleFor(x => x.RequestedAmount).GreaterThan(0m).WithMessage("Requested amount must be greater than zero.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Enter the reason for assistance.").MaximumLength(1000);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class WelfareRequestDecisionRequestValidator : AbstractValidator<WelfareRequestDecisionRequest>
{
    public WelfareRequestDecisionRequestValidator()
    {
        RuleFor(x => x.ApprovedAmount).GreaterThanOrEqualTo(0m).WithMessage("Approved amount cannot be negative.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class WelfareRequestDisbursementRequestValidator : AbstractValidator<WelfareRequestDisbursementRequest>
{
    public WelfareRequestDisbursementRequestValidator()
    {
        RuleFor(x => x.PaymentMethod)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.LoanPaymentMethods, out _))
            .WithMessage("Select a valid payment method.");
        RuleFor(x => x.ReferenceNo).NotEmpty().WithMessage("Enter the payment reference.").MaximumLength(100);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}
