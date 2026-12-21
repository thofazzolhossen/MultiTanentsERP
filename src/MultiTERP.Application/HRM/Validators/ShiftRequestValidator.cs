using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class ShiftRequestValidator : AbstractValidator<ShiftRequest>
{
    public ShiftRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.StartTime)
            .NotNull()
            .WithMessage("Start time is required.")
            .Must(BeValidTime)
            .WithMessage("Start time must be between 00:00 and 23:59.");
        RuleFor(x => x.EndTime)
            .NotNull()
            .WithMessage("End time is required.")
            .Must(BeValidTime)
            .WithMessage("End time must be between 00:00 and 23:59.")
            .Must((request, endTime) =>
                !endTime.HasValue ||
                !request.StartTime.HasValue ||
                endTime.Value != request.StartTime.Value)
            .WithMessage("End time must be different from start time.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }

    private static bool BeValidTime(TimeSpan? value) =>
        !value.HasValue || (value.Value >= TimeSpan.Zero && value.Value < TimeSpan.FromDays(1));
}
