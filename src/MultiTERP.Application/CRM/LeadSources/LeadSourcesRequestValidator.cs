using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class LeadSourcesRequestValidator : AbstractValidator<LeadSourcesRequest>
{
    public LeadSourcesRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}
