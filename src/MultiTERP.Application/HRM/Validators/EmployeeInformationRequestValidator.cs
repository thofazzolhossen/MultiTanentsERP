using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class EmployeeInformationRequestValidator : AbstractValidator<EmployeeInformationRequest>
{
    private const int MaxChildRows = 100;

    public EmployeeInformationRequestValidator()
    {
        RuleFor(x => x.EmployeeNo).NotEmpty().MaximumLength(40);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MiddleName).MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PreferredName).MaximumLength(100);
        RuleFor(x => x.Gender).MaximumLength(30);
        RuleFor(x => x.MaritalStatus).MaximumLength(30);
        RuleFor(x => x.BloodGroup).MaximumLength(10);
        RuleFor(x => x.Nationality).MaximumLength(100);
        RuleFor(x => x.Religion).MaximumLength(100);
        RuleFor(x => x.NationalId).MaximumLength(60);
        RuleFor(x => x.PassportNumber).MaximumLength(60);

        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.PersonalEmail).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.PersonalEmail));
        RuleFor(x => x.PhoneNumber).MaximumLength(40);
        RuleFor(x => x.AlternatePhone).MaximumLength(40);
        RuleFor(x => x.PresentAddress).MaximumLength(300);
        RuleFor(x => x.PresentCity).MaximumLength(120);
        RuleFor(x => x.PresentState).MaximumLength(120);
        RuleFor(x => x.PresentPostalCode).MaximumLength(30);
        RuleFor(x => x.PresentCountry).MaximumLength(120);
        RuleFor(x => x.PermanentAddress).MaximumLength(300);
        RuleFor(x => x.PermanentCity).MaximumLength(120);
        RuleFor(x => x.PermanentState).MaximumLength(120);
        RuleFor(x => x.PermanentPostalCode).MaximumLength(30);
        RuleFor(x => x.PermanentCountry).MaximumLength(120);
        RuleFor(x => x.WorkLocation).MaximumLength(200);

        RuleFor(x => x.JoinedOn).NotEmpty();
        RuleFor(x => x.TerminationReason).MaximumLength(1000);
        RuleFor(x => x.EmploymentStatus).MaximumLength(40);
        RuleFor(x => x.MonthlySalary).GreaterThanOrEqualTo(0).When(x => x.MonthlySalary.HasValue);

        RuleFor(x => x.BankName).MaximumLength(200);
        RuleFor(x => x.BankAccountTitle).MaximumLength(200);
        RuleFor(x => x.BankAccountNumber).MaximumLength(80);
        RuleFor(x => x.BankBranch).MaximumLength(200);
        RuleFor(x => x.BankRoutingNumber).MaximumLength(80);
        RuleFor(x => x.BankSwiftCode).MaximumLength(40);
        RuleFor(x => x.BankIban).MaximumLength(80);
        RuleFor(x => x.TaxIdentifier).MaximumLength(100);
        RuleFor(x => x.SocialSecurityNumber).MaximumLength(100);
        RuleFor(x => x.ProvidentFundNumber).MaximumLength(100);
        RuleFor(x => x.PensionNumber).MaximumLength(100);
        RuleFor(x => x.HealthInsuranceProvider).MaximumLength(200);
        RuleFor(x => x.HealthInsurancePolicyNumber).MaximumLength(100);
        RuleFor(x => x.Remarks).MaximumLength(2000);

        RuleFor(x => x.Educations).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} education rows.");
        RuleForEach(x => x.Educations).SetValidator(new EmployeeEducationRequestValidator());

        RuleFor(x => x.AcademicRecords).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} academic record rows.");
        RuleForEach(x => x.AcademicRecords).SetValidator(new EmployeeAcademicRecordRequestValidator());

        RuleFor(x => x.EmploymentRecords).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} employment record rows.");
        RuleForEach(x => x.EmploymentRecords).SetValidator(new EmployeeEmploymentRecordRequestValidator());

        RuleFor(x => x.Parents).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} parent/guardian rows.");
        RuleForEach(x => x.Parents).SetValidator(new EmployeeParentRequestValidator());

        RuleFor(x => x.JobResponsibilities).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} job responsibility rows.");
        RuleForEach(x => x.JobResponsibilities).SetValidator(new EmployeeJobResponsibilityRequestValidator());

        RuleFor(x => x.SalaryDetails).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} salary rows.");
        RuleForEach(x => x.SalaryDetails).SetValidator(new EmployeeSalaryDetailRequestValidator());

        RuleFor(x => x.Children).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} child rows.");
        RuleForEach(x => x.Children).SetValidator(new EmployeeChildRequestValidator());

        RuleFor(x => x.EmergencyContacts).Must(list => list == null || list.Count <= MaxChildRows)
            .WithMessage($"Add no more than {MaxChildRows} emergency contact rows.");
        RuleForEach(x => x.EmergencyContacts).SetValidator(new EmployeeEmergencyContactRequestValidator());
    }
}

