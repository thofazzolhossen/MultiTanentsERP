using FluentValidation;

namespace MultiTERP.Application.Automation;

public sealed class AutomationFacebookConnectionRequest
{
    public Guid? Id { get; set; }
    public string? PageId { get; set; }
    public string? PageName { get; set; }

    /// <summary>Write-only. Leave blank while editing to keep the stored token.</summary>
    public string? PageAccessToken { get; set; }

    /// <summary>Write-only. Leave blank while editing to keep the stored secret.</summary>
    public string? AppSecret { get; set; }

    public string? WebhookVerifyToken { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class AutomationFacebookConnectionRequestValidator
    : AbstractValidator<AutomationFacebookConnectionRequest>
{
    public AutomationFacebookConnectionRequestValidator()
    {
        RuleFor(x => x.PageId)
            .NotEmpty().WithMessage("Page ID is required.")
            .MaximumLength(64)
            .Matches("^[A-Za-z0-9._-]+$")
            .WithMessage("Page ID may only contain letters, numbers, dots, underscores and dashes.");

        RuleFor(x => x.PageName)
            .NotEmpty().WithMessage("Page name is required.")
            .MaximumLength(256);

        RuleFor(x => x.PageAccessToken)
            .NotEmpty().When(x => x.Id is null)
            .WithMessage("Page access token is required for a new connection.")
            .MaximumLength(2048);

        RuleFor(x => x.AppSecret)
            .MaximumLength(256);

        RuleFor(x => x.WebhookVerifyToken)
            .NotEmpty().WithMessage("Webhook verify token is required.")
            .MaximumLength(128)
            .Matches("^[A-Za-z0-9._-]+$")
            .WithMessage("Webhook verify token may only contain letters, numbers, dots, underscores and dashes.");
    }
}
