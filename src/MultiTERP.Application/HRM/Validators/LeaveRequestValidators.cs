using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class LeaveTypeRequestValidator : AbstractValidator<LeaveTypeRequest>
{
    public LeaveTypeRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.AnnualEntitlementDays).InclusiveBetween(0m, 365m);
    }
}

public sealed class LeavePolicyRequestValidator : AbstractValidator<LeavePolicyRequest>
{
    public LeavePolicyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.AnnualEntitlementDays).InclusiveBetween(0m, 365m);
        RuleFor(x => x.MaxConsecutiveDays).InclusiveBetween(0, 365);
        RuleFor(x => x.ApprovalLevels).InclusiveBetween(1, 5);
        RuleFor(x => x.MaxCarryForwardDays).InclusiveBetween(0m, 365m);
        RuleFor(x => x.CarryForwardExpiryMonths).InclusiveBetween(0, 60);
        RuleFor(x => x.MaxEncashmentDays).InclusiveBetween(0m, 365m);
        RuleFor(x => x.MinimumBalanceAfterEncashment).InclusiveBetween(0m, 365m);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class LeaveEntitlementRequestValidator : AbstractValidator<LeaveEntitlementRequest>
{
    public LeaveEntitlementRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.LeaveYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.EntitledDays).InclusiveBetween(0m, 365m);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class LeaveOpeningBalanceRequestValidator : AbstractValidator<LeaveOpeningBalanceRequest>
{
    public LeaveOpeningBalanceRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.LeaveYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.OpeningDays).InclusiveBetween(0m, 365m);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class LeaveApplicationRequestValidator : AbstractValidator<LeaveApplicationRequest>
{
    public LeaveApplicationRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.FromDate).NotEmpty().WithMessage("Select the leave from date.");
        RuleFor(x => x.ToDate).NotEmpty().WithMessage("Select the leave to date.");
        RuleFor(x => x.ToDate)
            .Must((request, toDate) => toDate.Date >= request.FromDate.Date)
            .WithMessage("The leave to date cannot be before the from date.");
        RuleFor(x => x.FromDate)
            .Must((request, fromDate) => !request.IsHalfDay || request.ToDate.Date == fromDate.Date)
            .WithMessage("A half-day leave must start and end on the same date.");
        RuleFor(x => x.HalfDaySession)
            .Must(session => string.IsNullOrWhiteSpace(session) || LeaveHalfDaySessionValues.TryCanonicalize(session, out _))
            .WithMessage("Select a valid half-day session.");
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Enter the leave reason.")
            .MaximumLength(1000);
        RuleFor(x => x.SupportingDocumentName).MaximumLength(260);
        RuleFor(x => x.SupportingDocumentPath).MaximumLength(500);
    }
}

public sealed class LeaveAdjustmentRequestValidator : AbstractValidator<LeaveAdjustmentRequest>
{
    public LeaveAdjustmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.LeaveYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.AdjustmentDays)
            .NotEqual(0m).WithMessage("Adjustment days cannot be zero.")
            .InclusiveBetween(-365m, 365m);
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Enter the adjustment reason.")
            .MaximumLength(1000);
    }
}
