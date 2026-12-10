using FluentValidation;

namespace MultiTERP.Application.CRM;

public sealed class LeadStageHistoriesRequestValidator : AbstractValidator<LeadStageHistoriesRequest>
{
    public LeadStageHistoriesRequestValidator()
    {
        RuleFor(x => x.LeadId).NotEmpty();
        RuleFor(x => x.NewStageId).NotEmpty();
        RuleFor(x => x.OldStageId)
            .Must((request, oldStageId) => oldStageId != request.NewStageId)
            .WithMessage("The previous stage and the new stage must be different.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}
