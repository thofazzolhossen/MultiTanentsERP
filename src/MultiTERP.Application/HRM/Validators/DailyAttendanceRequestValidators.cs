using FluentValidation;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Mappings;

namespace MultiTERP.Application.HRM.Validators;

public sealed class AttendanceRecordRequestValidator : AbstractValidator<AttendanceRecordRequest>
{
    public AttendanceRecordRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.AttendanceDate).NotEmpty().WithMessage("Select the attendance date.");
        RuleFor(x => x.Status).NotEmpty().WithMessage("Select the attendance status.");
        RuleFor(x => x.Status)
            .Must(status => AttendanceStatusValues.TryCanonicalize(status, out _))
            .WithMessage("Select a valid attendance status.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));
        RuleFor(x => x.Source)
            .Must(source => AttendanceSourceValues.TryCanonicalize(source, out _))
            .WithMessage("Select a valid attendance source.")
            .When(x => !string.IsNullOrWhiteSpace(x.Source));
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x.CheckOutTime)
            .Must((request, checkOut) =>
                !request.CheckInTime.HasValue || !checkOut.HasValue || checkOut.Value > request.CheckInTime.Value)
            .WithMessage("Check-out time must be after check-in time.");
    }
}

public sealed class AttendanceCorrectionRequestValidator : AbstractValidator<AttendanceCorrectionRequest>
{
    public AttendanceCorrectionRequestValidator()
    {
        RuleFor(x => x.Status).NotEmpty().WithMessage("Select the attendance status.");
        RuleFor(x => x.Status)
            .Must(status => AttendanceStatusValues.TryCanonicalize(status, out _))
            .WithMessage("Select a valid attendance status.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));
        RuleFor(x => x.CorrectionReason)
            .NotEmpty().WithMessage("Enter the correction reason.")
            .MaximumLength(1000);
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x.CheckOutTime)
            .Must((request, checkOut) =>
                !request.CheckInTime.HasValue || !checkOut.HasValue || checkOut.Value > request.CheckInTime.Value)
            .WithMessage("Check-out time must be after check-in time.");
    }
}

public sealed class AttendanceRegularizationRequestValidator : AbstractValidator<AttendanceRegularizationRequest>
{
    public AttendanceRegularizationRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.AttendanceDate).NotEmpty().WithMessage("Select the attendance date.");
        RuleFor(x => x.RequestType)
            .Must(type => DailyAttendanceMappings.TryCanonicalRequestType(type, out _))
            .WithMessage("Select a valid request type.");
        RuleFor(x => x.RequestedStatus).NotEmpty().WithMessage("Select the requested status.");
        RuleFor(x => x.RequestedStatus)
            .Must(status => AttendanceStatusValues.TryCanonicalize(status, out _))
            .WithMessage("Select a valid requested status.")
            .When(x => !string.IsNullOrWhiteSpace(x.RequestedStatus));
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Enter the reason for the request.")
            .MaximumLength(1000);
        RuleFor(x => x.RequestedCheckOut)
            .Must((request, checkOut) =>
                !request.RequestedCheckIn.HasValue || !checkOut.HasValue || checkOut.Value > request.RequestedCheckIn.Value)
            .WithMessage("Requested check-out time must be after requested check-in time.");
    }
}

public sealed class AttendanceDecisionRequestValidator : AbstractValidator<AttendanceDecisionRequest>
{
    public AttendanceDecisionRequestValidator()
    {
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class AttendancePunchRequestValidator : AbstractValidator<AttendancePunchRequest>
{
    public AttendancePunchRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.PunchTime).NotEmpty().WithMessage("Enter the punch time.");
        RuleFor(x => x.PunchType)
            .Must(type => DailyAttendanceMappings.TryCanonicalPunchType(type, out _))
            .WithMessage("Punch type must be CheckIn or CheckOut.");
        RuleFor(x => x.Source)
            .Must(source => AttendanceSourceValues.TryCanonicalize(source, out _))
            .WithMessage("Select a valid source.")
            .When(x => !string.IsNullOrWhiteSpace(x.Source));
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class BulkAttendanceRequestValidator : AbstractValidator<BulkAttendanceRequest>
{
    public BulkAttendanceRequestValidator()
    {
        RuleFor(x => x.FromDate).NotEmpty().WithMessage("Select the from date.");
        RuleFor(x => x.ToDate).NotEmpty().WithMessage("Select the to date.");
        RuleFor(x => x.ToDate)
            .Must((request, toDate) => toDate.Date >= request.FromDate.Date)
            .WithMessage("The to date cannot be before the from date.");
        RuleFor(x => x.ToDate)
            .Must((request, toDate) => (toDate.Date - request.FromDate.Date).TotalDays <= 366)
            .WithMessage("Process at most 366 days at a time.");
    }
}

public sealed class AttendanceDeviceLogRequestValidator : AbstractValidator<AttendanceDeviceLogRequest>
{
    public AttendanceDeviceLogRequestValidator()
    {
        RuleFor(x => x.PunchTime).NotEmpty().WithMessage("Enter the punch time.");
        RuleFor(x => x.PunchType)
            .Must(type => DailyAttendanceMappings.TryCanonicalPunchType(type, out _))
            .WithMessage("Punch type must be CheckIn or CheckOut.");
        RuleFor(x => x.EmployeeNo).MaximumLength(30);
        RuleFor(x => x.BiometricId).MaximumLength(80);
        RuleFor(x => x.RawData).MaximumLength(4000);
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x)
            .Must(x => x.EmployeeId.HasValue ||
                       !string.IsNullOrWhiteSpace(x.EmployeeNo) ||
                       !string.IsNullOrWhiteSpace(x.BiometricId))
            .WithName("EmployeeId")
            .WithMessage("Select an employee, enter an employee number, or enter a biometric ID.");
    }
}

public sealed class DeviceLogProcessRequestValidator : AbstractValidator<DeviceLogProcessRequest>
{
    public DeviceLogProcessRequestValidator()
    {
        RuleFor(x => x.ToDate)
            .Must((request, toDate) =>
                !request.FromDate.HasValue || !toDate.HasValue || toDate.Value.Date >= request.FromDate.Value.Date)
            .WithMessage("The to date cannot be before the from date.");
    }
}
