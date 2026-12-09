using FluentValidation;
using MultiTERP.Application.CRM.DTOs;

namespace MultiTERP.Application.CRM.Validators;

public sealed class CustomerTypeRequestValidator : AbstractValidator<CustomerTypeRequest>
{
    public CustomerTypeRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}
