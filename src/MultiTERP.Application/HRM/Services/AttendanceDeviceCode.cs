using System.Security.Cryptography;
using System.Text;

namespace MultiTERP.Application.HRM.Services;

/// <summary>
/// Creates and verifies opaque device connection codes. Only the SHA-256 hash
/// is persisted, mirroring the automation API key convention.
/// </summary>
public static class AttendanceDeviceCode
{
    private const string Prefix = "dev_";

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
        token.Length <= 12 ? token : token[..12];

    public static bool Matches(string? token, string? storedHash)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        byte[] actual;
        byte[] expected;

        try
        {
            actual = Convert.FromBase64String(Hash(token.Trim()));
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
