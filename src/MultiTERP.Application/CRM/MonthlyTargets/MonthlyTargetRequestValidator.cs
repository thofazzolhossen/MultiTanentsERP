using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class MonthlyTargetRequestValidator : AbstractValidator<MonthlyTargetRequest>
{
    public MonthlyTargetRequestValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100);

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12);

        RuleFor(x => x.AssignedUserId)
            .NotEmpty()
            .WithMessage("Choose the owner for this target.");

        RuleFor(x => x.TargetAmount)
            .GreaterThan(0m)
            .LessThanOrEqualTo(1_000_000_000m);

        RuleFor(x => x.Notes).MaximumLength(512);
    }
}
