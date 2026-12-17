using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Automation;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Automation.Controllers;

[Area("Automation")]
[Authorize]
[RequireModule(ModuleKeys.Automation)]
public sealed class FacebookMessengerController : BaseController
{
    private const long MaxUploadRequestBytes = 30 * 1024 * 1024;

    private readonly IFacebookMessengerService _messenger;
    private readonly IPermissionService _permissions;
    private readonly IValidator<AutomationFacebookConnectionRequest> _validator;

    public FacebookMessengerController(
        IFacebookMessengerService messenger,
        IPermissionService permissions,
        IValidator<AutomationFacebookConnectionRequest> validator)
    {
        _messenger = messenger;
        _permissions = permissions;
        _validator = validator;
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationFacebookMessenger, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Delete);

        return View("FacebookMessengerIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationFacebookMessenger, CrudAction.Read)]
    public async Task<IActionResult> Connections(CancellationToken cancellationToken)
    {
        var connections = await _messenger.GetConnectionsAsync(cancellationToken);

        return Json(new
        {
            connections,
            webhookUrl = WebhookUrl,
            serverTimeUtc = DateTime.UtcNow
        });
    }

    [HttpPost]
    public async Task<IActionResult> SaveConnection(
        AutomationFacebookConnectionRequest request,
        CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        var allowed = request.Id is null
            ? snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Create)
            : snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Update);

        if (!allowed)
        {
            return Denied();
        }

        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            return BadRequest(new
            {
                success = false,
                message = "Please fix the highlighted fields.",
                errors
            });
        }

        try
        {
            var connection = await _messenger.SaveConnectionAsync(request, cancellationToken);

            return Json(new
            {
                success = true,
                message = request.Id is null
                    ? "Facebook Page connected."
                    : "Facebook Page connection updated.",
                connection
            });
        }
        catch (ValidationAppException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (ForbiddenException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> ToggleConnection(
        Guid id,
        bool isEnabled,
        CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Update))
        {
            return Denied();
        }

        try
        {
            var connection = await _messenger.SetConnectionEnabledAsync(id, isEnabled, cancellationToken);
            return Json(new
            {
                success = true,
                message = isEnabled ? "Facebook Page connection enabled." : "Facebook Page connection paused.",
                connection
            });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeleteConnection(Guid id, CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Delete))
        {
            return Denied();
        }

        try
        {
            await _messenger.DeleteConnectionAsync(id, cancellationToken);
            return Json(new { success = true, message = "Facebook Page disconnected." });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationFacebookMessenger, CrudAction.Read)]
    public async Task<IActionResult> Conversations(Guid? connectionId, CancellationToken cancellationToken)
    {
        var conversations = await _messenger.GetConversationsAsync(connectionId, cancellationToken);

        return Json(new
        {
            conversations,
            totalUnread = conversations.Sum(x => x.UnreadCount),
            serverTimeUtc = DateTime.UtcNow
        });
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationFacebookMessenger, CrudAction.Read)]
    public async Task<IActionResult> Messages(
        Guid conversationId,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var messages = await _messenger.GetMessagesAsync(conversationId, take, cancellationToken);

        return Json(new
        {
            conversationId,
            messages = messages.Select(WithAttachmentUrl)
        });
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(Guid conversationId, CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Read))
        {
            return Denied();
        }

        try
        {
            await _messenger.MarkReadAsync(conversationId, cancellationToken);
            return Json(new { success = true });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> SendText(
        Guid conversationId,
        string? text,
        CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Update))
        {
            return Denied();
        }

        try
        {
            var result = await _messenger.SendTextAsync(conversationId, text, cancellationToken);
            return SendResponse(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    public async Task<IActionResult> SendAttachment(
        Guid conversationId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        if (!snapshot.Can(PageKeys.AutomationFacebookMessenger, CrudAction.Update))
        {
            return Denied();
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "Choose a file to send." });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await _messenger.SendAttachmentAsync(
                conversationId,
                stream,
                file.FileName,
                file.ContentType,
                file.Length,
                cancellationToken);

            return SendResponse(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    [RequirePermission(PageKeys.AutomationFacebookMessenger, CrudAction.Read)]
    public async Task<IActionResult> Attachment(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var content = await _messenger.OpenAttachmentAsync(id, cancellationToken);
            Response.Headers["X-Content-Type-Options"] = "nosniff";

            if (content.Content is not null)
            {
                return FacebookAttachmentHelpers.IsInlineSafe(content.ContentType)
                    ? File(content.Content, content.ContentType, enableRangeProcessing: true)
                    : File(content.Content, content.ContentType, content.FileName, enableRangeProcessing: true);
            }

            if (!string.IsNullOrWhiteSpace(content.RemoteUrl))
            {
                return Redirect(content.RemoteUrl);
            }

            return NotFound();
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    private IActionResult SendResponse(FacebookSendResultDto result)
    {
        var message = result.Message is null ? null : WithAttachmentUrl(result.Message);

        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Error ?? "The message could not be sent.",
                data = message
            });
        }

        return Json(new { success = true, data = message });
    }

    private AutomationFacebookMessageDto WithAttachmentUrl(AutomationFacebookMessageDto message) =>
        message with
        {
            AttachmentUrl = message.HasAttachment
                ? Url.Action("Attachment", new { id = message.Id })
                : null
        };

    private IActionResult Denied() =>
        StatusCode(StatusCodes.Status403Forbidden, new
        {
            success = false,
            message = "You do not have permission to perform this action."
        });

    private string WebhookUrl =>
        $"{Request.Scheme}://{Request.Host}{Url.Content("~/api/automation/facebook/webhook")}";
}
