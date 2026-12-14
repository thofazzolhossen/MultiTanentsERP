using FluentValidation;

namespace MultiTERP.Application.Automation;

public sealed class AutomationLeadRequestValidator : AbstractValidator<AutomationLeadRequest>
{
    public AutomationLeadRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Email).NotEmpty().MaximumLength(256).EmailAddress();
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(32);
        RuleFor(x => x.EstimatedBudget).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x.ExternalId).MaximumLength(64);

        RuleFor(x => x.CustomerType).NotEmpty().MaximumLength(128);
        RuleFor(x => x.LeadSource).NotEmpty().MaximumLength(128);
        RuleFor(x => x.LeadStage).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Service).NotEmpty().MaximumLength(128);
        RuleFor(x => x.AssignedTo).MaximumLength(256);
        RuleFor(x => x.RowNumber)
            .GreaterThan(0)
            .When(x => x.RowNumber.HasValue);
    }
}
