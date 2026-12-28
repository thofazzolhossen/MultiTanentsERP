using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Mappings;

public static class DailyAttendanceMappings
{
    private static readonly TimeSpan DefaultOfficeInTime = new(9, 0, 0);
    private static readonly TimeSpan DefaultOfficeOutTime = new(18, 0, 0);

    public static string EmployeeFullName(Employee? employee)
    {
        if (employee is null)
        {
            return string.Empty;
        }

        return string.Join(" ", new[] { employee.FirstName, employee.MiddleName, employee.LastName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    public static bool TryCanonicalPunchType(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        if (string.Equals(key, "CheckIn", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "In", StringComparison.OrdinalIgnoreCase) ||
            key == "0")
        {
            canonical = "CheckIn";
            return true;
        }

        if (string.Equals(key, "CheckOut", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "Out", StringComparison.OrdinalIgnoreCase) ||
            key == "1")
        {
            canonical = "CheckOut";
            return true;
        }

        return false;
    }

    public static bool TryCanonicalRequestType(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var key = value.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
        if (string.Equals(key, "Correction", StringComparison.OrdinalIgnoreCase))
        {
            canonical = "Correction";
            return true;
        }

        if (string.Equals(key, "MissingPunch", StringComparison.OrdinalIgnoreCase))
        {
            canonical = "MissingPunch";
            return true;
        }

        if (string.Equals(key, "Regularization", StringComparison.OrdinalIgnoreCase))
        {
            canonical = "Regularization";
            return true;
        }

        if (string.Equals(key, "OutOfOffice", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "Permission", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "OutsideOffice", StringComparison.OrdinalIgnoreCase))
        {
            canonical = "OutOfOffice";
            return true;
        }

        return false;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static AttendanceRecordDto ToDto(this AttendanceRecord entity) =>
        entity.ToDto((AttendanceTimingCatalog?)null);

    internal static AttendanceRecordDto ToDto(
        this AttendanceRecord entity,
        AttendanceTimingCatalog? timingCatalog)
    {
        var office = timingCatalog?.OfficeTimeSetups.FirstOrDefault();
        var officeInTime = entity.ShiftStartTime ?? office?.StartTime ?? DefaultOfficeInTime;
        var officeOutTime = entity.ShiftEndTime ?? office?.EndTime ?? DefaultOfficeOutTime;
        var graceMinutes = Math.Max(0, timingCatalog?.DefaultPolicy?.LateGraceMinutes ?? 0);

        return new AttendanceRecordDto(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeFullName(entity.Employee),
            entity.Department?.Name ?? entity.Employee?.Department?.Name,
            entity.ShiftId,
            entity.ShiftName,
            entity.ShiftCode,
            entity.ShiftStartTime,
            entity.ShiftEndTime,
            officeInTime,
            officeOutTime,
            graceMinutes,
            entity.AttendanceDate,
            entity.CheckInTime,
            entity.CheckOutTime,
            entity.Status,
            entity.WorkMinutes,
            entity.OvertimeMinutes,
            entity.IsLate,
            entity.IsEarlyOut,
            entity.Source,
            entity.Remarks,
            entity.IsCorrected,
            entity.CorrectionReason,
            entity.CorrectedBy,
            entity.CorrectedAt,
            entity.CreationTime,
            entity.LastModificationTime,
            entity.BranchId ?? entity.Employee?.BranchId,
            entity.DepartmentId ?? entity.Employee?.DepartmentId,
            entity.SectionId ?? entity.Employee?.SectionId,
            entity.Branch?.Name ?? entity.Employee?.Branch?.Name,
            entity.Section?.Name ?? entity.Employee?.Section?.Name);
    }

    /// <summary>
    /// Copies the employee's branch, department and section onto the attendance record.
    /// Existing snapshots are kept unless <paramref name="overwrite"/> is true.
    /// </summary>
    public static void ApplyOrganizationSnapshot(
        this AttendanceRecord entity,
        Employee? employee,
        bool overwrite = true)
    {
        if (employee is null)
        {
            return;
        }

        if (overwrite || !entity.BranchId.HasValue)
        {
            entity.BranchId = employee.BranchId;
        }

        if (overwrite || !entity.DepartmentId.HasValue)
        {
            entity.DepartmentId = employee.DepartmentId;
        }

        if (overwrite || !entity.SectionId.HasValue)
        {
            entity.SectionId = employee.SectionId;
        }
    }

    public static void ApplyOrganizationSnapshot(this AttendancePunch entity, Employee? employee)
    {
        if (employee is null)
        {
            return;
        }

        entity.BranchId = employee.BranchId;
        entity.DepartmentId = employee.DepartmentId;
        entity.SectionId = employee.SectionId;
    }

    public static void ApplyRequest(this AttendanceRecord entity, AttendanceRecordRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.AttendanceDate = request.AttendanceDate.Date;
        entity.CheckInTime = request.CheckInTime;
        entity.CheckOutTime = request.CheckOutTime;
        entity.Status = AttendanceStatusValues.CanonicalOr(request.Status, AttendanceStatusValues.Present);
        entity.Source = AttendanceSourceValues.TryCanonicalize(request.Source, out var source)
            ? source
            : AttendanceSourceValues.Manual;
        entity.Remarks = Normalize(request.Remarks);
    }

    public static void ApplyCorrection(this AttendanceRecord entity, AttendanceCorrectionRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.CheckInTime = request.CheckInTime;
        entity.CheckOutTime = request.CheckOutTime;
        entity.Status = AttendanceStatusValues.CanonicalOr(request.Status, AttendanceStatusValues.Present);
        entity.Remarks = Normalize(request.Remarks);
    }

    public static MissingAttendanceDto ToMissingDto(
        this AttendanceRecord entity,
        string missingType) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeFullName(entity.Employee),
            entity.Employee?.Department?.Name,
            entity.AttendanceDate,
            entity.CheckInTime,
            entity.CheckOutTime,
            entity.Status,
            missingType,
            true);

    public static AttendanceRegularizationDto ToDto(this AttendanceRegularization entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeFullName(entity.Employee),
            entity.AttendanceDate,
            entity.RequestType,
            entity.RequestedCheckIn,
            entity.RequestedCheckOut,
            entity.RequestedStatus,
            entity.Reason,
            entity.Status,
            entity.ApprovedBy,
            entity.ApprovedAt,
            entity.ApproverRemarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this AttendanceRegularization entity, AttendanceRegularizationRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.AttendanceDate = request.AttendanceDate.Date;
        entity.RequestType = TryCanonicalRequestType(request.RequestType, out var requestType)
            ? requestType
            : "Correction";
        entity.RequestedCheckIn = request.RequestedCheckIn;
        entity.RequestedCheckOut = request.RequestedCheckOut;
        entity.RequestedStatus = AttendanceStatusValues.CanonicalOr(
            request.RequestedStatus,
            AttendanceStatusValues.Present);
        entity.Reason = request.Reason.Trim();
    }

    public static AttendancePunchDto ToDto(this AttendancePunch entity) =>
        new(
            entity.Id,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? string.Empty,
            EmployeeFullName(entity.Employee),
            entity.PunchTime,
            entity.PunchType,
            entity.Source,
            entity.DeviceId,
            entity.Device?.Name,
            entity.LocationId,
            entity.Location?.Name,
            entity.Remarks,
            entity.CreationTime,
            entity.LastModificationTime);

    public static void Apply(this AttendancePunch entity, AttendancePunchRequest request)
    {
        entity.ApplyOrganizationScope(request);
        entity.EmployeeId = request.EmployeeId;
        entity.PunchTime = request.PunchTime;
        entity.PunchType = TryCanonicalPunchType(request.PunchType, out var punchType)
            ? punchType
            : "CheckIn";
        entity.Source = AttendanceSourceValues.TryCanonicalize(request.Source, out var source)
            ? source
            : AttendanceSourceValues.Manual;
        entity.DeviceId = request.DeviceId;
        entity.LocationId = request.LocationId;
        entity.Remarks = Normalize(request.Remarks);
    }

    public static AttendanceDeviceLogDto ToDto(this AttendanceDeviceLog entity) =>
        new(
            entity.Id,
            entity.DeviceId,
            entity.Device?.Name,
            entity.EmployeeId,
            entity.Employee?.EmployeeNo ?? entity.EmployeeNo,
            entity.Employee != null ? EmployeeFullName(entity.Employee) : null,
            entity.BiometricId,
            entity.PunchTime,
            entity.PunchType,
            entity.RawData,
            entity.IsProcessed,
            entity.ProcessStatus,
            entity.ProcessedAt,
            entity.ErrorMessage,
            entity.Remarks,
            entity.CreationTime);

    public static AttendanceImportBatchDto ToDto(this AttendanceImportBatch entity) =>
        new(
            entity.Id,
            entity.FileName,
            entity.FileType,
            entity.TotalRows,
            entity.ImportedRows,
            entity.UpdatedRows,
            entity.SkippedRows,
            entity.FailedRows,
            entity.Status,
            entity.ErrorSummary,
            entity.ImportedAt);
}
