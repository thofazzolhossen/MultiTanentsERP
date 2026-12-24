using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class LeaveCarryForwardRuleRequestValidator : AbstractValidator<LeaveCarryForwardRuleRequest>
{
    public LeaveCarryForwardRuleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.MaxCarryForwardDays).InclusiveBetween(0m, 365m);
        RuleFor(x => x.ExpiryMonths).InclusiveBetween(0, 60);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.MaxCarryForwardDays)
            .GreaterThan(0m)
            .WithMessage("Enter the maximum carry-forward days.");
    }
}

public sealed class LeaveEncashmentRuleRequestValidator : AbstractValidator<LeaveEncashmentRuleRequest>
{
    public LeaveEncashmentRuleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.MaxEncashmentDays)
            .GreaterThan(0m).WithMessage("Enter the maximum encashment days.")
            .InclusiveBetween(0m, 365m);
        RuleFor(x => x.MinimumBalanceAfterEncashment).InclusiveBetween(0m, 365m);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class LeaveYearSettingRequestValidator : AbstractValidator<LeaveYearSettingRequest>
{
    public LeaveYearSettingRequestValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.StartDate).NotEmpty().WithMessage("Select the leave year start date.");
        RuleFor(x => x.EndDate).NotEmpty().WithMessage("Select the leave year end date.");
        RuleFor(x => x.EndDate)
            .Must((request, endDate) => endDate.Date >= request.StartDate.Date)
            .WithMessage("The leave year end date cannot be before the start date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class LeaveDayTypeRequestValidator : AbstractValidator<LeaveDayTypeRequest>
{
    public LeaveDayTypeRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.DayValue).InclusiveBetween(0.25m, 1m);
        RuleFor(x => x.Session)
            .Must(session => string.IsNullOrWhiteSpace(session) ||
                             LeaveHalfDaySessionValues.TryCanonicalize(session, out _))
            .WithMessage("Select a valid half-day session.");
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Session)
            .NotEmpty()
            .When(x => x.IsHalfDay)
            .WithMessage("Select the half-day session.");
    }
}

public sealed class LeaveReasonRequestValidator : AbstractValidator<LeaveReasonRequest>
{
    public LeaveReasonRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class LeaveSupportingDocumentRequestValidator : AbstractValidator<LeaveSupportingDocumentRequest>
{
    public LeaveSupportingDocumentRequestValidator()
    {
        RuleFor(x => x.DocumentName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.DocumentPath).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public sealed class LeaveApprovalLevelRequestValidator : AbstractValidator<LeaveApprovalLevelRequest>
{
    public LeaveApprovalLevelRequestValidator()
    {
        RuleFor(x => x.LeavePolicyId).NotEmpty().WithMessage("Select a leave policy.");
        RuleFor(x => x.LevelNumber).InclusiveBetween(1, 10);
        RuleFor(x => x.ApproverRole).NotEmpty().MaximumLength(120).WithMessage("Enter the approver role.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class LeaveDecisionRequestValidator : AbstractValidator<LeaveDecisionRequest>
{
    public LeaveDecisionRequestValidator()
    {
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class LeaveBalanceAdjustmentRequestValidator : AbstractValidator<LeaveBalanceAdjustmentRequest>
{
    public LeaveBalanceAdjustmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.LeaveYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.AdjustmentType)
            .Must(type => LeaveAdjustmentTypeValues.TryCanonicalize(type, out var canonical) &&
                          LeaveAdjustmentTypeValues.BalanceTypes.Contains(canonical))
            .WithMessage("Select Add or Deduct.");
        RuleFor(x => x.Days)
            .GreaterThan(0m).WithMessage("Enter adjustment days greater than zero.")
            .InclusiveBetween(0m, 365m);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000).WithMessage("Enter the adjustment reason.");
        RuleFor(x => x.AdjustmentDate).NotEmpty().WithMessage("Select the adjustment date.");
    }
}

public sealed class LeaveManualCorrectionRequestValidator : AbstractValidator<LeaveManualCorrectionRequest>
{
    public LeaveManualCorrectionRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Select a leave type.");
        RuleFor(x => x.LeaveYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.CorrectedBalance).InclusiveBetween(0m, 365m);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000).WithMessage("Enter the correction reason.");
        RuleFor(x => x.CorrectionDate).NotEmpty().WithMessage("Select the correction date.");
    }
}

public sealed class LeaveAdjustmentReasonRequestValidator : AbstractValidator<LeaveAdjustmentReasonRequest>
{
    public LeaveAdjustmentReasonRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.AdjustmentType)
            .Must(type => LeaveAdjustmentTypeValues.TryCanonicalize(type, out _))
            .WithMessage("Select Add, Deduct or Both.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
