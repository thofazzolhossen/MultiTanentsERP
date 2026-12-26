using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Web.Controllers;

/// <summary>
/// Public, key-authenticated ingress for biometric / attendance machines.
/// Machines send their connection code in the X-Device-Code header; that code
/// resolves both device and tenant, so no interactive login is required.
/// </summary>
[ApiController]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("api/attendance/device")]
public sealed class AttendanceDeviceApiController : ControllerBase
{
    private const long MaxRequestBytes = 512 * 1024;
    private const int MaxPunchesPerBatch = 1000;

    private readonly IAttendanceDeviceIngressService _ingress;
    private readonly ILogger<AttendanceDeviceApiController> _logger;

    public AttendanceDeviceApiController(
        IAttendanceDeviceIngressService ingress,
        ILogger<AttendanceDeviceApiController> logger)
    {
        _ingress = ingress;
        _logger = logger;
    }

    [HttpPost("punch")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Punch(
        [FromHeader(Name = AttendanceDeviceConnectionDefaults.HeaderName)] string? deviceCode,
        [FromBody] AttendanceDevicePunchInput? punch,
        CancellationToken cancellationToken)
    {
        AttendanceDevicePunchIngestResultDto result;
        try
        {
            result = await _ingress.IngestPunchAsync(deviceCode, punch, ClientIp(), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Attendance device single punch ingestion failed.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                success = false,
                status = AttendanceDeviceIngestStatus.Failed,
                message = "The punch could not be received. Try again or contact your administrator."
            });
        }

        return ToPunchResponse(result);
    }

    [HttpPost("punches")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Punches(
        [FromHeader(Name = AttendanceDeviceConnectionDefaults.HeaderName)] string? deviceCode,
        [FromBody] AttendanceDevicePunchBatchRequest? request,
        CancellationToken cancellationToken)
    {
        if (request?.Punches is { Count: > MaxPunchesPerBatch })
        {
            return BadRequest(new
            {
                success = false,
                status = AttendanceDeviceIngestStatus.Invalid,
                message = $"Send at most {MaxPunchesPerBatch} punches per request."
            });
        }

        AttendanceDevicePunchIngestResultDto result;
        try
        {
            result = await _ingress.IngestPunchesAsync(deviceCode, request, ClientIp(), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Attendance device batch punch ingestion failed.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                success = false,
                status = AttendanceDeviceIngestStatus.Failed,
                message = "The punches could not be received. Try again or contact your administrator."
            });
        }

        return ToPunchResponse(result);
    }

    [HttpPost("heartbeat")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Heartbeat(
        [FromHeader(Name = AttendanceDeviceConnectionDefaults.HeaderName)] string? deviceCode,
        CancellationToken cancellationToken)
    {
        AttendanceDeviceHeartbeatResultDto result;
        try
        {
            result = await _ingress.HeartbeatAsync(deviceCode, ClientIp(), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Attendance device heartbeat failed.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                success = false,
                status = AttendanceDeviceIngestStatus.Failed,
                message = "The heartbeat could not be recorded. Try again or contact your administrator."
            });
        }

        var payload = new
        {
            success = result.Success,
            status = result.Status,
            message = result.Message,
            deviceId = result.DeviceId,
            deviceName = result.DeviceName,
            lastSeenAtUtc = result.LastSeenAtUtc
        };

        return result.Status switch
        {
            AttendanceDeviceIngestStatus.Accepted => Ok(payload),
            AttendanceDeviceIngestStatus.Unauthorized => Unauthorized(payload),
            AttendanceDeviceIngestStatus.Disabled => StatusCode(StatusCodes.Status403Forbidden, payload),
            AttendanceDeviceIngestStatus.Invalid => BadRequest(payload),
            _ => StatusCode(StatusCodes.Status500InternalServerError, payload)
        };
    }

    private IActionResult ToPunchResponse(AttendanceDevicePunchIngestResultDto result)
    {
        var payload = new
        {
            success = result.Success,
            status = result.Status,
            message = result.Message,
            deviceId = result.DeviceId,
            deviceName = result.DeviceName,
            received = result.Received,
            accepted = result.Accepted,
            duplicates = result.Duplicates,
            invalid = result.Invalid,
            matched = result.Matched,
            unmatched = result.Unmatched,
            errors = result.Errors
        };

        return result.Status switch
        {
            AttendanceDeviceIngestStatus.Accepted => Ok(payload),
            AttendanceDeviceIngestStatus.Unauthorized => Unauthorized(payload),
            AttendanceDeviceIngestStatus.Disabled => StatusCode(StatusCodes.Status403Forbidden, payload),
            AttendanceDeviceIngestStatus.Invalid => BadRequest(payload),
            _ => StatusCode(StatusCodes.Status500InternalServerError, payload)
        };
    }

    private string? ClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
