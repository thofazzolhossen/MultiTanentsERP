using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Automation;

namespace MultiTERP.Web.Controllers;

/// <summary>
/// Anonymous Meta Messenger webhook endpoint. GET performs the hub.challenge
/// verification handshake; POST ingests page events and validates the Meta
/// signature when an app secret is configured.
/// </summary>
[ApiController]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("api/automation/facebook")]
public sealed class AutomationFacebookWebhookController : ControllerBase
{
    private const long MaxRequestBytes = 2 * 1024 * 1024;

    private readonly IFacebookMessengerIngestService _ingest;
    private readonly ILogger<AutomationFacebookWebhookController> _logger;

    public AutomationFacebookWebhookController(
        IFacebookMessengerIngestService ingest,
        ILogger<AutomationFacebookWebhookController> logger)
    {
        _ingest = ingest;
        _logger = logger;
    }

    [HttpGet("webhook")]
    public async Task<IActionResult> Verify(CancellationToken cancellationToken)
    {
        var mode = Request.Query["hub.mode"].ToString();
        var verifyToken = Request.Query["hub.verify_token"].ToString();
        var challenge = Request.Query["hub.challenge"].ToString();

        var valid = await _ingest.VerifyWebhookAsync(mode, verifyToken, cancellationToken);
        if (!valid)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (string.IsNullOrEmpty(challenge))
        {
            return BadRequest();
        }

        return Content(challenge, "text/plain");
    }

    [HttpPost("webhook")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        string rawBody;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
        {
            rawBody = await reader.ReadToEndAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(rawBody))
        {
            return BadRequest();
        }

        try
        {
            using var _ = JsonDocument.Parse(rawBody);
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        var signature = Request.Headers["X-Hub-Signature-256"].FirstOrDefault();
        var result = await _ingest.IngestAsync(rawBody, signature, cancellationToken);

        if (result.SignatureRejected && result.MessagesStored == 0)
        {
            _logger.LogWarning("Rejected Facebook webhook with an invalid X-Hub-Signature-256 header.");
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                success = false,
                message = "Invalid webhook signature."
            });
        }

        return Ok(new
        {
            success = true,
            pages = result.PagesMatched,
            stored = result.MessagesStored,
            skipped = result.MessagesSkipped
        });
    }
}
