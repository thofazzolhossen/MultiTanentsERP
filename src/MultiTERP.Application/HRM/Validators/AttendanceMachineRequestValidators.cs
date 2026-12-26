using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class EmployeeBiometricMappingRequestValidator
    : AbstractValidator<EmployeeBiometricMappingRequest>
{
    public EmployeeBiometricMappingRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.BiometricId)
            .NotEmpty().WithMessage("Enter the biometric ID.")
            .MaximumLength(80).WithMessage("Biometric ID cannot exceed 80 characters.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class AssignUnmatchedPunchRequestValidator
    : AbstractValidator<AssignUnmatchedPunchRequest>
{
    public AssignUnmatchedPunchRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee to match this punch.");
    }
}
