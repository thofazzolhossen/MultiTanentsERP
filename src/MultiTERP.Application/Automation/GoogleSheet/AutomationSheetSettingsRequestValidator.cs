using FluentValidation;

namespace MultiTERP.Application.Automation;

public sealed class AutomationSheetSettingsRequestValidator
    : AbstractValidator<AutomationSheetSettingsRequest>
{
    public AutomationSheetSettingsRequestValidator()
    {
        RuleFor(x => x.SheetName)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(x => x.LeadTabName)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(x => x.SpreadsheetUrl)
            .MaximumLength(512)
            .Must(BeAValidUrl)
            .When(x => !string.IsNullOrWhiteSpace(x.SpreadsheetUrl))
            .WithMessage("Spreadsheet URL must start with http:// or https://.");

        RuleFor(x => x.PublicBaseUrl)
            .MaximumLength(512)
            .Must(BeAValidBaseUrl)
            .When(x => !string.IsNullOrWhiteSpace(x.PublicBaseUrl))
            .WithMessage("Public webhook base URL must be an absolute http:// or https:// address without a path.");
    }

    private static bool BeAValidUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static bool BeAValidBaseUrl(string? value) =>
        Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
        string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment) &&
        (uri.AbsolutePath == "/" || string.IsNullOrEmpty(uri.AbsolutePath));
}
