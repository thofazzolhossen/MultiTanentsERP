using FluentValidation;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Validators;

public sealed class AttendancePolicyRequestValidator : AbstractValidator<AttendancePolicyRequest>
{
    public AttendancePolicyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Policy name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Policy code is required.").MaximumLength(30);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.LateGraceMinutes).InclusiveBetween(0, 240);
        RuleFor(x => x.EarlyLeavingGraceMinutes).InclusiveBetween(0, 240);
        RuleFor(x => x.StandardWorkHours).GreaterThan(0).LessThanOrEqualTo(24);
        RuleFor(x => x.HalfDayHours).GreaterThan(0).LessThanOrEqualTo(24);
        RuleFor(x => x.HalfDayHours)
            .LessThanOrEqualTo(x => x.StandardWorkHours)
            .WithMessage("Half-day hours cannot exceed standard work hours.");
        RuleFor(x => x.OvertimeAfterMinutes).InclusiveBetween(0, 720);
    }
}

public sealed class ShiftScheduleRequestValidator : AbstractValidator<ShiftScheduleRequest>
{
    public ShiftScheduleRequestValidator()
    {
        RuleFor(x => x.ShiftId).NotEmpty().WithMessage("Select a shift.");
        RuleFor(x => x.Title).NotEmpty().WithMessage("Schedule title is required.").MaximumLength(160);
        RuleFor(x => x.WorkingHours).GreaterThan(0).LessThanOrEqualTo(24);
        RuleFor(x => x.BreakMinutes).InclusiveBetween(0, 480);
        RuleFor(x => x.GraceMinutes).InclusiveBetween(0, 240);
        RuleFor(x => x.OvertimeAfterMinutes).InclusiveBetween(0, 720);
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.EffectiveTo)
            .Must((request, effectiveTo) => !effectiveTo.HasValue || effectiveTo.Value.Date >= request.EffectiveFrom.Date)
            .WithMessage("Effective to date cannot be before the effective from date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class EmployeeShiftAssignmentRequestValidator : AbstractValidator<EmployeeShiftAssignmentRequest>
{
    public EmployeeShiftAssignmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage("Select an employee.");
        RuleFor(x => x.ShiftId).NotEmpty().WithMessage("Select a shift.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.EffectiveTo)
            .Must((request, effectiveTo) => !effectiveTo.HasValue || effectiveTo.Value.Date >= request.EffectiveFrom.Date)
            .WithMessage("Effective to date cannot be before the effective from date.");
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class ShiftRotationRequestValidator : AbstractValidator<ShiftRotationRequest>
{
    public ShiftRotationRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Rotation name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Rotation code is required.").MaximumLength(30);
        RuleFor(x => x.StartDate).NotEmpty().WithMessage("Select the rotation start date.");
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("Add at least one shift to the rotation.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ShiftId).NotEmpty().WithMessage("Select a shift for every rotation row.");
            item.RuleFor(i => i.Sequence).GreaterThan(0);
            item.RuleFor(i => i.Days).GreaterThan(0);
        });
        RuleFor(x => x.Items)
            .Must(items => items.Select(i => i.Sequence).Distinct().Count() == items.Count)
            .WithName("Items")
            .WithMessage("Rotation sequence numbers must be unique.");
    }
}

public sealed class WeeklyOffSetupRequestValidator : AbstractValidator<WeeklyOffSetupRequest>
{
    private static readonly string[] AllowedDays =
    {
        "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"
    };

    public WeeklyOffSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Weekly off name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Weekly off code is required.").MaximumLength(30);
        RuleFor(x => x.Days)
            .NotEmpty()
            .WithMessage("Select at least one weekly off day.");
        RuleForEach(x => x.Days)
            .Must(day => AllowedDays.Contains(day, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Select valid day names.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class HolidayCalendarRequestValidator : AbstractValidator<HolidayCalendarRequest>
{
    private static readonly string[] AllowedTypes =
    {
        "Company", "Festival", "National", "Optional"
    };

    public HolidayCalendarRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Holiday name is required.").MaximumLength(160);
        RuleFor(x => x.HolidayType)
            .NotEmpty()
            .Must(type => AllowedTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Select a valid holiday type.");
        RuleFor(x => x.HolidayDate).NotEmpty().WithMessage("Select the holiday date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class GraceTimeSetupRequestValidator : AbstractValidator<GraceTimeSetupRequest>
{
    private static readonly string[] AllowedTypes =
    {
        "LateArrival", "EarlyLeaving", "Both"
    };

    public GraceTimeSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Grace setup name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Grace setup code is required.").MaximumLength(30);
        RuleFor(x => x.GraceType)
            .NotEmpty()
            .Must(type => AllowedTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Select a valid grace type.");
        RuleFor(x => x.GraceMinutes).InclusiveBetween(1, 240);
        RuleFor(x => x.MaxOccurrencesPerMonth).InclusiveBetween(0, 31);
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class OfficeTimeSetupRequestValidator : AbstractValidator<OfficeTimeSetupRequest>
{
    public OfficeTimeSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Office time name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Office time code is required.").MaximumLength(30);
        RuleFor(x => x.StartTime)
            .Must(time => time >= TimeSpan.Zero && time < TimeSpan.FromDays(1))
            .WithMessage("Select a valid office start time.");
        RuleFor(x => x.EndTime)
            .Must(time => time > TimeSpan.Zero && time <= TimeSpan.FromDays(1))
            .WithMessage("Select a valid office end time.");
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("Office end time must be after the start time.");
        RuleFor(x => x.BreakMinutes).InclusiveBetween(0, 480);
        RuleFor(x => x.LateGraceMinutes).InclusiveBetween(0, 240);
        RuleFor(x => x.EarlyGraceMinutes).InclusiveBetween(0, 240);
        RuleFor(x => x.StandardWorkHours).GreaterThan(0).LessThanOrEqualTo(24);
        RuleFor(x => x.HalfDayHours).GreaterThan(0).LessThanOrEqualTo(24);
        RuleFor(x => x.HalfDayHours)
            .LessThanOrEqualTo(x => x.StandardWorkHours)
            .WithMessage("Half-day hours cannot exceed standard work hours.");
        RuleFor(x => x.OvertimeAfterMinutes).InclusiveBetween(0, 720);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class LateEarlyOutPolicyRequestValidator : AbstractValidator<LateEarlyOutPolicyRequest>
{
    public LateEarlyOutPolicyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Policy name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Policy code is required.").MaximumLength(30);
        RuleFor(x => x.LateAfterMinutes).InclusiveBetween(0, 240);
        RuleFor(x => x.EarlyOutBeforeMinutes).InclusiveBetween(0, 240);
        RuleFor(x => x.LateMarksForHalfDay).InclusiveBetween(1, 31);
        RuleFor(x => x.LateMarksForFullDay).InclusiveBetween(1, 31);
        RuleFor(x => x.EarlyOutMarksForHalfDay).InclusiveBetween(1, 31);
        RuleFor(x => x.EarlyOutMarksForFullDay).InclusiveBetween(1, 31);
        RuleFor(x => x.LateMarksForFullDay)
            .GreaterThanOrEqualTo(x => x.LateMarksForHalfDay)
            .WithMessage("Late marks for full day cannot be less than late marks for half day.");
        RuleFor(x => x.EarlyOutMarksForFullDay)
            .GreaterThanOrEqualTo(x => x.EarlyOutMarksForHalfDay)
            .WithMessage("Early-out marks for full day cannot be less than early-out marks for half day.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class OvertimePolicyRequestValidator : AbstractValidator<OvertimePolicyRequest>
{
    private static readonly string[] AllowedTypes =
    {
        "Weekday", "Weekend", "Holiday", "All"
    };

    public OvertimePolicyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Policy name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Policy code is required.").MaximumLength(30);
        RuleFor(x => x.OvertimeType)
            .NotEmpty()
            .Must(type => AllowedTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Select a valid overtime type.");
        RuleFor(x => x.MinimumMinutes).InclusiveBetween(0, 720);
        RuleFor(x => x.RoundingMinutes).InclusiveBetween(1, 120);
        RuleFor(x => x.RateMultiplier).InclusiveBetween(1m, 5m);
        RuleFor(x => x.MaxMinutesPerDay).InclusiveBetween(0, 1440);
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("Select the effective from date.");
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class AttendanceDeviceSetupRequestValidator : AbstractValidator<AttendanceDeviceSetupRequest>
{
    private static readonly string[] AllowedTypes =
    {
        "Biometric", "FaceRecognition", "Card", "Mobile", "Other"
    };

    public AttendanceDeviceSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Device name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Device code is required.").MaximumLength(30);
        RuleFor(x => x.DeviceType)
            .NotEmpty()
            .Must(type => AllowedTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Select a valid device type.");
        RuleFor(x => x.SerialNumber).NotEmpty().WithMessage("Serial number is required.").MaximumLength(80);
        RuleFor(x => x.IpAddress).MaximumLength(64);
        RuleFor(x => x.Port)
            .InclusiveBetween(1, 65535)
            .When(x => x.Port.HasValue);
        RuleFor(x => x.Location).MaximumLength(160);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class AttendanceLocationSetupRequestValidator : AbstractValidator<AttendanceLocationSetupRequest>
{
    public AttendanceLocationSetupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Location name is required.").MaximumLength(160);
        RuleFor(x => x.Code).NotEmpty().WithMessage("Location code is required.").MaximumLength(30);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m);
        RuleFor(x => x.GeofenceRadiusMeters).InclusiveBetween(1, 10000);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
