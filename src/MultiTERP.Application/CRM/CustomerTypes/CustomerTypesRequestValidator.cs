using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class CustomerTypesRequestValidator : AbstractValidator<CustomerTypesRequest>
{
    public CustomerTypesRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}
