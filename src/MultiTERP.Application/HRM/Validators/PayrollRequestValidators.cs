using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class SalaryComponentRequestValidator : AbstractValidator<SalaryComponentRequest>
{
    public SalaryComponentRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the component name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the component code.").MaximumLength(30);
        RuleFor(x => x.ComponentType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.ComponentTypes, out _))
            .WithMessage("Select a valid component type.");
        RuleFor(x => x.CalculationType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.CalculationTypes, out _))
            .WithMessage("Select a valid calculation type.");
        RuleFor(x => x.PercentageBase)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.PercentageBases, out _))
            .WithMessage("Select a valid percentage base.");
        RuleFor(x => x.DefaultAmount).GreaterThanOrEqualTo(0m).WithMessage("Default amount cannot be negative.");
        RuleFor(x => x.Percentage).InclusiveBetween(0m, 100m).WithMessage("Percentage must be between 0 and 100.");
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0).WithMessage("Display order cannot be negative.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class SalaryStructureRequestValidator : AbstractValidator<SalaryStructureRequest>
{
    public SalaryStructureRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the structure name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the structure code.").MaximumLength(30);
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.PayFrequency)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.PayFrequencies, out _))
            .WithMessage("Select a valid pay frequency.");
        RuleFor(x => x.Currency).NotEmpty().WithMessage("Enter the currency.").MaximumLength(10);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class EmployeeSalaryAssignmentRequestValidator : AbstractValidator<EmployeeSalaryAssignmentRequest>
{
    public EmployeeSalaryAssignmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.BasicSalary).GreaterThan(0m).WithMessage("Basic salary must be greater than zero.");
        RuleFor(x => x.Currency).NotEmpty().WithMessage("Enter the currency.").MaximumLength(10);
        RuleFor(x => x.PayFrequency)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.PayFrequencies, out _))
            .WithMessage("Select a valid pay frequency.");
        RuleFor(x => x.PaymentMethod)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.PaymentMethods, out _))
            .WithMessage("Select a valid payment method.");
        RuleFor(x => x.Status)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.AssignmentStatuses, out _))
            .WithMessage("Select a valid assignment status.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class PayrollPolicyRuleRequestValidator : AbstractValidator<PayrollPolicyRuleRequest>
{
    public PayrollPolicyRuleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the policy name.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Enter the policy code.").MaximumLength(30);
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.WorkingDaysPerMonth).InclusiveBetween(1m, 31m)
            .WithMessage("Working days per month must be between 1 and 31.");
        RuleFor(x => x.WorkingHoursPerDay).InclusiveBetween(1m, 24m)
            .WithMessage("Working hours per day must be between 1 and 24.");
        RuleFor(x => x.LateGraceMinutes).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.AllowedLateCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateDeductionAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.OvertimeRateMultiplier).GreaterThan(0m);
        RuleFor(x => x.TaxPercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.ProvidentFundEmployeePercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.ProvidentFundEmployerPercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.RoundOffMode)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.RoundOffModes, out _))
            .WithMessage("Select a valid round-off mode.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class SalaryIncrementAdjustmentRequestValidator : AbstractValidator<SalaryIncrementAdjustmentRequest>
{
    public SalaryIncrementAdjustmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.EffectiveDate).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.AdjustmentType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.IncrementTypes, out _))
            .WithMessage("Select a valid adjustment type.");
        RuleFor(x => x.PreviousBasicSalary).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.NewBasicSalary).GreaterThan(0m).WithMessage("New basic salary must be greater than zero.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Enter the adjustment reason.").MaximumLength(1000);
    }
}

