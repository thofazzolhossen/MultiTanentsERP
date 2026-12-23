using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class EmployeeTransferRequestValidator : AbstractValidator<EmployeeTransferRequest>
{
    public EmployeeTransferRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.TransferDate).NotEmpty().WithMessage("Select the transfer date.");
        RuleFor(x => x.Reason).MaximumLength(1000);
        RuleFor(x => x.Remarks).MaximumLength(2000);
        RuleFor(x => x)
            .Must(x => x.ToBranchId.HasValue || x.ToDepartmentId.HasValue || x.ToSectionId.HasValue || x.ToDesignationId.HasValue)
            .WithName("ToBranchId")
            .WithMessage("Choose at least one destination (branch, department, section or designation).");
    }
}

public sealed class EmployeePromotionRequestValidator : AbstractValidator<EmployeePromotionRequest>
{
    public EmployeePromotionRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.EffectiveDate).NotEmpty().WithMessage("Select the effective date.");
        RuleFor(x => x.ToDesignationId).NotEmpty().WithMessage("Select the new designation.");
        RuleFor(x => x.PreviousSalary).GreaterThanOrEqualTo(0).When(x => x.PreviousSalary.HasValue);
        RuleFor(x => x.NewSalary).GreaterThanOrEqualTo(0).When(x => x.NewSalary.HasValue);
        RuleFor(x => x.Reason).MaximumLength(1000);
        RuleFor(x => x.Remarks).MaximumLength(2000);
    }
}

public sealed class EmployeeTerminationRequestValidator : AbstractValidator<EmployeeTerminationRequest>
{
    private static readonly string[] AllowedTypes =
    {
        "Termination", "Resignation", "Retirement", "Contract End"
    };

    public EmployeeTerminationRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.TerminationDate).NotEmpty().WithMessage("Select the termination date.");
        RuleFor(x => x.TerminationType)
            .NotEmpty()
            .Must(type => AllowedTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Select a valid termination type.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Enter the reason for termination.").MaximumLength(1000);
        RuleFor(x => x.Remarks).MaximumLength(2000);
    }
}

public sealed class EmployeeNomineeRequestValidator : AbstractValidator<EmployeeNomineeRequest>
{
    public EmployeeNomineeRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter the nominee name.").MaximumLength(160);
        RuleFor(x => x.Relationship).NotEmpty().WithMessage("Enter the relationship.").MaximumLength(60);
        RuleFor(x => x.Gender).MaximumLength(30);
        RuleFor(x => x.NationalId).MaximumLength(60);
        RuleFor(x => x.Phone).MaximumLength(40);
        RuleFor(x => x.Email)
            .MaximumLength(200)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.SharePercentage)
            .InclusiveBetween(0, 100)
            .When(x => x.SharePercentage.HasValue)
            .WithMessage("Share percentage must be between 0 and 100.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}
