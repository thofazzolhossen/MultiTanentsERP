using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class LeadStagesRequestValidator : AbstractValidator<LeadStagesRequest>
{
    public LeadStagesRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}
