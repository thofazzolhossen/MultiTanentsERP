using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Automation;

namespace MultiTERP.Web.Controllers;

/// <summary>
/// Public, key-authenticated ingress for Google Apps Script. Anti-forgery is
/// not applicable because the caller is a server-to-server script; the
/// X-Automation-Key header is the credential.
/// </summary>
[ApiController]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("api/automation/sheet")]
public sealed class AutomationSheetApiController : ControllerBase
{
    private const long MaxRequestBytes = 64 * 1024;

    private readonly IAutomationSheetIngestService _ingest;
    private readonly ILogger<AutomationSheetApiController> _logger;

    public AutomationSheetApiController(
        IAutomationSheetIngestService ingest,
        ILogger<AutomationSheetApiController> logger)
    {
        _ingest = ingest;
        _logger = logger;
    }

    [HttpPost("leads")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> CreateLead(
        [FromHeader(Name = "X-Automation-Key")] string? apiKey,
        [FromBody] AutomationLeadRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(new
            {
                success = false,
                status = "Invalid",
                message = "Request body is required."
            });
        }

        AutomationSheetIngestResultDto result;

        try
        {
            result = await _ingest.IngestLeadAsync(apiKey, request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Google Sheets lead ingestion failed for row {Row}.", request.RowNumber);

            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                success = false,
                status = "Failed",
                message = "The lead could not be imported. Try again or contact your administrator."
            });
        }

        var payload = new
        {
            success = result.Outcome == AutomationSheetIngestOutcome.Imported,
            status = result.Outcome.ToString(),
            message = result.Message,
            leadId = result.LeadId
        };

        return result.Outcome switch
        {
            AutomationSheetIngestOutcome.Unauthorized => Unauthorized(payload),
            AutomationSheetIngestOutcome.Disabled => StatusCode(StatusCodes.Status403Forbidden, payload),
            AutomationSheetIngestOutcome.Invalid => BadRequest(payload),
            AutomationSheetIngestOutcome.Failed => StatusCode(
                StatusCodes.Status500InternalServerError, payload),
            _ => Ok(payload)
        };
    }
}
