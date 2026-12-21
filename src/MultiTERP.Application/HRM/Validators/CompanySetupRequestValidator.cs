using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class CompanySetupRequestValidator : AbstractValidator<CompanySetupRequest>
{
    public CompanySetupRequestValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LegalName).MaximumLength(200);
        RuleFor(x => x.CompanyCode).MaximumLength(50);
        RuleFor(x => x.Email)
            .MaximumLength(200)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(40);
        RuleFor(x => x.Website).MaximumLength(300);
        RuleFor(x => x.AddressLine1).MaximumLength(250);
        RuleFor(x => x.AddressLine2).MaximumLength(250);
        RuleFor(x => x.City).MaximumLength(120);
        RuleFor(x => x.State).MaximumLength(120);
        RuleFor(x => x.PostalCode).MaximumLength(30);
        RuleFor(x => x.Country).MaximumLength(120);
        RuleFor(x => x.TaxIdentifier).MaximumLength(60);
        RuleFor(x => x.CurrencyCode).MaximumLength(10);
    }
}