public sealed class EmployeeEducationRequestValidator : AbstractValidator<EmployeeEducationRequest>
{
    public EmployeeEducationRequestValidator()
    {
        RuleFor(x => x.Qualification).MaximumLength(160);
        RuleFor(x => x.Institution).MaximumLength(200);
        RuleFor(x => x.FieldOfStudy).MaximumLength(160);
        RuleFor(x => x.Grade).MaximumLength(60);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeAcademicRecordRequestValidator : AbstractValidator<EmployeeAcademicRecordRequest>
{
    public EmployeeAcademicRecordRequestValidator()
    {
        RuleFor(x => x.Examination).MaximumLength(160);
        RuleFor(x => x.BoardOrUniversity).MaximumLength(200);
        RuleFor(x => x.Institution).MaximumLength(200);
        RuleFor(x => x.PassingYear).InclusiveBetween(1800, 2200).When(x => x.PassingYear.HasValue);
        RuleFor(x => x.RollNumber).MaximumLength(80);
        RuleFor(x => x.GradeOrPercentage).MaximumLength(60);
        RuleFor(x => x.Subjects).MaximumLength(500);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeEmploymentRecordRequestValidator : AbstractValidator<EmployeeEmploymentRecordRequest>
{
    public EmployeeEmploymentRecordRequestValidator()
    {
        RuleFor(x => x.CompanyName).MaximumLength(200);
        RuleFor(x => x.JobTitle).MaximumLength(160);
        RuleFor(x => x.Department).MaximumLength(160);
        RuleFor(x => x.EmploymentType).MaximumLength(80);
        RuleFor(x => x.Location).MaximumLength(160);
        RuleFor(x => x.LastSalary).GreaterThanOrEqualTo(0).When(x => x.LastSalary.HasValue);
        RuleFor(x => x.ReportingTo).MaximumLength(160);
        RuleFor(x => x.ReasonForLeaving).MaximumLength(1000);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeParentRequestValidator : AbstractValidator<EmployeeParentRequest>
{
    public EmployeeParentRequestValidator()
    {
        RuleFor(x => x.Relationship).MaximumLength(60);
        RuleFor(x => x.Name).MaximumLength(160);
        RuleFor(x => x.Occupation).MaximumLength(160);
        RuleFor(x => x.Organization).MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(40);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.NationalId).MaximumLength(60);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeJobResponsibilityRequestValidator : AbstractValidator<EmployeeJobResponsibilityRequest>
{
    public EmployeeJobResponsibilityRequestValidator()
    {
        RuleFor(x => x.Title).MaximumLength(160);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Kpi).MaximumLength(500);
        RuleFor(x => x.Priority).MaximumLength(40);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeSalaryDetailRequestValidator : AbstractValidator<EmployeeSalaryDetailRequest>
{
    public EmployeeSalaryDetailRequestValidator()
    {
        RuleFor(x => x.BasicSalary).GreaterThanOrEqualTo(0).When(x => x.BasicSalary.HasValue);
        RuleFor(x => x.HouseAllowance).GreaterThanOrEqualTo(0).When(x => x.HouseAllowance.HasValue);
        RuleFor(x => x.MedicalAllowance).GreaterThanOrEqualTo(0).When(x => x.MedicalAllowance.HasValue);
        RuleFor(x => x.TransportAllowance).GreaterThanOrEqualTo(0).When(x => x.TransportAllowance.HasValue);
        RuleFor(x => x.OtherAllowance).GreaterThanOrEqualTo(0).When(x => x.OtherAllowance.HasValue);
        RuleFor(x => x.GrossSalary).GreaterThanOrEqualTo(0).When(x => x.GrossSalary.HasValue);
        RuleFor(x => x.TaxAmount).GreaterThanOrEqualTo(0).When(x => x.TaxAmount.HasValue);
        RuleFor(x => x.OtherDeductions).GreaterThanOrEqualTo(0).When(x => x.OtherDeductions.HasValue);
        RuleFor(x => x.NetSalary).GreaterThanOrEqualTo(0).When(x => x.NetSalary.HasValue);
        RuleFor(x => x.Currency).MaximumLength(10);
        RuleFor(x => x.PayFrequency).MaximumLength(40);
        RuleFor(x => x.PaymentMethod).MaximumLength(60);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public sealed class EmployeeChildRequestValidator : AbstractValidator<EmployeeChildRequest>
{
    public EmployeeChildRequestValidator()
    {
        RuleFor(x => x.Name).MaximumLength(160);
        RuleFor(x => x.Gender).MaximumLength(30);
        RuleFor(x => x.SchoolOrOccupation).MaximumLength(200);
        RuleFor(x => x.NationalId).MaximumLength(60);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class EmployeeEmergencyContactRequestValidator : AbstractValidator<EmployeeEmergencyContactRequest>
{
    public EmployeeEmergencyContactRequestValidator()
    {
        RuleFor(x => x.Name).MaximumLength(160);
        RuleFor(x => x.Relationship).MaximumLength(60);
        RuleFor(x => x.Phone).MaximumLength(40);
        RuleFor(x => x.AlternatePhone).MaximumLength(40);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}
