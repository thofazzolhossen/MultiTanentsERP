namespace MultiTERP.Application.Automation;

/// <summary>
/// Configuration for the Facebook Messenger integration. Values are bound from
/// the "FacebookMessenger" configuration section and fall back to safe defaults.
/// </summary>
public sealed class FacebookMessengerOptions
{
    public const string SectionName = "FacebookMessenger";

    public string ApiVersion { get; set; } = "v21.0";

    /// <summary>Relative paths are resolved against the application base directory.</summary>
    public string StoragePath { get; set; } = "App_Data/facebook-attachments";

    /// <summary>Optional Meta app secret used when a page connection has no secret of its own.</summary>
    public string? AppSecret { get; set; }

    /// <summary>Optional shared verify token accepted in addition to per-connection tokens.</summary>
    public string? WebhookVerifyToken { get; set; }

    public int MaxAttachmentBytes { get; set; } = 25 * 1024 * 1024;
}
