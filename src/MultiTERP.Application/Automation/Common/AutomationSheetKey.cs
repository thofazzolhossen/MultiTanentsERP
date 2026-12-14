using System.Security.Cryptography;
using System.Text;

namespace MultiTERP.Application.Automation;

/// <summary>
/// Creates and verifies the opaque API key used by the Google Apps Script
/// webhook. Only the SHA-256 hash is persisted.
/// </summary>
public static class AutomationSheetKey
{
    private const string Prefix = "mterp_";

    public static string Create()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        return Prefix + token;
    }

    public static string Hash(string token) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static string ShortPrefix(string token) =>
        token.Length <= 14 ? token : token[..14];

    public static bool Matches(string token, string? storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        byte[] actual;
        byte[] expected;

        try
        {
            actual = Convert.FromBase64String(Hash(token));
            expected = Convert.FromBase64String(storedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        return actual.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
