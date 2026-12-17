using FluentValidation;

namespace MultiTERP.Application.Administration.Validators;

public sealed class SaveDeliverySettingsRequestValidator
    : AbstractValidator<MultiTERP.Application.Administration.DTOs.SaveDeliverySettingsRequest>
{
    public SaveDeliverySettingsRequestValidator()
    {
        RuleFor(x => x.EmailHost).MaximumLength(255);
        RuleFor(x => x.EmailPort)
            .InclusiveBetween(1, 65535)
            .WithMessage("SMTP port must be between 1 and 65535.");
        RuleFor(x => x.EmailUserName).MaximumLength(256);
        RuleFor(x => x.EmailPassword).MaximumLength(512);
        RuleFor(x => x.EmailFromAddress)
            .MaximumLength(256)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.EmailFromAddress))
            .WithMessage("From address must be a valid email address.");
        RuleFor(x => x.EmailFromName).MaximumLength(128);

        RuleFor(x => x.EmailHost)
            .NotEmpty()
            .When(x => x.EmailEnabled)
            .WithMessage("Enter the SMTP host before enabling email delivery.");
        RuleFor(x => x.EmailFromAddress)
            .NotEmpty()
            .When(x => x.EmailEnabled)
            .WithMessage("Enter the sender address before enabling email delivery.");

        RuleFor(x => x.WhatsAppPhoneNumberId).MaximumLength(64);
        RuleFor(x => x.WhatsAppAccessToken).MaximumLength(2048);
        RuleFor(x => x.WhatsAppApiVersion)
            .MaximumLength(16)
            .Matches(@"^v?\d+(\.\d+)?$")
            .When(x => !string.IsNullOrWhiteSpace(x.WhatsAppApiVersion))
            .WithMessage("WhatsApp API version looks like v20.0.");

        RuleFor(x => x.WhatsAppPhoneNumberId)
            .NotEmpty()
            .When(x => x.WhatsAppEnabled)
            .WithMessage("Enter the WhatsApp phone number ID before enabling WhatsApp delivery.");
    }
}