public sealed class BonusIncentiveEntryRequestValidator : AbstractValidator<BonusIncentiveEntryRequest>
{
    public BonusIncentiveEntryRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.EntryType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.BonusTypes, out _))
            .WithMessage("Select a valid bonus type.");
        RuleFor(x => x.Title).NotEmpty().WithMessage("Enter the bonus title.").MaximumLength(160);
        RuleFor(x => x.PayYear).InclusiveBetween(2000, 2100).WithMessage("Select a valid pay year.");
        RuleFor(x => x.PayMonth).InclusiveBetween(1, 12).WithMessage("Select a valid pay month.");
        RuleFor(x => x.Amount).GreaterThan(0m).WithMessage("Amount must be greater than zero.");
        RuleFor(x => x.Status)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.EntryStatuses, out _))
            .WithMessage("Select a valid status.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class PayrollDeductionAdjustmentRequestValidator : AbstractValidator<PayrollDeductionAdjustmentRequest>
{
    public PayrollDeductionAdjustmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.DeductionType)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.DeductionTypes, out _))
            .WithMessage("Select a valid deduction type.");
        RuleFor(x => x.Description).NotEmpty().WithMessage("Enter the deduction description.").MaximumLength(500);
        RuleFor(x => x.PayYear).InclusiveBetween(2000, 2100).WithMessage("Select a valid pay year.");
        RuleFor(x => x.PayMonth).InclusiveBetween(1, 12).WithMessage("Select a valid pay month.");
        RuleFor(x => x.Amount).GreaterThan(0m).WithMessage("Amount must be greater than zero.");
        RuleFor(x => x.RecoveryMode)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.RecoveryModes, out _))
            .WithMessage("Select a valid recovery mode.");
        RuleFor(x => x.Status)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.EntryStatuses, out _))
            .WithMessage("Select a valid status.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class PayrollInputRequestValidator : AbstractValidator<PayrollInputRequest>
{
    public PayrollInputRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.PayYear).InclusiveBetween(2000, 2100).WithMessage("Select a valid pay year.");
        RuleFor(x => x.PayMonth).InclusiveBetween(1, 12).WithMessage("Select a valid pay month.");
        RuleFor(x => x.WorkingDays).InclusiveBetween(0m, 31m);
        RuleFor(x => x.PresentDays).InclusiveBetween(0m, 31m);
        RuleFor(x => x.PaidLeaveDays).InclusiveBetween(0m, 31m);
        RuleFor(x => x.AbsentDays).InclusiveBetween(0m, 31m);
        RuleFor(x => x.OvertimeHours).InclusiveBetween(0m, 744m);
        RuleFor(x => x.LateCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class PayrollInputImportRequestValidator : AbstractValidator<PayrollInputImportRequest>
{
    public PayrollInputImportRequestValidator()
    {
        RuleFor(x => x.PayYear).InclusiveBetween(2000, 2100).WithMessage("Select a valid pay year.");
        RuleFor(x => x.PayMonth).InclusiveBetween(1, 12).WithMessage("Select a valid pay month.");
    }
}

public sealed class PayrollRunRequestValidator : AbstractValidator<PayrollRunRequest>
{
    public PayrollRunRequestValidator()
    {
        RuleFor(x => x.Title).MaximumLength(160);
        RuleFor(x => x.PayYear).InclusiveBetween(2000, 2100).WithMessage("Select a valid pay year.");
        RuleFor(x => x.PayMonth).InclusiveBetween(1, 12).WithMessage("Select a valid pay month.");
        RuleFor(x => x.PayDate).NotEmpty().WithMessage("Select the pay date.");
        RuleFor(x => x.PayFrequency)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.PayFrequencies, out _))
            .WithMessage("Select a valid pay frequency.");
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public sealed class PayrollDecisionRequestValidator : AbstractValidator<PayrollDecisionRequest>
{
    public PayrollDecisionRequestValidator()
    {
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class PayrollDisbursementRequestValidator : AbstractValidator<PayrollDisbursementRequest>
{
    public PayrollDisbursementRequestValidator()
    {
        RuleFor(x => x.PaymentMethod)
            .Must(value => PayrollOptionValues.TryCanonicalize(value, PayrollOptionValues.PaymentMethods, out _))
            .WithMessage("Select a valid payment method.");
        RuleFor(x => x.PaymentReference).MaximumLength(100);
    }
}
