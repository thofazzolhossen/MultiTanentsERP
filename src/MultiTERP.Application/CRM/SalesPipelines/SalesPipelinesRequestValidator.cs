using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class SalesPipelinesRequestValidator : AbstractValidator<SalesPipelinesRequest>
{
    public SalesPipelinesRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}
