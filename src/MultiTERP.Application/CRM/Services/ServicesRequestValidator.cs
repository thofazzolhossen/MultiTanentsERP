using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class ServicesRequestValidator : AbstractValidator<ServicesRequest>
{
    public ServicesRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}
