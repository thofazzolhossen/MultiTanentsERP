using System.Security.Cryptography;
using System.Text;

namespace MultiTERP.Application.Automation;

/// <summary>Validates Meta's X-Hub-Signature-256 header against the raw request body.</summary>
public static class FacebookWebhookSignature
{
    private const string Prefix = "sha256=";

    public static bool IsValid(string appSecret, string rawBody, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(appSecret) ||
            string.IsNullOrWhiteSpace(signatureHeader) ||
            !signatureHeader.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        byte[] provided;
        try
        {
            provided = Convert.FromHexString(signatureHeader[Prefix.Length..].Trim());
        }
        catch (FormatException)
        {
            return false;
        }

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(appSecret));
        var expected = hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody));

        return provided.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(provided, expected);
    }
}
