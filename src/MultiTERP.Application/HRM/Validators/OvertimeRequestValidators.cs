using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class OvertimeRequestRequestValidator : AbstractValidator<OvertimeRequestRequest>
{
    public OvertimeRequestRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.OvertimeDate).NotEmpty().WithMessage("Select the overtime date.");
        RuleFor(x => x.OvertimeType)
            .Must(type => OvertimeTypeValues.TryCanonicalize(type, out _))
            .WithMessage("Select a valid overtime type.");
        RuleFor(x => x.RequestedMinutes)
            .InclusiveBetween(1, 1440)
            .WithMessage("Requested overtime minutes must be between 1 and 1440.");
        RuleFor(x => x.EndTime)
            .Must((request, endTime) =>
                !request.StartTime.HasValue || !endTime.HasValue || endTime.Value > request.StartTime.Value)
            .WithMessage("End time must be after start time.");
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Enter the overtime reason.")
            .MaximumLength(1000);
    }
}

public sealed class OvertimeEntryRequestValidator : AbstractValidator<OvertimeEntryRequest>
{
    public OvertimeEntryRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.OvertimeDate).NotEmpty().WithMessage("Select the overtime date.");
        RuleFor(x => x.OvertimeType)
            .Must(type => OvertimeTypeValues.TryCanonicalize(type, out _))
            .WithMessage("Select a valid overtime type.");
        RuleFor(x => x.Minutes)
            .InclusiveBetween(1, 1440)
            .WithMessage("Overtime minutes must be between 1 and 1440.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class OvertimeCalculationRequestValidator : AbstractValidator<OvertimeCalculationRequest>
{
    public OvertimeCalculationRequestValidator()
    {
        RuleFor(x => x.FromDate).NotEmpty().WithMessage("Select the from date.");
        RuleFor(x => x.ToDate).NotEmpty().WithMessage("Select the to date.");
        RuleFor(x => x.ToDate)
            .Must((request, toDate) => toDate.Date >= request.FromDate.Date)
            .WithMessage("The to date cannot be before the from date.");
        RuleFor(x => x.ToDate)
            .Must((request, toDate) => (toDate.Date - request.FromDate.Date).TotalDays <= 366)
            .WithMessage("Calculate at most 366 days at a time.");
    }
}

public sealed class OvertimeAdjustmentRequestValidator : AbstractValidator<OvertimeAdjustmentRequest>
{
    public OvertimeAdjustmentRequestValidator()
    {
        RuleFor(x => x.OvertimeEntryId).NotEmpty().WithMessage("Select an overtime entry.");
        RuleFor(x => x.AdjustmentMinutes)
            .NotEqual(0).WithMessage("Adjustment minutes cannot be zero.")
            .InclusiveBetween(-1440, 1440)
            .WithMessage("Adjustment minutes must be between -1440 and 1440.");
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Enter the adjustment reason.")
            .MaximumLength(1000);
    }
}
