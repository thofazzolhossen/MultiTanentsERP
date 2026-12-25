using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class EmployeeBenefitAssignmentRequestValidator : AbstractValidator<EmployeeBenefitAssignmentRequest>
{
    public EmployeeBenefitAssignmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.BenefitName).NotEmpty().WithMessage("Enter the benefit name.").MaximumLength(160);
        RuleFor(x => x.BenefitCode).NotEmpty().WithMessage("Enter the benefit code.").MaximumLength(30);
        RuleFor(x => x.BenefitType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.BenefitTypes, out _))
            .WithMessage("Select a valid benefit type.");
        RuleFor(x => x.EnrollmentDate).NotEmpty().WithMessage("Select the enrollment date.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.EffectiveTo)
            .Must((request, effectiveTo) => !effectiveTo.HasValue || effectiveTo.Value.Date >= request.EffectiveFrom.Date)
            .WithMessage("Effective to date cannot be earlier than the effective from date.");
        RuleFor(x => x.EmployerContribution).GreaterThanOrEqualTo(0m).WithMessage("Employer contribution cannot be negative.");
        RuleFor(x => x.EmployeeContribution).GreaterThanOrEqualTo(0m).WithMessage("Employee contribution cannot be negative.");
        RuleFor(x => x.CoverageAmount).GreaterThanOrEqualTo(0m).WithMessage("Coverage amount cannot be negative.");
        RuleFor(x => x.Status)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.BenefitStatuses, out _))
            .WithMessage("Select a valid benefit status.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class BonusSetupRequestValidator : AbstractValidator<BonusSetupRequest>
{
    public BonusSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the bonus setup name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the bonus setup code.").MaximumLength(30);
        RuleFor(x => x.BonusType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.BonusSetupTypes, out _))
            .WithMessage("Select a valid bonus type.");
        RuleFor(x => x.CalculationType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.CalculationTypes, out _))
            .WithMessage("Select a valid calculation type.");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0m).WithMessage("Amount cannot be negative.");
        RuleFor(x => x.Percentage).InclusiveBetween(0m, 100m).WithMessage("Percentage must be between 0 and 100.");
        RuleFor(x => x.PercentageBase)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.BonusBases, out _))
            .WithMessage("Select a valid percentage base.");
        RuleFor(x => x.EligibilityMonths).InclusiveBetween(0, 600).WithMessage("Eligibility months must be between 0 and 600.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class FestivalBonusEntryRequestValidator : AbstractValidator<FestivalBonusEntryRequest>
{
    public FestivalBonusEntryRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.FestivalName).NotEmpty().WithMessage("Enter the festival name.").MaximumLength(120);
        RuleFor(x => x.BonusYear).InclusiveBetween(2000, 2100).WithMessage("Select a valid bonus year.");
        RuleFor(x => x.BasicSalary).GreaterThan(0m).WithMessage("Basic salary must be greater than zero.");
        RuleFor(x => x.BonusAmount).GreaterThanOrEqualTo(0m).WithMessage("Bonus amount cannot be negative.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class ProvidentFundSetupRequestValidator : AbstractValidator<ProvidentFundSetupRequest>
{
    public ProvidentFundSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the PF setup name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the PF setup code.").MaximumLength(30);
        RuleFor(x => x.EmployeeContributionPercent).InclusiveBetween(0m, 100m)
            .WithMessage("Employee contribution percentage must be between 0 and 100.");
        RuleFor(x => x.EmployerContributionPercent).InclusiveBetween(0m, 100m)
            .WithMessage("Employer contribution percentage must be between 0 and 100.");
        RuleFor(x => x.ContributionBase)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.ContributionBases, out _))
            .WithMessage("Select a valid contribution base.");
        RuleFor(x => x.InterestRatePercent).InclusiveBetween(0m, 100m)
            .WithMessage("Interest rate must be between 0 and 100.");
        RuleFor(x => x.EligibilityMonths).InclusiveBetween(0, 600).WithMessage("Eligibility months must be between 0 and 600.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class EmployeePfContributionRequestValidator : AbstractValidator<EmployeePfContributionRequest>
{
    public EmployeePfContributionRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.PayYear).InclusiveBetween(2000, 2100).WithMessage("Select a valid pay year.");
        RuleFor(x => x.PayMonth).InclusiveBetween(1, 12).WithMessage("Select a valid pay month.");
        RuleFor(x => x.BasicSalary).GreaterThan(0m).WithMessage("Basic salary must be greater than zero.");
        RuleFor(x => x.InterestAmount).GreaterThanOrEqualTo(0m).WithMessage("Interest amount cannot be negative.");
        RuleFor(x => x.Status)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.PfContributionStatuses, out _))
            .WithMessage("Select a valid contribution status.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class GratuityPolicySetupRequestValidator : AbstractValidator<GratuityPolicySetupRequest>
{
    public GratuityPolicySetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the gratuity policy name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the gratuity policy code.").MaximumLength(30);
        RuleFor(x => x.GratuityDaysPerYear).InclusiveBetween(1m, 365m)
            .WithMessage("Gratuity days per year must be between 1 and 365.");
        RuleFor(x => x.WorkingDaysPerMonth).InclusiveBetween(1m, 31m)
            .WithMessage("Working days per month must be between 1 and 31.");
        RuleFor(x => x.EligibilityYears).InclusiveBetween(0m, 60m)
            .WithMessage("Eligibility years must be between 0 and 60.");
        RuleFor(x => x.MaximumAmount).GreaterThanOrEqualTo(0m).WithMessage("Maximum amount cannot be negative.");
        RuleFor(x => x.CalculationBase)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.GratuityCalculationBases, out _))
            .WithMessage("Select a valid calculation base.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class GratuityCalculationRequestValidator : AbstractValidator<GratuityCalculationRequest>
{
    public GratuityCalculationRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.GratuityPolicySetupId).NotEmpty().WithMessage("Select a gratuity policy.");
        RuleFor(x => x.JoinDate).NotEmpty().WithMessage("Select the join date.");
        RuleFor(x => x.CalculationDate).NotEmpty().WithMessage("Select the calculation date.");
        RuleFor(x => x.CalculationDate)
            .Must((request, calculationDate) => calculationDate.Date >= request.JoinDate.Date)
            .WithMessage("Calculation date cannot be earlier than the join date.");
        RuleFor(x => x.LastBasicSalary).GreaterThan(0m).WithMessage("Last basic salary must be greater than zero.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class GratuitySettlementRequestValidator : AbstractValidator<GratuitySettlementRequest>
{
    public GratuitySettlementRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.SettlementDate).NotEmpty().WithMessage("Select the settlement date.");
        RuleFor(x => x.SettledAmount).GreaterThan(0m).WithMessage("Settled amount must be greater than zero.");
        RuleFor(x => x.PaymentMethod)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.LoanPaymentMethods, out _))
            .WithMessage("Select a valid payment method.");
        RuleFor(x => x.ReferenceNo).NotEmpty().WithMessage("Enter the payment reference.").MaximumLength(60);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeLoanApplicationRequestValidator : AbstractValidator<EmployeeLoanApplicationRequest>
{
    public EmployeeLoanApplicationRequestValidator()
    {
        RuleFor(x => x.LoanNo).MaximumLength(40);
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.LoanType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.LoanTypes, out _))
            .WithMessage("Select a valid loan type.");
        RuleFor(x => x.LoanAmount).GreaterThan(0m).WithMessage("Loan amount must be greater than zero.");
        RuleFor(x => x.InstallmentCount).InclusiveBetween(1, 360)
            .WithMessage("Installment count must be between 1 and 360.");
        RuleFor(x => x.InterestRatePercent).InclusiveBetween(0m, 100m)
            .WithMessage("Interest rate must be between 0 and 100.");
        RuleFor(x => x.Purpose).NotEmpty().WithMessage("Enter the loan purpose.").MaximumLength(500);
        RuleFor(x => x.ApplicationDate).NotEmpty().WithMessage("Select the application date.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class LoanDecisionRequestValidator : AbstractValidator<LoanDecisionRequest>
{
    public LoanDecisionRequestValidator()
    {
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeLoanDisbursementRequestValidator : AbstractValidator<EmployeeLoanDisbursementRequest>
{
    public EmployeeLoanDisbursementRequestValidator()
    {
        RuleFor(x => x.PaymentMethod)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.LoanPaymentMethods, out _))
            .WithMessage("Select a valid payment method.");
        RuleFor(x => x.ReferenceNo).NotEmpty().WithMessage("Enter the disbursement reference.").MaximumLength(100);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeLoanRecoveryRequestValidator : AbstractValidator<EmployeeLoanRecoveryRequest>
{
    public EmployeeLoanRecoveryRequestValidator()
    {
        RuleFor(x => x.EmployeeLoanApplicationId).NotEmpty().WithMessage("Select a loan.");
        RuleFor(x => x.RecoveryDate).NotEmpty().WithMessage("Select the recovery date.");
        RuleFor(x => x.Amount).GreaterThan(0m).WithMessage("Recovery amount must be greater than zero.");
        RuleFor(x => x.Mode)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, BenefitsWelfareOptionValues.LoanRecoveryModes, out _))
            .WithMessage("Select a valid recovery mode.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}
