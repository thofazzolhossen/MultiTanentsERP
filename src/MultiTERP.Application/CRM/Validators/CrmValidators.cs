using FluentValidation;
using MultiTERP.Application.CRM.DTOs;

namespace MultiTERP.Application.CRM.Validators;

public sealed class CustomerTypesRequestValidator : AbstractValidator<CustomerTypesRequest>
{
    public CustomerTypesRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}

public sealed class LeadSourcesRequestValidator : AbstractValidator<LeadSourcesRequest>
{
    public LeadSourcesRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}
