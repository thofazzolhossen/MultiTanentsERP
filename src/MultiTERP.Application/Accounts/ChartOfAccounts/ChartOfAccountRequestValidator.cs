using FluentValidation;

namespace MultiTERP.Application.Accounts;

public sealed class ChartOfAccountRequestValidator : AbstractValidator<ChartOfAccountRequest>
{
    public ChartOfAccountRequestValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(32);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(160);

        RuleFor(x => x.AccountType)
            .IsInEnum();

        RuleFor(x => x.ParentAccountId)
            .NotEqual(Guid.Empty)
            .When(x => x.ParentAccountId.HasValue)
            .WithMessage("Choose a valid parent account.");

        RuleFor(x => x.Description)
            .MaximumLength(1000);
    }
}
