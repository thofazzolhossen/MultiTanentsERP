using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class CrmLeadsRequestValidator : AbstractValidator<CrmLeadsRequest>
{
    public CrmLeadsRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Email).NotEmpty().MaximumLength(256).EmailAddress();
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(32);
        RuleFor(x => x.EstimatedBudget).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x.ExternalId).MaximumLength(64);
        RuleFor(x => x.CustomerTypeId).NotEmpty();
        RuleFor(x => x.LeadSourceId).NotEmpty();
        RuleFor(x => x.LeadStageId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
    }
}
